using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using AutoFactory;

namespace MessagePack.Formatters
{
    // Metadata-only stand-in. The observer must not call a formatter factory.
    public interface IMessagePackFormatter<T>
    {
        void Serialize(T value);
        T Deserialize();
    }
}

public sealed class ObservationTarget
{
    public string Def;
    public string Value { get { NativeObservationProgram.Executions++; return Def; } set { NativeObservationProgram.Executions++; Def = value; } }
    public void OnAfterDeserialize() { NativeObservationProgram.Executions++; }
}

public sealed class ObservationHolder<T>
{
    public T Field;
    public T Property { get; set; }
    public void OnBeforeSerialize() { NativeObservationProgram.Executions++; }
}

public sealed class LateObservationTarget
{
    public string LateDef;
}

internal static class NativeObservationProgram
{
    internal static int Executions;
    private static int checks;
    private static readonly BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
    private static string root;

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception("FAIL: " + message);
        checks++;
    }

    private static void Main()
    {
        root = Environment.GetEnvironmentVariable("NATIVE_OBSERVATION_TEST_ROOT")
            ?? Path.Combine(Path.GetTempPath(), "AF-NativeObservation-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        var stdout = Console.Out; var stderr = Console.Error;
        var capturedOut = new StringWriter(); var capturedError = new StringWriter();
        Console.SetOut(capturedOut); Console.SetError(capturedError);
        try
        {
            FixedShapes();
            OpcodeForms();
            InvalidIlAndBounds();
            ResolvedTargets();
            SchedulingAndGrowth();
            NewTargetsUnderPressure();
            StableTargetsUnderPressure();
            DelaysFailuresAndDispose();
            ReentrantAndUnicode();
            ScopeIntegration();
            Check(Executions == 0, "metadata observation never executes observed getters/callbacks/methods");
            Check(capturedOut.ToString().Length == 0 && capturedError.ToString().Length == 0,
                "production observation does not use console/Player.log fallback");
        }
        finally { Console.SetOut(stdout); Console.SetError(stderr); }
        Console.WriteLine("PASS " + checks + " native-observation assertions using actual production sources.");
        Console.WriteLine("Isolated .NET metadata/IL fixtures only; no native Mono, Unity, game state, serializer execution, save/load or FPS.");
        Console.WriteLine("Retained test output: " + root);
    }

    private static void FixedShapes()
    {
        foreach (var helper in new[] { false, true })
        {
            var family = helper ? "MonoMod.Utils.GetManagedSizeHelper" : "HarmonySharedState";
            var first = NativeShapeFixtures.Build(helper);
            var second = NativeShapeFixtures.Build(helper);
            Check(!first.IsDynamic && first.Location == "", family + " ordinary in-memory fixture");
            var result = NativeShapeValidation.Inspect(first, family);
            File.WriteAllText(Path.Combine(root, helper ? "helper-shape.txt" : "holder-shape.txt"), result.Status + "\n" + result.Details + "\nidentity=" + first.FullName + " flags=" + first.GetName().Flags + " culture=" + first.GetName().CultureName + " key=" + (first.GetName().GetPublicKey()?.Length ?? 0));
            Check(result.Status == "Match", family + " exact reflected shape");
            Check(result.CompletePEValidation == "Unavailable", family + " never claims complete native PE verification");
            Check(NativeShapeValidation.Inspect(second, family).Status == "Match", family + " accepts different nonempty MVID");
            Check(first.ManifestModule.ModuleVersionId != second.ManifestModule.ModuleVersionId, family + " fixture MVIDs differ");
            var common = new[] { "extra-reference", "extra-field", "extra-method", "extra-type", "constructor", "type-flags", "global-field", "corelib-token", "assembly-retargetable", "assembly-windows-runtime" };
            foreach (var mutation in common.Concat(helper
                ? new[] { "sizeof-concrete", "sizeof-type-parameter", "extra-il", "return-type", "body-init-locals", "body-max-stack" }
                : new[] { "field-name", "field-type" }))
            {
                Assembly bad;
                try { bad = NativeShapeFixtures.Build(helper, mutation); }
                catch (FileLoadException) when (mutation == "assembly-windows-runtime")
                {
                    File.AppendAllText(Path.Combine(root, "fixture-limitations.txt"), family + " WindowsRuntime identity rejected by host loader; production identity branch not exercised.\n");
                    continue;
                }
                var outcome = NativeShapeValidation.Inspect(bad, family);
                Check(outcome.Status != "Match", family + " refuses " + mutation);
                Check(outcome.CompletePEValidation == "Unavailable", family + " incomplete PE remains explicit " + mutation);
            }
            Check(NativeShapeValidation.Inspect(NativeShapeFixtures.Build(helper, mvid: Guid.Empty), family).Status != "Match",
                family + " empty MVID refusal");
        }
        var generated = NewModule("NativeShapeDynamic");
        var dynamicResult = NativeShapeValidation.Inspect(generated.Assembly, "HarmonySharedState");
        Check(dynamicResult.Status != "Match", "dynamic assembly cannot pass ordinary fixed shape");
        Check(dynamicResult.CompletePEValidation == "Unavailable", "dynamic full PE unavailable");
        Check(NativeShapeValidation.Inspect(null, "HarmonySharedState").Status != "Match", "missing assembly unavailable");
        Check(NativeShapeValidation.Inspect(new InaccessibleAssembly(), "HarmonySharedState").Status == "Unavailable",
            "inaccessible reflection metadata is unavailable, not native verification");
    }

    private static void OpcodeForms()
    {
        var seen = new HashSet<ushort>();
        foreach (var field in typeof(OpCodes).GetFields(BindingFlags.Public | BindingFlags.Static))
        {
            // Tests may read BCL constants; production uses a compile-time table.
            if (field.FieldType != typeof(OpCode)) continue;
            var op = (OpCode)field.GetValue(null);
            var value = unchecked((ushort)op.Value);
            if (!seen.Add(value) || op.Name.StartsWith("prefix", StringComparison.Ordinal)) continue;
            var bytes = new List<byte>();
            if (op.Size == 2) bytes.Add((byte)(value >> 8));
            bytes.Add((byte)value);
            var token = op.OperandType switch
            {
                OperandType.InlineField => 0x04000001,
                OperandType.InlineMethod => 0x06000001,
                OperandType.InlineType => 0x02000001,
                OperandType.InlineTok => 0x02000001,
                OperandType.InlineString => 0x70000001,
                OperandType.InlineSig => 0x11000001,
                _ => 0
            };
            var size = op.OperandType switch
            {
                OperandType.InlineNone => 0,
                OperandType.ShortInlineBrTarget or OperandType.ShortInlineI or OperandType.ShortInlineVar => 1,
                OperandType.InlineVar => 2,
                OperandType.InlineI8 or OperandType.InlineR => 8,
                _ => 4
            };
            if (size == 4) bytes.AddRange(BitConverter.GetBytes(token));
            else bytes.AddRange(new byte[size]);
            bytes.Add(0x2a);
            var output = new List<string>(); var remaining = 512;
            var complete = IlObservation.Analyze(bytes.ToArray(), (t, k) => "resolved:" + k + ":" + t.ToString("X8"), output.Add, ref remaining);
            Check(op == OpCodes.Calli ? !complete : complete, "operand form parsed: " + op.Name + " / " + op.OperandType);
        }
        Check(seen.Count > 200, "full BCL opcode inventory exercised");
        foreach (var field in typeof(OpCodes).GetFields(BindingFlags.Public | BindingFlags.Static))
        {
            if (field.FieldType != typeof(OpCode)) continue;
            var op = (OpCode)field.GetValue(null); var value = unchecked((ushort)op.Value);
            var index = op.Size == 2 ? 256 + (value & 255) : value;
            Check(IlOpcodeTable.Names[index] == op.Name, "compiled opcode name matches BCL " + op.Name);
        }
    }

    private static void InvalidIlAndBounds()
    {
        var bad = new[]
        {
            new byte[] { 0xfe }, new byte[] { 0x28, 0x01 },
            new byte[] { 0x45, 0xff, 0xff, 0xff, 0x7f },
            new byte[] { 0x45, 0xff, 0xff, 0xff, 0xff },
            new byte[] { 0x45, 1, 0, 0, 0 },
            new byte[] { 0xff }, new byte[] { 0xf8 }, new byte[] { 0xfe, 0xff }
        };
        foreach (var body in bad)
        {
            var output = new List<string>(); var left = 512;
            Check(!IlObservation.Analyze(body, (t, k) => "resolved", output.Add, ref left),
                "malformed IL refused " + BitConverter.ToString(body));
            Check(output.Count > 0, "malformed coverage marker emitted");
        }
        foreach (var body in new[] { new byte[16385], Enumerable.Repeat((byte)0, 4097).ToArray() })
        {
            var output = new List<string>(); var left = 512;
            Check(!IlObservation.Analyze(body, (t, k) => "resolved", output.Add, ref left), "body/instruction budget is incomplete");
        }
        var call = new byte[] { 0x28, 1, 0, 0, 6, 0x2a };
        var log = new List<string>(); var budget = 0; var called = 0;
        Check(!IlObservation.Analyze(call, (t, k) => { called++; return "resolved"; }, log.Add, ref budget), "operand quota incomplete");
        Check(called == 0, "resolver not called past operand quota");
        log.Clear(); budget = 512;
        Check(!IlObservation.Analyze(call, (t, k) => throw new ArgumentException("unresolved fixture"), log.Add, ref budget), "token resolution failure incomplete");
        Check(string.Join("\n", log).Contains("06000001", StringComparison.OrdinalIgnoreCase), "unresolved raw token retained");
        // Address-taking, indirect stores, block stores and calli must not vanish.
        var writes = new byte[] { 0x7c, 1, 0, 0, 4, 0x7f, 1, 0, 0, 4, 0x51, 0xfe, 0x17, 0xfe, 0x18, 0x29, 1, 0, 0, 0x11, 0x2a };
        log.Clear(); budget = 512;
        IlObservation.Analyze(writes, (t, k) => "resolved:" + k, log.Add, ref budget);
        var text = string.Join("\n", log);
        foreach (var name in new[] { "ldflda", "ldsflda", "stind", "cpblk", "initblk", "calli" })
            Check(text.Contains(name, StringComparison.OrdinalIgnoreCase), "write/call category retained " + name);
    }

    private static void GenericBody<T>(ObservationHolder<T> target, T value)
    {
        target.Field = value;
        target.Property = value;
        target.OnBeforeSerialize();
    }

    private static void ResolvedTargets()
    {
        var method = typeof(NativeObservationProgram).GetMethod("GenericBody", All);
        var body = method.GetMethodBody().GetILAsByteArray();
        var output = new List<string>(); var left = 512;
        var complete = IlObservation.Analyze(body, (token, kind) =>
        {
            var typeArgs = method.DeclaringType.GetGenericArguments(); var methodArgs = method.GetGenericArguments();
            if (kind == "field") return method.Module.ResolveField(token, typeArgs, methodArgs).ToString();
            if (kind == "method") return method.Module.ResolveMethod(token, typeArgs, methodArgs).ToString();
            if (kind == "type") return method.Module.ResolveType(token, typeArgs, methodArgs).ToString();
            return method.Module.ResolveMember(token, typeArgs, methodArgs).ToString();
        }, output.Add, ref left);
        Check(complete, "compiled generic field/method operands resolve semantically");
        var text = string.Join("\n", output);
        Check(text.Contains("Field") && text.Contains("set_Property") && text.Contains("OnBeforeSerialize"), "field/setter/callback targets observed");
    }

    private static void SchedulingAndGrowth()
    {
        var module = NewModule("MessagePack.Resolvers.DynamicObjectResolver");
        EmitFormatter(module, "FirstFormatter");
        var emitted = module.Assembly;
        long now = 0; var clockReads = 0; var output = new List<string>();
        using var observer = new NativeObservation(output.Add, () => new[] { emitted }, () => { clockReads++; return now; }, 1000);
        observer.MaybeSample(0);
        Check(observer.SampleCount == 1, "first sample immediately");
        var initial = string.Join("\n", output);
        Check(initial.Contains("FirstFormatter") && initial.Contains("ObservationTarget"), "formatter-to-T mapping observed");
        Check(initial.Contains("completePEValidation=Unavailable"), "sample never promotes reflected metadata to complete PE proof");
        var lines = output.Count; now = 4999; observer.MaybeSample(0);
        Check(observer.SampleCount == 1 && output.Count == lines, "deadline gate does no early reflection/write");
        var mvid = emitted.ManifestModule.ModuleVersionId; var loads = 0;
        AssemblyLoadEventHandler listener = (_, _) => loads++;
        AppDomain.CurrentDomain.AssemblyLoad += listener;
        try { EmitFormatter(module, "SecondFormatter"); }
        finally { AppDomain.CurrentDomain.AssemblyLoad -= listener; }
        Check(loads == 0 && emitted.ManifestModule.ModuleVersionId == mvid, "existing assembly grows without new AssemblyLoad/MVID");
        now = 5000; observer.MaybeSample(0);
        Check(observer.SampleCount == 2 && string.Join("\n", output).Contains("SecondFormatter"), "same-generation growth observed");
        now = 15000; observer.MaybeSample(0);
        Check(observer.SampleCount == 3, "third bounded sample");
        var reads = clockReads; now = 999999; for (var i = 0; i < 10; i++) observer.MaybeSample(100);
        Check(clockReads == reads && observer.SampleCount == 3, "after terminal budget no clock reads or samples");
        Check(Executions == 0, "emitted code never executed");
    }

    private static void DelaysFailuresAndDispose()
    {
        long now = 0; var reads = 0; var output = new List<string>();
        using (var observer = new NativeObservation(output.Add, () => Array.Empty<Assembly>(), () => { reads++; return now; }, 1000))
        {
            observer.MaybeSample(0); now = 20000; observer.MaybeSample(0);
            var samples = observer.SampleCount; var oldReads = reads;
            now++; observer.MaybeSample(0);
            Check(samples == 2 && observer.SampleCount == samples, "late access skips catch-up burst");
            Check(reads == oldReads, "late terminal sample stops clock reads");
        }
        var disposed = new NativeObservation(output.Add, () => throw new Exception("must not enumerate"), () => { reads++; return now; }, 1000);
        disposed.Dispose(); var before = reads; disposed.MaybeSample(0);
        Check(reads == before && disposed.SampleCount == 0, "disposed observer neither clocks nor enumerates");
        using (var failure = new NativeObservation(_ => throw new IOException("fixture"), () => Array.Empty<Assembly>(), () => 0, 1000))
        {
            failure.MaybeSample(0);
            Check(failure.Disabled, "writer failure disables observer quietly");
            failure.MaybeSample(0);
        }
        using (var failure = new NativeObservation(output.Add, () => throw new NotSupportedException("fixture"), () => 0, 1000))
        {
            failure.MaybeSample(0);
            Check(failure.Disabled || string.Join("\n", output).Contains("incomplete"), "unavailable metadata is explicit/quiet");
        }
    }

    private static void NewTargetsUnderPressure()
    {
        var module = NewModule("MessagePack.Resolvers.DynamicObjectResolver");
        for (var i = 0; i < 50; i++) EmitFormatter(module, "BusyFormatter" + i);
        long now = 0; var output = new List<string>();
        using var observer = new NativeObservation(output.Add, () => new[] { module.Assembly }, () => now, 1000);
        observer.MaybeSample(0);
        var count = output.Count;
        EmitFormatter(module, "LateUniqueFormatter", typeof(LateObservationTarget));
        now = 5000; observer.MaybeSample(0);
        var later = string.Join("\n", output.Skip(count));
        Check(later.Contains("LateUniqueFormatter"), "late formatter inventory not hidden behind prior methods");
        Check(later.Contains("LateDef"), "late formatter write target receives operand coverage first");
        Check(observer.OperandCount <= 512, "world operand attempts bounded across pressure samples");
        Check(later.Contains("incomplete") || later.Contains("effects=unverified"), "bounded coverage never implies effect approval");
    }

    private static void StableTargetsUnderPressure()
    {
        var module = NewModule("MessagePack.Resolvers.DynamicObjectResolver");
        for (var i = 0; i < 60; i++)
        {
            var target = module.DefineType("StableTarget" + i, TypeAttributes.Public);
            target.DefineField("Def", typeof(string), FieldAttributes.Public);
            EmitFormatter(module, "StableFormatter" + i, target.CreateType());
        }
        long now = 0; var output = new List<string>();
        using var observer = new NativeObservation(output.Add, () => new[] { module.Assembly }, () => now, 1000);
        observer.MaybeSample(0);
        var first = string.Join("\n", output); var count = output.Count;
        now = 5000; observer.MaybeSample(0);
        var later = string.Join("\n", output.Skip(count));
        Check(Enumerable.Range(0, 60).Any(i => !first.Contains("owner=StableTarget" + i + " ")
            && later.Contains("owner=StableTarget" + i + " ")), "later sample covers previously unattempted stable formatter writes");
        Check(later.Contains("priorAttempt=false"), "later stable-method attempts expose prior-attempt state");
        Check(observer.OperandCount <= 512, "stable formatter pressure preserves world operand bound");
    }
    private static void ReentrantAndUnicode()
    {
        long now = 0; var reads = 0; var providers = 0; var writes = 0;
        NativeObservation recursive = null;
        recursive = new NativeObservation(_ => { writes++; recursive.MaybeSample(0); },
            () => { providers++; recursive.MaybeSample(0); return Array.Empty<Assembly>(); },
            () => { reads++; return now; }, 1000);
        using (recursive)
        {
            recursive.MaybeSample(0);
            Check(providers == 1 && writes == 1 && reads == 1 && recursive.SampleCount == 1,
                "reentrant provider/writer neither recurse nor consume extra sample");
            now = 5000; recursive.MaybeSample(0);
            Check(providers == 2 && writes == 2 && !recursive.Disabled, "reentrancy flag clears for later sample");
        }
        var module = NewModule("MessagePack.Resolvers.DynamicObjectResolver");
        for (var i = 0; i < 45; i++) EmitFormatter(module, new string('\u754c', 500) + i);
        var output = new List<string>();
        using var unicode = new NativeObservation(output.Add, () => new[] { module.Assembly }, () => 0, 1000);
        unicode.MaybeSample(0);
        Check(output.Count == 1 && System.Text.Encoding.UTF8.GetByteCount(output[0]) <= 128 * 1024,
            "Unicode serialized sample stays within UTF8 byte cap");
        Check(output[0].Contains("native-observer end"), "footer survives output pressure");
    }

    private static void Set(object value, string name, object fieldValue)
    {
        var field = value.GetType().GetField(name, All);
        if (field == null) throw new Exception("Missing fixture field: " + name);
        field.SetValue(value, fieldValue);
    }

    private static void ScopeIntegration()
    {
        foreach (var missing in new[] { false, true })
        {
            var log = Path.Combine(root, "scope-" + missing, "ObjectIndexScope.log");
            long now = 0; var output = new List<string>();
            var scope = new ObjectIndexScope(log);
            var diagnostics = new ScopeDiagnostics(log, () => Array.Empty<Assembly>(), () => scope.Generation);
            var observer = new NativeObservation(output.Add, () => Array.Empty<Assembly>(), () => now, 1000);
            Set(diagnostics, "nativeObservation", observer);
            Set(scope, "diagnostics", diagnostics);
            if (!missing)
            {
                Set(scope, "reviewedModules", new HashSet<Guid>());
                Set(scope, "supported", false);
                Set(scope, "checkedGeneration", scope.Generation);
            }
            else Set(scope, "reviewedModules", null);
            Check(!scope.IsSupported && observer.SampleCount == 1, "refused scope starts observer " + missing);
            now = 5000;
            Check(!scope.IsSupported && observer.SampleCount == 2, "cached/missing-table path samples without approval " + missing);
            now = 15000;
            Check(!scope.IsSupported && observer.SampleCount == 3, "cached/missing-table final sample " + missing);
            scope.Dispose();
            Check(!scope.IsSupported && observer.SampleCount == 3, "disposed scope stays refused and observer stopped " + missing);
        }
        {
            long now = 0; var output = new List<string>();
            var log = Path.Combine(root, "scope-supported", "ObjectIndexScope.log");
            using var scope = new ObjectIndexScope(log);
            var diagnostics = new ScopeDiagnostics(log, () => Array.Empty<Assembly>(), () => scope.Generation);
            var observer = new NativeObservation(output.Add, () => Array.Empty<Assembly>(), () => now, 1000);
            Set(diagnostics, "nativeObservation", observer); Set(scope, "diagnostics", diagnostics);
            Set(scope, "reviewedModules", new HashSet<Guid>()); Set(scope, "supported", true);
            Set(scope, "checkedGeneration", scope.Generation);
            var generation = scope.Generation;
            Check(scope.IsSupported && observer.SampleCount == 1, "observer retains unchanged cached supported decision");
            now = 5000;
            Check(scope.IsSupported && scope.IsCurrentGeneration(generation), "observation never turns cached approval into a different decision");
        }
    }

    private sealed class InaccessibleAssembly : Assembly
    {
        public override bool IsDynamic => false;
        public override AssemblyName GetName(bool copiedName) => new AssemblyName("HarmonySharedState, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null");
        public override AssemblyName GetName() => GetName(false);
        public override MethodInfo EntryPoint => throw new NotSupportedException("metadata fixture");
    }

    private static ModuleBuilder NewModule(string name)
    {
        return AssemblyBuilder.DefineDynamicAssembly(new AssemblyName(name), AssemblyBuilderAccess.RunAndCollect).DefineDynamicModule(name);
    }

    private static void EmitFormatter(ModuleBuilder module, string name, Type target = null)
    {
        target ??= typeof(ObservationTarget);
        var type = module.DefineType("MessagePack.Formatters." + name, TypeAttributes.Public | TypeAttributes.Sealed);
        type.AddInterfaceImplementation(typeof(MessagePack.Formatters.IMessagePackFormatter<>).MakeGenericType(target));
        type.DefineDefaultConstructor(MethodAttributes.Public);
        var serialize = type.DefineMethod("Serialize", MethodAttributes.Public | MethodAttributes.Virtual,
            typeof(void), new[] { target });
        var il = serialize.GetILGenerator();
        il.Emit(OpCodes.Ldarg_1); il.Emit(OpCodes.Ldstr, "unexecuted"); il.Emit(OpCodes.Stfld, target.GetField("Def") ?? target.GetField("LateDef"));
        if (target == typeof(ObservationTarget))
        {
            il.Emit(OpCodes.Ldarg_1); il.Emit(OpCodes.Callvirt, target.GetProperty("Value").GetMethod); il.Emit(OpCodes.Pop);
            il.Emit(OpCodes.Ldarg_1); il.Emit(OpCodes.Call, target.GetMethod("OnAfterDeserialize"));
        }
        il.Emit(OpCodes.Ret);
        var deserialize = type.DefineMethod("Deserialize", MethodAttributes.Public | MethodAttributes.Virtual,
            target, Type.EmptyTypes);
        il = deserialize.GetILGenerator(); il.Emit(OpCodes.Ldnull); il.Emit(OpCodes.Ret);
        type.CreateType();
    }
}
