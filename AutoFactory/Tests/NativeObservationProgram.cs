using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using AutoFactory;

public sealed class ObservationHolder<T>
{
    public T Field;
    public T Property { get; set; }
    public void OnBeforeSerialize() { NativeObservationProgram.Executions++; }
}

internal static class NativeObservationProgram
{
    internal static int Executions;
    private static int checks;
    private static readonly BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception("FAIL: " + message);
        checks++;
    }
    private static void Main()
    {
        OpcodeForms();
        InvalidIlAndBounds();
        ResolvedTargets();
        Console.WriteLine($"PASS {checks} guard IL decoder assertions.");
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

}
