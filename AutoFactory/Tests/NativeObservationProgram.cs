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

namespace Game.Data
{
    public sealed class Obj
    {
        public string Def;
        public string Value { get { NativeObservationProgram.Executions++; return Def; } }
        public void OnAfterDeserialize() { NativeObservationProgram.Executions++; }
    }
    public sealed class Being { public string LateDef; }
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
            ReturnConventions();
            HelperPredicateDetails();
            SignatureFailureOrder();
            OperandProgress();
            RelevantTargetsUnderPressure();
            OpcodeForms();
            InvalidIlAndBounds();
            ResolvedTargets();
            SchedulingAndGrowth();
            NewTargetsUnderPressure();
            StableTargetsUnderPressure();
            RelevantContinuation();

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

    private static void ReturnConventions()
    {
        var none = ParameterAttributes.None;
        var retval = ParameterAttributes.Retval;
        var flags = new[] { none, retval, ParameterAttributes.Out, retval | ParameterAttributes.Optional,
            retval | ParameterAttributes.In, (ParameterAttributes)0x40, retval | (ParameterAttributes)0x40 };
        foreach (var mono in new[] { false, true })
        foreach (var probe in flags)
        foreach (var target in flags)
        {
            var valid = mono ? probe == retval && target == retval : probe == none && target == none;
            Check(NativeShapeValidation.MatchesPlainReturn(mono, -1, probe, -1, target) == valid,
                $"return convention mono={mono} probe={probe} target={target}");
            Check(!NativeShapeValidation.MatchesPlainReturn(mono, 0, probe, -1, target), "invalid probe position");
            Check(!NativeShapeValidation.MatchesPlainReturn(mono, -1, probe, -2, target), "invalid target position");
        }
    }

    private static void HelperPredicateDetails()
    {
        var family = "MonoMod.Utils.GetManagedSizeHelper";
        var positive = NativeShapeValidation.Inspect(NativeShapeFixtures.Build(true), family);
        foreach (var label in new[] { "helper-name", "helper-method-attributes", "helper-implementation-flags",
            "helper-calling-convention", "helper-return-type", "helper-generic-definition", "helper-parameter-count",
            "helper-method-custom-attributes", "helper-return-attributes", "helper-return-custom-attributes",
            "helper-return-optional-modifiers", "helper-return-required-modifiers" })
            Check(positive.Details.Contains("predicate=" + label + " result=Match"), "exact positive predicate " + label);
        foreach (var entry in new[] { ("method-name", "helper-name"), ("method-attributes", "helper-method-attributes"),
            ("calling-convention", "helper-calling-convention"), ("return-type", "helper-return-type"),
            ("return-retval", "helper-return-attributes"), ("return-extra", "helper-return-attributes"),
            ("implementation-flags", "helper-implementation-flags"), ("parameter-count", "helper-parameter-count") })
        {
            var result = NativeShapeValidation.Inspect(NativeShapeFixtures.Build(true, entry.Item1), family);
            File.AppendAllText(Path.Combine(root, "helper-negative-details.txt"), entry.Item1 + " " + result.Status + " " + result.Details + "\n");
            if (entry.Item1 == "calling-convention" && result.Status == "Unavailable")
            {
                Check(result.Details.Contains("metadata-error=ReflectionTypeLoadException"), "generic varargs fixture unavailable at host type loader");
                File.AppendAllText(Path.Combine(root, "fixture-limitations.txt"), "Generic varargs helper rejected by host type loader; negative calling-convention predicate not exercised.\n");
                continue;
            }
            Check(result.Status == "Rejected", "helper diagnostic preserves strict refusal " + entry.Item1);
            Check(result.Details.Contains("predicate=" + entry.Item2 + " result=Rejected"), "exact failed predicate " + entry.Item2);
            Check(result.CompletePEValidation == "Unavailable", "predicate detail cannot promote PE approval");
        }
        var generic = NativeShapeValidation.Inspect(NativeShapeFixtures.Build(true, "generic-attributes"), family);
        Check(generic.Status == "Rejected" && generic.Details.Contains("failed=helper-generic-parameter"), "generic flags remain strict");
    }

