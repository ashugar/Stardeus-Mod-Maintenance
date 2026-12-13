using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text;

namespace AutoFactory
{
    // Evidence only: this sink cannot approve code or change a scope decision.
    // All limits are cooperative work/output bounds, not reflection time guarantees.
    internal sealed class ScopeDiagnostics : IDisposable
    {
        internal const int MaxDecisions = 32;
        internal const int MaxSnapshots = 2;
        internal const int MaxAssemblies = 512;
        internal const int MaxDetailedAssemblies = 4;
        internal const int MaxTypes = 64;
        internal const int MaxMethods = 256;
        internal const int MaxFields = 256;
        internal const int MaxSnapshotChars = 65536; // UTF-8 is at most 196608 bytes.
        internal const int MaxFileBytes = 1024 * 1024;
        internal const int MaxStringChars = 1024;
        internal const double SnapshotBudgetMs = 250;
        private readonly string path;
        private readonly Func<Assembly[]> snapshot;
        private readonly Func<int> currentGeneration;
        private readonly string worldId = Guid.NewGuid().ToString("N");
        private readonly string ownVersion;
        private readonly string ownMvid;
        private string lastDecision;
        private int initialGeneration;
        private bool disposed;
        private bool decisionLimitReported;
        private bool snapshotLimitReported;
        private int lastSnapshotGeneration;
        private bool reporting;
        private NativeObservation nativeObservation;

        internal int DecisionCount { get; private set; }
        internal int SnapshotCount { get; private set; }
        internal bool Disabled { get; private set; }

        internal ScopeDiagnostics(string logPath, Func<Assembly[]> assemblySnapshot = null,
            Func<int> generationProvider = null)
        {
            path = logPath;
            snapshot = assemblySnapshot ?? AppDomain.CurrentDomain.GetAssemblies;
            currentGeneration = generationProvider;
            ownVersion = typeof(ScopeDiagnostics).Assembly.GetName().Version.ToString();
            ownMvid = typeof(ScopeDiagnostics).Module.ModuleVersionId.ToString("D");
        }

        internal void Report(string reason, Assembly rejectedAssembly,
            Module rejectedModule, int ordinal, int generation)
        {
            if (disposed || Disabled || reporting)
            {
                return;
            }
            reporting = true;
            try
            {
                var identity = AssemblyIdentity(rejectedAssembly);
                var mvid = ModuleIdentity(rejectedModule, rejectedAssembly);
                var dynamic = DynamicStatus(rejectedAssembly);
                var decision = "reason=" + Escape(reason)
                    + " assembly=" + identity + " mvid=" + mvid
                    + " dynamic=" + dynamic + " ordinal=" + ordinal + " ordinalBase=0";
                if (!string.Equals(lastDecision, decision, StringComparison.Ordinal))
                {
                    lastDecision = decision;
                    if (DecisionCount < MaxDecisions)
                    {
                        DecisionCount++;
                        Write("decision utc=" + DateTime.UtcNow.ToString("O")
                            + " world=" + worldId + " afVersion=" + ownVersion
                            + " afMvid=" + ownMvid
                            + " generation=" + generation + " " + decision + "\n");
                    }
                    else if (!decisionLimitReported)
                    {
                        decisionLimitReported = true;
                        Write("decision incomplete=true reason=decision-limit max="
                            + MaxDecisions + "\n");
                    }
                }
                if (Disabled)
                {
                    return;
                }
                if (SnapshotCount == 0)
                {
                    initialGeneration = generation;
                    lastSnapshotGeneration = generation;
                    SnapshotCount++;
                    Write(BuildSnapshot(generation));
                }
                else if (SnapshotCount >= MaxSnapshots
                    && generation != lastSnapshotGeneration && !snapshotLimitReported)
                {
                    snapshotLimitReported = true;
                    Write("snapshot incomplete=true reason=snapshot-limit max="
                        + MaxSnapshots + "\n");
                }
                else if (SnapshotCount < MaxSnapshots && generation != initialGeneration)
                {
                    SnapshotCount++;
                    lastSnapshotGeneration = generation;
                    Write(BuildSnapshot(generation));
                }
            }
            catch (Exception)
            {
                // Never forward diagnostics to the game log or its exception path.
                Disabled = true;
            }
            finally
            {
                reporting = false;
            }
        }

        internal void MaybeObserveNative(int generation)
        {
            if (disposed || Disabled || reporting) return;
            reporting = true;
            try
            {
                if (nativeObservation == null)
                    nativeObservation = new NativeObservation(content => Write(
                        "observer-context world=" + worldId + " afVersion=" + ownVersion
                        + " afMvid=" + ownMvid + "\n" + content), snapshot);
                nativeObservation.MaybeSample(generation);
                if (nativeObservation.Disabled) Disabled = true;
            }
            catch (Exception) { Disabled = true; }
            finally { reporting = false; }
        }
        internal int NativeSample => nativeObservation?.SampleCount ?? 0;
        internal bool NativeFinished => nativeObservation?.Finished == true;

