using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Text;

namespace AutoFactory
{
    // Bounded evidence, not an allowlist. This observer never returns approval.
    internal sealed class NativeObservation : IDisposable
    {
        internal const int MaxSamples = 3;
        internal const int MaxMethods = 128;
        internal const int MaxTypes = 128;
        internal const int MaxAssemblies = 512;
        internal const int MaxOperands = 512;
        private readonly Action<string> write;
        private readonly Func<Assembly[]> assemblies;
        private readonly Func<long> clock;
        private readonly long frequency;
        private readonly HashSet<Type> seen = new HashSet<Type>();
        private readonly HashSet<MethodBase> attemptedMethods = new HashSet<MethodBase>();
        private bool disposed, finished, observing;
        private long started;
        private int nextSeconds = 5;
        private int remainingOperands = MaxOperands;

        internal int SampleCount { get; private set; }
        internal int OperandCount => MaxOperands - remainingOperands;
        internal int MethodAttemptCount => attemptedMethods.Count;
        internal bool Disabled { get; private set; }
        internal bool Finished => finished;

        internal NativeObservation(Action<string> write, Func<Assembly[]> assemblies = null,
            Func<long> clock = null, long frequency = 0)
        {
            this.write = write;
            this.assemblies = assemblies ?? AppDomain.CurrentDomain.GetAssemblies;
            this.clock = clock ?? Stopwatch.GetTimestamp;
            this.frequency = frequency > 0 ? frequency : Stopwatch.Frequency;
        }

        internal void MaybeSample(int generation)
        {
            if (disposed || Disabled || finished || observing) return;
            observing = true;
            try
            {
                var now = clock();
                double elapsed;
                if (SampleCount == 0) { started = now; elapsed = 0; }
                else
                {
                    elapsed = (now - started) / (double)frequency;
                    if (elapsed < 0) { Disabled = true; return; }
                    if (elapsed < nextSeconds) return;
                }
                SampleCount++;
                // One attempt per eligible access; never replay missed deadlines.
                finished = SampleCount >= MaxSamples || elapsed >= 15;
                nextSeconds = SampleCount == 1 ? 5 : 15;
                var sampleBudget = Math.Min(remainingOperands, SampleCount == 1 ? 192 : 160);
                var before = sampleBudget;
                var text = new ObservationText();
                text.Add("native-observer begin sample=" + SampleCount + " generation=" + generation
                    + " elapsedSeconds=" + elapsed.ToString("F3", System.Globalization.CultureInfo.InvariantCulture)
                    + " approval=unchanged provenance=unobserved metadataOnly=true limits=cooperative completePEValidation=Unavailable transitiveEffects=unobserved DynamicMethodBodies=unobserved futureEmission=unverified");
                Observe(text, ref sampleBudget);
                remainingOperands -= before - sampleBudget;
                text.Finish("native-observer end sample=" + SampleCount + " worldOperandAttempts=" + OperandCount
                    + " cumulativeMethodAttempts=" + attemptedMethods.Count
                    + " finished=" + (finished ? "true" : "false")
                    + " completePEValidation=Unavailable transitiveEffects=unobserved DynamicMethodBodies=unobserved futureEmission=unverified");
                write(text.ToString());
            }
            catch (Exception error)
            {
                Disabled = true;
                try { write("native-observer incomplete=true reason=observer-error error=" + error.GetType().Name + " approval=unchanged\n"); }
                catch (Exception) { }
            }
            finally { observing = false; }
        }