    private static void SignatureFailureOrder()
    {
        var evaluator = typeof(NativeShapeValidation).GetMethod("Signature", BindingFlags.Static | BindingFlags.NonPublic).MakeGenericMethod(typeof(int));
        foreach (var unavailableFirst in new[] { false, true })
        {
            var facets = new List<string>(); string first = null; var reads = 0;
            foreach (var unavailable in new[] { unavailableFirst, !unavailableFirst })
            {
                object[] args = { "fixture", (Func<int>)(() => { reads++; if (unavailable) throw new NotSupportedException(); return 1; }),
                    (Func<int, bool>)(_ => false), (Func<int, string>)(n => n.ToString()), facets, first };
                evaluator.Invoke(null, args); first = (string)args[5];
            }
            Check(first == (unavailableFirst ? "Unavailable" : "Rejected"), "first helper predicate failure retains ordered status");
            Check(reads == 2, "each helper predicate metadata read occurs once");
        }
        foreach (var matches in new[] { true, false })
        {
            var facets = new List<string>(); object[] args = { "fixture", (Func<int>)(() => 1),
                (Func<int, bool>)(_ => matches), (Func<int, string>)(_ => throw new NotSupportedException()), facets, null };
            evaluator.Invoke(null, args);
            Check((string)args[5] == (matches ? null : "Rejected"), "actual-value formatting failure cannot alter predicate status");
            Check(facets.Single().Contains("result=" + (matches ? "Match" : "Rejected")), "actual-value failure retains exact predicate result label");
        }
    }
    private static void RelevantTargetsUnderPressure()
    {
        var module = NewModule("MessagePack.Resolvers.DynamicObjectResolver");
        for (var i = 0; i < 180; i++) EmitFormatter(module, "UnrelatedFormatter" + i, typeof(ObservationTarget));
        EmitFormatter(module, "Game_Data_ObjFormatterSpoof", typeof(ObservationTarget));
        foreach (var name in new[] { "Game.Data.Obj", "Game.Data.Being", "Game.Systems.Items.ObjDataData" })
        {
            var target = module.DefineType(name, TypeAttributes.Public);
            target.DefineField("Def", typeof(string), FieldAttributes.Public);
            EmitFormatter(module, name.Replace(".", "_") + "Formatter", target.CreateType());
        }
        long now = 0; var output = new List<string>();
        using var observer = new NativeObservation(output.Add, () => new[] { module.Assembly }, () => now, 1000);
        observer.MaybeSample(0);
        var report = string.Join("\n", output);
        File.WriteAllText(Path.Combine(root, "relevant-pressure.txt"), report);
        foreach (var name in new[] { "Game.Data.Obj", "Game.Data.Being", "Game.Systems.Items.ObjDataData" })
            Check(report.Contains("owner=" + name + " member=System.String Def"), "late exact relevant write not starved " + name);
        Check(!report.Contains("owner=ObservationTarget "), "formatter name hint cannot approve an unrelated interface target");
        Check(report.Contains("reason=type-limit max=128"), "relevance selection retains explicit metadata inspection cap");
        Check(observer.OperandCount <= 512, "relevance ordering preserves world operand budget");
        now = 5000; observer.MaybeSample(0); now = 15000; observer.MaybeSample(0);
        Check(observer.SampleCount == 3 && observer.OperandCount <= 512, "three relevant samples retain total budgets");
        Check(output.All(s => System.Text.Encoding.UTF8.GetByteCount(s) <= 128 * 1024), "relevance reports retain UTF8 text cap");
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
        Check(initial.Contains("FirstFormatter") && initial.Contains("Game.Data.Obj"), "formatter-to-T mapping observed");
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
        EmitFormatter(module, "LateUniqueFormatter", typeof(Game.Data.Being));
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
        Check(!later.Contains("owner=StableTarget"), "unrelated stable formatter targets receive aggregate-only inventory");
        Check(observer.OperandCount <= 512, "stable formatter pressure preserves world operand bound");
    }
    private static void RelevantContinuation()
    {
        var module = NewModule("MessagePack.Resolvers.DynamicObjectResolver");
        var targetBuilder = module.DefineType("Game.Data.Obj", TypeAttributes.Public);
        for (var i = 0; i < 230; i++) targetBuilder.DefineField("Field" + i.ToString("D3"), typeof(string), FieldAttributes.Public);
        var target = targetBuilder.CreateType();
        var formatter = module.DefineType("MessagePack.Formatters.LongRelevant", TypeAttributes.Public);
        formatter.AddInterfaceImplementation(typeof(MessagePack.Formatters.IMessagePackFormatter<>).MakeGenericType(target));
        var serialize = formatter.DefineMethod("Serialize", MethodAttributes.Public | MethodAttributes.Virtual, typeof(void), new[] { target });
        serialize.GetILGenerator().Emit(OpCodes.Ret);
        var deserialize = formatter.DefineMethod("Deserialize", MethodAttributes.Public | MethodAttributes.Virtual, target, Type.EmptyTypes);
        var il = deserialize.GetILGenerator();
        foreach (var field in target.GetFields()) { il.Emit(OpCodes.Ldnull); il.Emit(OpCodes.Ldnull); il.Emit(OpCodes.Stfld, field); }
        il.Emit(OpCodes.Ldnull); il.Emit(OpCodes.Ret); formatter.CreateType();
        long now = 0; var output = new List<string>();
        using var observer = new NativeObservation(output.Add, () => new[] { module.Assembly }, () => now, 1000);
        observer.MaybeSample(0); var first = string.Join("\n", output); var count = output.Count;
        Check(first.Contains("Field000") && !first.Contains("Field229"), "long relevant body stops at original sample budget");
        now = 5000; observer.MaybeSample(0); var next = string.Join("\n", output.Skip(count));
        Check(next.Contains("Field229"), "next sample resumes pending relevant operands");
        Check(!next.Contains("member=System.String Field000 "), "continuation does not repeat early relevant operands");
        Check(observer.OperandCount <= 512, "continuation remains within original world operand budget");
    }
    private static void OperandProgress()
    {
        var bytes = new byte[] { 0x7d, 1, 0, 0, 4, 0x7d, 2, 0, 0, 4, 0x7d, 3, 0, 0, 4, 0x2a };
        var progress = new IlObservation.Progress(); var output = new List<string>(); var calls = 0; var remaining = 3;
        var complete = IlObservation.Analyze(bytes, (t, k) => { calls++; return "field=" + t; }, output.Add, ref remaining, progress, _ => false);
        Check(!complete && !progress.Finished && progress.NextOperand == 0, "rejected output retains incomplete unprinted operand cursor");
        Check(calls == 1 && remaining == 2, "rejected text still consumes one resolution attempt");
        remaining = 1;
        IlObservation.Analyze(bytes, (t, k) => "field=" + t, output.Add, ref remaining, progress, _ => true);
        Check(progress.NextOperand == 1 && !progress.Finished && remaining == 0, "accepted bounded output advances exactly one operand");
        remaining = 2;
        complete = IlObservation.Analyze(bytes, (t, k) => "field=" + t, output.Add, ref remaining, progress, _ => true);
        Check(complete && progress.Finished && progress.NextOperand == 3, "later bounded pass completes remaining operands");
        var method = typeof(ObservationTarget).GetMethod("OnAfterDeserialize"); var observed = new IlObservation.Progress(); remaining = 20;
        IlObservation.Observe(method, output.Add, ref remaining, observed, _ => true);
        observed.Body[0] ^= 1; observed.Signature = "changed fixture snapshot"; observed.NextOperand = 999;
        remaining = 20; output.Clear(); IlObservation.Observe(method, output.Add, ref remaining, observed, _ => true);
        Check(output.Any(s => s.Contains("reason=body-or-signature-changed cursorReset=true")) && observed.NextOperand < 999,
            "changed body/signature snapshot resets continuation before observation");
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
        target ??= typeof(Game.Data.Obj);
        var type = module.DefineType("MessagePack.Formatters." + name, TypeAttributes.Public | TypeAttributes.Sealed);
        type.AddInterfaceImplementation(typeof(MessagePack.Formatters.IMessagePackFormatter<>).MakeGenericType(target));
        type.DefineDefaultConstructor(MethodAttributes.Public);
        var serialize = type.DefineMethod("Serialize", MethodAttributes.Public | MethodAttributes.Virtual,
            typeof(void), new[] { target });
        var il = serialize.GetILGenerator();
        il.Emit(OpCodes.Ldarg_1); il.Emit(OpCodes.Ldstr, "unexecuted"); il.Emit(OpCodes.Stfld, target.GetField("Def") ?? target.GetField("LateDef"));
        if (target.GetProperty("Value") != null)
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