        internal void ReportMembership(int sample, string summary)
        {
            if (disposed || Disabled || reporting) return;
            reporting = true;
            try
            {
                Write("membership-trial world=" + worldId + " afVersion=" + ownVersion
                    + " afMvid=" + ownMvid + " sample=" + sample
                    + " authoritative=full-scan " + summary + "\n");
            }
            catch (Exception) { Disabled = true; }
            finally { reporting = false; }
        }

        private string BuildSnapshot(int generation)
        {
            var text = new BoundedText(MaxSnapshotChars);
            text.Add("snapshot begin utc=" + DateTime.UtcNow.ToString("O")
                + " world=" + worldId + " afVersion=" + ownVersion + " afMvid=" + ownMvid
                + " generationBefore=" + generation + " ordinalBase=0 number=" + SnapshotCount
                + " creator=unknown limits=cooperative metadataOnly=true");
            var watch = Stopwatch.StartNew();
            Assembly[] assemblies;
            try
            {
                assemblies = snapshot() ?? Array.Empty<Assembly>();
            }
            catch (Exception error)
            {
                text.Add("snapshot incomplete=true reason=assembly-enumeration-error error="
                    + Error(error));
                DescribeGeneration(text);
                text.End();
                return text.ToString();
            }
            var header = text;
            var inventory = new BoundedText(24000);
            var details = new BoundedText(38000);
            text = inventory;
            var detail = new List<KeyValuePair<int, Assembly>>();
            var generated = new List<KeyValuePair<int, Assembly>>();
            var assemblyCount = Math.Min(assemblies.Length, MaxAssemblies);
            var detailCandidates = 0;
            var assembliesVisited = 0;
            var assembliesClassified = 0;
            for (var i = 0; i < assemblyCount; i++)
            {
                // Classification continues after ordinary text fills: later
                // generated identities must still reach the reserved detail budget.
                if (watch.Elapsed.TotalMilliseconds > SnapshotBudgetMs)
                {
                    header.Add("snapshot incomplete=true reason=cooperative-time-budget maxMs=250");
                    break;
                }
                var assembly = assemblies[i];
                var dynamic = DynamicStatus(assembly);
                var location = LocationStatus(assembly);
                assembliesClassified++;
                if (dynamic == "true" || location == "in-memory")
                {
                    detailCandidates++;
                    generated.Add(new KeyValuePair<int, Assembly>(i, assembly));
                    if (detail.Count < MaxDetailedAssemblies)
                    {
                        detail.Add(new KeyValuePair<int, Assembly>(i, assembly));
                    }
                }
                if (!text.Add("assembly ordinal=" + i + " name=" + AssemblyIdentity(assembly)
                    + " mvid=" + ModuleIdentity(null, assembly)
                    + " dynamic=" + dynamic + " location=" + location
                    + " creator=unknown"))
                {
                    continue;
                }
                assembliesVisited++;
                try
                {
                    if (assembly != null)
                    {
                        var modules = assembly.GetModules();
                        var moduleCount = Math.Min(modules.Length, 16);
                        for (var m = 0; m < moduleCount; m++)
                        {
                            if (!Continue(text, watch))
                            {
                                break;
                            }
                            text.Add("module assemblyOrdinal=" + i + " ordinal=" + m
                                + " name=" + Escape(modules[m].Name)
                                + " mvid=" + ModuleIdentity(modules[m], assembly));
                        }
                        if (modules.Length > moduleCount)
                        {
                            text.Add("module incomplete=true reason=module-limit max=16");
                        }
                    }
                }
                catch (Exception error)
                {
                    text.Add("module incomplete=true reason=module-enumeration-error error="
                        + Error(error));
                }
            }
            if (assemblies.Length > assemblyCount)
            {
                header.Add("assembly incomplete=true reason=assembly-limit total="
                    + assemblies.Length + " max=" + MaxAssemblies);
            }
            if (detailCandidates > MaxDetailedAssemblies)
            {
                header.Add("detail incomplete=true reason=detail-assembly-limit total="
                    + detailCandidates + " max=" + MaxDetailedAssemblies);
            }
            var types = 0;
            var methods = 0;
            var fields = 0;
            var detailedVisited = 0;
            text = details;
            foreach (var selected in detail)
            {
                if (!Continue(text, watch))
                {
                    break;
                }
                var assembly = selected.Value;
                text.Add("detail ordinal=" + selected.Key + " ordinalBase=0 assembly="
                    + AssemblyIdentity(assembly) + " mvid=" + ModuleIdentity(null, assembly)
                    + " dynamic=" + DynamicStatus(assembly) + " location=" + LocationStatus(assembly)
                    + " creator=unknown mutableDynamic=" + DynamicStatus(assembly));
                detailedVisited++;
                Type[] declared;
                try
                {
                    declared = assembly.GetTypes();
                }
                catch (ReflectionTypeLoadException error)
                {
                    declared = error.Types ?? Array.Empty<Type>();
                    text.Add("type incomplete=true reason=type-load-error");
                }
                catch (Exception error)
                {
                    text.Add("type incomplete=true reason=type-enumeration-error error="
                        + Error(error));
                    continue;
                }
                foreach (var type in declared)
                {
                    if (types >= MaxTypes)
                    {
                        text.Add("type incomplete=true reason=type-limit max=" + MaxTypes);
                        break;
                    }
                    if (!Continue(text, watch))
                    {
                        break;
                    }
                    types++;
                    if (type == null)
                    {
                        text.Add("type incomplete=true reason=unavailable-type");
                        continue;
                    }
                    try
                    {
                        text.Add("type name=" + Escape(type.FullName)
                            + " flags=" + Escape(type.Attributes.ToString())
                            + " base=" + Escape(type.BaseType?.FullName));
                        var declaredFields = type.GetFields(DeclaredMembers);
                        foreach (var field in declaredFields)
                        {
                            if (fields >= MaxFields)
                            {
                                text.Add("field incomplete=true reason=field-limit max=" + MaxFields);
                                break;
                            }
                            if (!Continue(text, watch))
                            {
                                break;
                            }
                            fields++;
                            text.Add("field name=" + Escape(field.Name)
                                + " type=" + Escape(field.FieldType.FullName)
                                + " flags=" + Escape(field.Attributes.ToString()));
                        }
                        var declaredMethods = new List<MethodBase>();
                        declaredMethods.AddRange(type.GetConstructors(DeclaredMembers));
                        declaredMethods.AddRange(type.GetMethods(DeclaredMembers));
                        foreach (var method in declaredMethods)
                        {
                            if (methods >= MaxMethods)
                            {
                                text.Add("method incomplete=true reason=method-limit max=" + MaxMethods);
                                break;
                            }
                            if (!Continue(text, watch))
                            {
                                break;
                            }
                            methods++;
                            DescribeMethod(text, method);
                        }
                    }
                    catch (Exception error)
                    {
                        text.Add("type incomplete=true reason=member-enumeration-error error="
                            + Error(error));
                    }
                }
            }
            foreach (var selected in generated)
            {
                if (detail.Exists(row => row.Key == selected.Key))
                {
                    continue;
                }
                if (!Continue(details, watch))
                {
                    break;
                }
                details.Add("generated ordinal=" + selected.Key + " ordinalBase=0 assembly="
                    + AssemblyIdentity(selected.Value) + " mvid=" + ModuleIdentity(null, selected.Value)
                    + " dynamic=" + DynamicStatus(selected.Value) + " creator=unknown");
            }
            header.Add(details.ToString());
            header.Add(inventory.ToString());
            text = header;
            text.Add("snapshot counts inventoryRowsWritten=" + assembliesVisited
                + " assembliesClassified=" + assembliesClassified
                + " assembliesTotal=" + assemblies.Length + " assembliesScheduled=" + assemblyCount
                + " detailedAssembliesVisited=" + detailedVisited + " typesVisited=" + types
                + " fieldsVisited=" + fields + " methodsVisited=" + methods);
            DescribeGeneration(text);
            text.End();
            return text.ToString();
        }

