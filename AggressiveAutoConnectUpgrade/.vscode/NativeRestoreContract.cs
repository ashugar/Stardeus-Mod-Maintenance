using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using Game;
using Game.Components;
using Game.Data;
using Game.Systems.Electricity;
using HarmonyLib;
using KL.Utils;

namespace AggressiveAutoConnectUpgrade;

internal static class NativeRestoreContract
{
    internal static bool Matches(MethodInfo original)
    {
        var body = original?.GetMethodBody();
        return original?.DeclaringType == typeof(ElectricNodeComp)
            && original.Name == "TryRestoreConnections"
            && !original.IsStatic && original.ReturnType == typeof(bool)
            && original.GetParameters().Length == 0 && body != null
            && body.ExceptionHandlingClauses.Count == 0
            && MatchesInstructions(ReadInstructions(original));
    }

    // Read metadata directly so validation is independent of Harmony's detour
    // backend and never executes Core code.
    internal static List<CodeInstruction> ReadInstructions(MethodInfo original)
    {
        byte[] bytes = original.GetMethodBody().GetILAsByteArray();
        var opcodes = typeof(OpCodes).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => field.FieldType == typeof(OpCode))
            .Select(field => (OpCode)field.GetValue(null))
            .ToDictionary(opcode => opcode.Value);
        var code = new List<CodeInstruction>();
        var byOffset = new Dictionary<int, CodeInstruction>();
        var branches = new List<(CodeInstruction Branch, int Target)>();
        for (int cursor = 0; cursor < bytes.Length;)
        {
            int offset = cursor;
            short value = bytes[cursor++];
            if (value == 0xfe) value = unchecked((short)(0xfe00 | bytes[cursor++]));
            OpCode opcode = opcodes[value];
            var instruction = new CodeInstruction(opcode);
            byOffset.Add(offset, instruction);
            code.Add(instruction);
            switch (opcode.OperandType)
            {
                case OperandType.InlineNone: break;
                case OperandType.ShortInlineBrTarget:
                    int displacement = unchecked((sbyte)bytes[cursor++]);
                    branches.Add((instruction, cursor + displacement));
                    break;
                case OperandType.InlineBrTarget:
                    int jump = BitConverter.ToInt32(bytes, cursor);
                    cursor += 4;
                    branches.Add((instruction, cursor + jump));
                    break;
                case OperandType.ShortInlineVar:
                case OperandType.ShortInlineI:
                    instruction.operand = bytes[cursor++];
                    break;
                case OperandType.InlineVar:
                    instruction.operand = BitConverter.ToUInt16(bytes, cursor);
                    cursor += 2;
                    break;
                case OperandType.InlineI:
                    instruction.operand = BitConverter.ToInt32(bytes, cursor);
                    cursor += 4;
                    break;
                case OperandType.InlineString:
                    instruction.operand = original.Module.ResolveString(BitConverter.ToInt32(bytes, cursor));
                    cursor += 4;
                    break;
                case OperandType.InlineMethod:
                case OperandType.InlineField:
                case OperandType.InlineType:
                    instruction.operand = original.Module.ResolveMember(BitConverter.ToInt32(bytes, cursor));
                    cursor += 4;
                    break;
                default:
                    return new List<CodeInstruction>();
            }
        }