        private void Observe(ObservationText text, ref int sampleBudget)
        {
            var all = assemblies() ?? Array.Empty<Assembly>();
            var count = Math.Min(all.Length, MaxAssemblies);
            var targets = new List<KeyValuePair<Type, Type>>();
            var freshTypes = new HashSet<Type>();
            var inspectedTypes = 0;
            var watch = Stopwatch.StartNew();
            for (var i = 0; i < count; i++)
            {
                if (watch.ElapsedMilliseconds > 250) { text.Add("native-observer incomplete=true reason=cooperative-time-budget"); break; }
                var assembly = all[i];
                if (assembly == null) continue;
                try
                {
                    var name = assembly.GetName().Name;
                    if (name == NativeShapeValidation.Holder || name == NativeShapeValidation.SizeHelper)
                    {
                        var shape = NativeShapeValidation.Inspect(assembly, name);
                        text.Add("native-shape assembly=" + Clean(assembly.FullName)
                            + " mvid=" + assembly.ManifestModule.ModuleVersionId.ToString("D")
                            + " reflectedContract=" + shape.Status + " completePEValidation="
                            + shape.CompletePEValidation + " " + shape.Details);
                    }
                    if (name != "MessagePack.Resolvers.DynamicObjectResolver") continue;
                    text.Add("messagepack assembly=" + Clean(assembly.FullName)
                        + " mvid=" + assembly.ManifestModule.ModuleVersionId.ToString("D")
                        + " dynamic=" + assembly.IsDynamic + " creator=unobserved");
                    var types = assembly.GetTypes();
                    text.Add("messagepack emittedTypes=" + types.Length + " priorObservedTypes=" + seen.Count);
                    var candidates = new List<Type>();
                    var candidateCount = Math.Min(types.Length, 512);
                    for (var c = 0; c < candidateCount; c++) candidates.Add(types[c]);
                    candidates.Sort((a, b) => seen.Contains(a).CompareTo(seen.Contains(b)));
                    if (types.Length > candidateCount) text.Add("messagepack incomplete=true reason=type-candidate-limit max=512");
                    text.Add("messagepack typeCandidates=" + candidateCount + " metadataTypeLimit=" + MaxTypes);
                    foreach (var type in candidates)
                    {
                        if (inspectedTypes >= MaxTypes) { text.Add("messagepack incomplete=true reason=type-limit max=" + MaxTypes); break; }
                        if (watch.ElapsedMilliseconds > 250) { text.Add("messagepack incomplete=true reason=cooperative-time-budget"); break; }
                        inspectedTypes++;
                        Type target = null;
                        var interfaces = type.GetInterfaces();
                        if (interfaces.Length > 64) text.Add("messagepack incomplete=true reason=interface-limit max=64");
                        var interfaceCount = Math.Min(interfaces.Length, 64);
                        for (var contractIndex = 0; contractIndex < interfaceCount; contractIndex++)
                        {
                            var contract = interfaces[contractIndex];
                            if (contract.IsGenericType && contract.GetGenericTypeDefinition().FullName
                                == "MessagePack.Formatters.IMessagePackFormatter`1")
                            { target = contract.GetGenericArguments()[0]; break; }
                        }
                        if (target == null) { text.Add("formatter type=" + Clean(type.FullName) + " target=unavailable"); continue; }
                        var fresh = seen.Add(type);
                        if (fresh) freshTypes.Add(type);
                        text.Add("formatter type=" + Clean(type.FullName) + " target=" + Clean(target.FullName)
                            + " newlyObserved=" + (fresh ? "true" : "false") + " receiverFlow=unverified");
                        targets.Add(new KeyValuePair<Type, Type>(type, target));
                    }
                }
                catch (Exception error)
                { text.Add("native-observer incomplete=true reason=assembly-metadata error=" + error.GetType().Name); }
            }
            if (all.Length > count) text.Add("native-observer incomplete=true reason=assembly-limit total=" + all.Length);
            // Inventory precedes bounded target details. Critical inventory types lead.
            targets.Sort((a, b) => { var n = freshTypes.Contains(b.Key).CompareTo(freshTypes.Contains(a.Key)); return n != 0 ? n : Priority(a.Value).CompareTo(Priority(b.Value)); });
            var methods = 0;
            var repeated = 0;
            foreach (var pair in targets)
            {
                if (text.Full || watch.ElapsedMilliseconds > 250)
                { text.Add("native-observer incomplete=true reason=report-or-time-budget"); break; }
                try
                {
                    var declared = new List<MethodBase>(pair.Key.GetMethods(BindingFlags.Public | BindingFlags.NonPublic
                        | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly));
                    declared.AddRange(pair.Key.GetConstructors(BindingFlags.Public | BindingFlags.NonPublic
                        | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly));
                    declared.Sort((a, b) => MethodPriority(a).CompareTo(MethodPriority(b)));
                    foreach (var method in declared)
                    {
                        if (attemptedMethods.Contains(method)) { repeated++; continue; }
                        if (methods >= MaxMethods) { text.Add("messagepack incomplete=true reason=method-limit max=" + MaxMethods); return; }
                        if (sampleBudget <= 0) { text.Add("messagepack incomplete=true reason=sample-operand-limit totalTargets=" + targets.Count); return; }
                        if (text.Full || watch.ElapsedMilliseconds > 250) { text.Add("messagepack incomplete=true reason=report-or-time-budget"); return; }
                        methods++;
                        attemptedMethods.Add(method);
                        text.Add("formatter-method target=" + Clean(pair.Value.FullName)
                            + " method=" + Clean(method.ToString()) + " priorAttempt=false cumulativeMethodAttempts="
                            + attemptedMethods.Count + " execution=unobserved");
                        var quota = Math.Min(sampleBudget, 8);
                        var originalQuota = quota;
                        var complete = IlObservation.Observe(method, text.Add, ref quota);
                        sampleBudget -= originalQuota - quota;
                        text.Add("formatter-method operandCoverage=" + (complete ? "resolved-observed-operands" : "incomplete")
                            + " perMethodQuota=8 effects=unverified");
                    }
                }
                catch (Exception error)
                { text.Add("messagepack incomplete=true reason=method-metadata error=" + error.GetType().Name); }
            }
            text.Add("messagepack inspectedMethods=" + methods + " targetTypes=" + targets.Count
                + " skippedPriorAttempts=" + repeated + " cumulativeMethodAttempts=" + attemptedMethods.Count
                + " priorBodiesRechecked=false");
        }

        private static int Priority(Type type)
        {
            var name = type.FullName ?? "";
            return name == "Game.Data.Obj" || name == "Game.Data.Being" || name.EndsWith(".ObjData", StringComparison.Ordinal)
                || name.EndsWith(".ObjDataData", StringComparison.Ordinal) ? 0 : 1;
        }
        private static int MethodPriority(MethodBase method)
        { return method.Name == "Deserialize" ? 0 : method.Name == "Serialize" ? 1 : 2; }
        private static string Clean(string value)
        {
            if (value == null) return "unavailable";
            if (value.Length > 1024) value = value.Substring(0, 1024) + "<truncated>";
            var slash = ((char)92).ToString();
            return value.Replace(slash, slash + slash).Replace("\r", slash + 'r').Replace("\n", slash + 'n');
        }

        public void Dispose()
        { disposed = true; finished = true; seen.Clear(); attemptedMethods.Clear(); }

        private sealed class ObservationText
        {
            private readonly StringBuilder text = new StringBuilder();
            internal bool Full { get; private set; }
            internal void Add(string line)
            {
                if (Full) return;
                if (text.Length + line.Length > 40000)
                { Full = true; text.Append("native-observer incomplete=true reason=text-limit\n"); return; }
                text.Append(line).Append('\n');
            }
            internal void Finish(string line) { text.Append(line).Append('\n'); }
            public override string ToString() => text.ToString();
        }
    }
}