        private void DescribeGeneration(BoundedText text)
        {
            try
            {
                text.Add("snapshot generationAfter=" + (currentGeneration == null
                    ? "unavailable" : currentGeneration().ToString()));
            }
            catch (Exception error)
            {
                text.Add("snapshot generationAfter=unavailable error=" + Error(error));
            }
        }

        private const BindingFlags DeclaredMembers = BindingFlags.Public
            | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static
            | BindingFlags.DeclaredOnly;

        private static void DescribeMethod(BoundedText text, MethodBase method)
        {
            try
            {
                text.Add("method name=" + Escape(method.ToString())
                    + " flags=" + Escape(method.Attributes.ToString())
                    + " implementation=" + Escape(method.GetMethodImplementationFlags().ToString()));
                var body = method.GetMethodBody();
                if (body == null)
                {
                    text.Add("methodBody status=no-managed-body");
                    return;
                }
                var bytes = body.GetILAsByteArray() ?? Array.Empty<byte>();
                var take = Math.Min(bytes.Length, 64);
                var prefix = new byte[take];
                Array.Copy(bytes, prefix, take);
                text.Add("methodBody length=" + bytes.Length
                    + " ilPrefix=" + BitConverter.ToString(prefix)
                    + " truncated=" + (take < bytes.Length ? "true" : "false"));
            }
            catch (Exception error)
            {
                text.Add("methodBody incomplete=true reason=body-unavailable error=" + Error(error));
            }
        }