        if (branches.Count > 0)
        {
            var generator = new DynamicMethod("ReadRestoreContract", typeof(void), Type.EmptyTypes).GetILGenerator();
            foreach (var branch in branches)
            {
                Label label = generator.DefineLabel();
                branch.Branch.operand = label;
                byOffset[branch.Target].labels.Add(label);
            }
        }
        return code;
    }

    internal static bool MatchesInstructions(IEnumerable<CodeInstruction> instructions)
    {
        var labels = new Dictionary<Label, int>();
        var code = new List<CodeInstruction>();
        foreach (CodeInstruction instruction in instructions)
        {
            foreach (Label label in instruction.labels) labels.Add(label, code.Count);
            if (instruction.opcode != OpCodes.Nop) code.Add(instruction);
        }

        if (code.Count < 6 || code[0].opcode != OpCodes.Ldarg_0
            || !IsSnapshotField(code[1], OpCodes.Ldfld)
            || (code[2].opcode != OpCodes.Brtrue && code[2].opcode != OpCodes.Brtrue_S)
            || !(code[2].operand is Label entryLabel)
            || !labels.TryGetValue(entryLabel, out int entry) || entry < 5
            || code[3].opcode != OpCodes.Ldc_I4_0 || code[4].opcode != OpCodes.Ret)
        {
            return false;
        }

        int clear = code.FindIndex(i => IsSnapshotField(i, OpCodes.Stfld));
        if (clear <= entry + 1 || code[clear - 2].opcode != OpCodes.Ldarg_0
            || code[clear - 1].opcode != OpCodes.Ldnull
            || code.Count(i => i.opcode == OpCodes.Stfld) != 1) return false;

        int connect = code.FindIndex(i => i.operand is MethodInfo method && IsNativeConnect(method));
        if (connect < entry || connect >= clear) return false;

        var pending = new List<(int Index, bool Consumed)>();
        var visited = new HashSet<(int, bool)>();
        pending.Add((entry, false));
        bool reachesReturn = false;
        bool nativeLoop = false;
        while (pending.Count != 0)
        {
            int last = pending.Count - 1;
            var state = pending[last];
            pending.RemoveAt(last);
            int index = state.Index;
            if (index < entry || index >= code.Count) return false;
            if (!visited.Add(state)) continue;
            CodeInstruction instruction = code[index];
            if (instruction.opcode == OpCodes.Ret)
            {
                if (!state.Consumed) return false;
                reachesReturn = true;
                continue;
            }

            bool consumed = state.Consumed || index == clear;
            if (index == clear && state.Consumed) return false;
            FlowControl control = instruction.opcode.FlowControl;
            if (control == FlowControl.Branch || control == FlowControl.Cond_Branch)
            {
                if (!(instruction.operand is Label label) || !labels.TryGetValue(label, out int target)
                    || target == clear || target == clear - 1) return false;
                nativeLoop |= target <= connect && index > connect && !consumed;
                pending.Add((target, consumed));
                if (control == FlowControl.Branch) continue;
            }
            else if (index != clear && !IsReviewedOperation(instruction))
            {
                return false;
            }
            pending.Add((index + 1, consumed));
        }
        return reachesReturn && nativeLoop && visited.Contains((connect, false));
    }

    private static bool IsSnapshotField(CodeInstruction instruction, OpCode opcode)
    {
        return instruction.opcode == opcode && instruction.operand is FieldInfo field
            && field.DeclaringType == typeof(ElectricNodeComp)
            && field.Name == nameof(ElectricNodeComp.ConnectionsToRestore)
            && field.FieldType == typeof(int[]);
    }

    private static bool IsNativeConnect(MethodInfo method)
    {
        return method.DeclaringType == typeof(ElectricitySys) && method.Name == "TryConnect"
            && !method.IsStatic && method.ReturnType == typeof(bool)
            && HasParameters(method, typeof(ElectricNodeComp), typeof(ElectricNodeComp), typeof(string).MakeByRefType());
    }

    private static bool HasParameters(MethodInfo method, params Type[] types)
    {
        return method.GetParameters().Select(parameter => parameter.ParameterType).SequenceEqual(types);
    }

    private static bool IsReviewedOperation(CodeInstruction instruction)
    {
        OpCode opcode = instruction.opcode;
        if (opcode == OpCodes.Call || opcode == OpCodes.Callvirt)
        {
            if (!(instruction.operand is MethodInfo method)) return false;
            if (IsNativeConnect(method)) return true;
            if (method.DeclaringType == typeof(GameState) && method.Name == "FindEntity"
                && method.IsGenericMethod && method.GetGenericArguments().SequenceEqual(new[] { typeof(Tile) })
                && method.ReturnType == typeof(Tile) && HasParameters(method, typeof(int))) return true;
            if (method.DeclaringType == typeof(A) && method.Name == "get_Grid"
                && method.ReturnType == typeof(ElectricitySys) && HasParameters(method)) return true;
            if (method.DeclaringType != typeof(D) || method.Name != "Warn"
                || !method.IsStatic || method.ReturnType != typeof(void)) return false;
            Type[] args = method.GetParameters().Select(parameter => parameter.ParameterType).ToArray();
            return args.Length >= 2 && args[0] == typeof(string) && args.Skip(1).All(arg => arg == typeof(object));
        }
        if (opcode == OpCodes.Ldfld)
        {
            if (IsSnapshotField(instruction, OpCodes.Ldfld)) return true;
            if (!(instruction.operand is FieldInfo field)) return false;
            return (field.DeclaringType == typeof(BaseComponent<ElectricNodeComp>)
                    && (field.Name == "S" && field.FieldType == typeof(GameState)
                        || field.Name == "Tile" && field.FieldType == typeof(Tile)))
                || (field.DeclaringType == typeof(Entity) && field.Name == "IsActive" && field.FieldType == typeof(bool))
                || (field.DeclaringType == typeof(Tile) && field.Name == "ENode" && field.FieldType == typeof(ElectricNodeComp));
        }
        return opcode == OpCodes.Ldarg_0 || opcode == OpCodes.Ldlen || opcode == OpCodes.Conv_I4
            || opcode == OpCodes.Ldelem_I4 || opcode == OpCodes.Add || opcode == OpCodes.Ceq
            || opcode == OpCodes.Ldstr || opcode == OpCodes.Ldnull
            || (opcode == OpCodes.Box && Equals(instruction.operand, typeof(int)))
            || opcode.Name.StartsWith("ldloc", StringComparison.Ordinal)
            || opcode.Name.StartsWith("stloc", StringComparison.Ordinal)
            || opcode.Name.StartsWith("ldc.i4", StringComparison.Ordinal);
    }
}