        private static bool Continue(BoundedText text, Stopwatch watch)
        {
            if (text.Full)
            {
                return false;
            }
            if (watch.Elapsed.TotalMilliseconds > SnapshotBudgetMs)
            {
                text.Add("snapshot incomplete=true reason=cooperative-time-budget maxMs=250");
                return false;
            }
            return true;
        }

        private void Write(string content)
        {
            if (disposed || Disabled)
            {
                return;
            }
            try
            {
                var bytes = Encoding.UTF8.GetBytes(content);
                if (bytes.Length > 256 * 1024)
                {
                    Disabled = true;
                    return;
                }
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                using (var stream = new FileStream(path, FileMode.OpenOrCreate,
                    FileAccess.Write, FileShare.Read))
                {
                    if (stream.Length > MaxFileBytes)
                    {
                        // Preserve oversized pre-existing evidence without growing it.
                        Disabled = true;
                        return;
                    }
                    if (stream.Length + bytes.Length <= MaxFileBytes)
                    {
                        stream.Position = stream.Length;
                        stream.Write(bytes, 0, bytes.Length);
                        return;
                    }
                }
                var previous = Path.Combine(Path.GetDirectoryName(path),
                    Path.GetFileNameWithoutExtension(path) + ".previous.log");
                if (File.Exists(previous))
                {
                    if (new FileInfo(previous).Length > MaxFileBytes)
                    {
                        Disabled = true;
                        return;
                    }
                    File.Delete(previous);
                }
                File.Move(path, previous);
                using (var stream = new FileStream(path, FileMode.CreateNew,
                    FileAccess.Write, FileShare.Read))
                {
                    stream.Write(bytes, 0, bytes.Length);
                }
            }
            catch (Exception)
            {
                Disabled = true;
            }
        }

        private static string AssemblyIdentity(Assembly assembly)
        {
            try { return assembly == null ? "none" : Escape(assembly.FullName); }
            catch (Exception error) { return "unavailable:" + Error(error); }
        }

        private static string ModuleIdentity(Module module, Assembly assembly)
        {
            try
            {
                module = module ?? assembly?.ManifestModule;
                return module == null ? "unavailable" : module.ModuleVersionId.ToString("D");
            }
            catch (Exception error) { return "unavailable:" + Error(error); }
        }

        private static string DynamicStatus(Assembly assembly)
        {
            try { return assembly == null ? "unknown" : assembly.IsDynamic ? "true" : "false"; }
            catch (Exception error) { return "unavailable:" + Error(error); }
        }

        private static string LocationStatus(Assembly assembly)
        {
            try
            {
                return assembly == null ? "unavailable"
                    : string.IsNullOrEmpty(assembly.Location) ? "in-memory" : "on-disk";
            }
            catch (Exception error) { return "unavailable:" + Error(error); }
        }

        private static string Error(Exception error)
        {
            return error?.GetType().Name ?? "unknown";
        }

        private static string Escape(string value)
        {
            value = value ?? "none";
            var take = Math.Min(value.Length, MaxStringChars);
            var text = new StringBuilder(take);
            for (var i = 0; i < take; i++)
            {
                var c = value[i];
                if (c == '\\') text.Append("\\\\");
                else if (c == '\n') text.Append("\\n");
                else if (c == '\r') text.Append("\\r");
                else if (c == '\t') text.Append("\\t");
                else if (char.IsControl(c)) text.Append('?');
                else text.Append(c);
            }
            if (value.Length > take) text.Append("[truncated]");
            return text.ToString();
        }

        public void Dispose()
        {
            disposed = true;
            nativeObservation?.Dispose();
            nativeObservation = null;
            lastDecision = null;
        }

        private sealed class BoundedText
        {
            private readonly StringBuilder text = new StringBuilder();
            private readonly int max;
            internal bool Full { get; private set; }
            internal BoundedText(int maximum) { max = maximum; }
            internal bool Add(string line)
            {
                if (Full) return false;
                if (text.Length + line.Length + 128 > max)
                {
                    Full = true;
                    text.Append("snapshot incomplete=true reason=text-limit\n");
                    return false;
                }
                text.Append(line).Append('\n');
                return true;
            }
            internal void End() { text.Append("snapshot end\n"); }
            public override string ToString() { return text.ToString(); }
        }
    }
}
