using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using Game.Systems.Mental;

namespace OrbotronUpgrade
{
    internal sealed class RecoveryContractResult
    {
        internal readonly bool Supported;
        internal readonly string Reason;
        internal RecoveryContractResult(bool supported, string reason)
        { Supported = supported; Reason = reason; }
    }

    // Evidence identities are deliberately absent. Approval consists only of named
    // method contracts and their symbolic field/call/argument/control-flow proofs.
    internal static class RecoveryNativeContracts
    {
        private static readonly Lazy<RecoveryContractResult> cached =
            new Lazy<RecoveryContractResult>(() => Inspect(typeof(Jobs).Assembly), true);
        internal static RecoveryContractResult Current => cached.Value;

        // Uncached, read-only seam for independent assemblies with semantic mutations.
        internal static RecoveryContractResult Inspect(Assembly assembly)
        {
            try
            {
                var contracts = new RecoveryContractInspection(assembly);
                Run("insertion/slot contracts",contracts.InsertionAndSlots);
                Run("affinity/ability contracts",contracts.AffinitiesAndAbilities);
                Run("native refresh contracts",contracts.RefreshPaths);
                return new RecoveryContractResult(true, "Required native recovery contracts validated.");
            }
            catch (Exception ex)
            {
                string text = ex is RecoveryContractException ? ex.Message :
                    "Unsupported native contract analysis (" + ex.GetType().Name + ").";
                return new RecoveryContractResult(false, text.Length > 320 ? text.Substring(0, 320) : text);
            }
        }
        private static void Run(string group,Action validation)
        {
            try { validation(); }
            catch(RecoveryContractException) { throw; }
            catch(Exception ex) { throw new RecoveryContractException(group+": unsupported analysis ("+ex.GetType().Name+")."); }
        }
    }

    internal sealed class RecoveryContractException : Exception
    {
        internal RecoveryContractException(string message) : base(message) { }
    }

    internal sealed class RecoveryIl
    {
        internal readonly MethodBase Method;
        internal readonly RecoveryInstruction[] Code;
        internal readonly IList<ExceptionHandlingClause> Exceptions;
        internal readonly IList<LocalVariableInfo> Locals;
        internal readonly bool InitLocals;
        private static readonly Dictionary<short, OpCode> opcodes = typeof(OpCodes)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(f => f.FieldType == typeof(OpCode))
            .Select(f => (OpCode)f.GetValue(null)).ToDictionary(op => op.Value);
        internal RecoveryIl(MethodBase method)
        {
            Method = method;
            var body = method.GetMethodBody();
            Require(body != null, "missing managed body");
            Exceptions = body.ExceptionHandlingClauses;
            Locals = body.LocalVariables;
            InitLocals = body.InitLocals;
            var bytes = body.GetILAsByteArray();
            Require(bytes != null && bytes.Length <= 65536, "body resource bound");
            var instructions = new List<RecoveryInstruction>();
            var offsets = new Dictionary<int, int>();
            int position = 0;
            while (position < bytes.Length)
            {
                int offset = position;
                short value = bytes[position++];
                if (value == 0xfe) { Need(bytes, position, 1); value = (short)(0xfe00 | bytes[position++]); }
                Require(opcodes.TryGetValue(value, out var opcode), "unrecognized opcode");
                object operand = null;
                int start = position;
                switch (opcode.OperandType)
                {
                    case OperandType.InlineNone: break;
                    case OperandType.ShortInlineI: Need(bytes, position, 1); operand = (int)(sbyte)bytes[position++]; break;
                    case OperandType.InlineI: Need(bytes, position, 4); operand = BitConverter.ToInt32(bytes, position); position += 4; break;
                    case OperandType.InlineI8: Need(bytes, position, 8); operand = BitConverter.ToInt64(bytes, position); position += 8; break;
                    case OperandType.ShortInlineR: Need(bytes, position, 4); operand = BitConverter.ToSingle(bytes, position); position += 4; break;
                    case OperandType.InlineR: Need(bytes, position, 8); operand = BitConverter.ToDouble(bytes, position); position += 8; break;
                    case OperandType.ShortInlineVar: Need(bytes, position, 1); operand = (int)bytes[position++]; break;
                    case OperandType.InlineVar: Need(bytes, position, 2); operand = (int)BitConverter.ToUInt16(bytes, position); position += 2; break;
                    case OperandType.ShortInlineBrTarget:
                        Need(bytes, position, 1); operand = position + 1 + (sbyte)bytes[position]; position++; break;
                    case OperandType.InlineBrTarget:
                        Need(bytes, position, 4); operand = position + 4 + BitConverter.ToInt32(bytes, position); position += 4; break;
                    case OperandType.InlineSwitch:
                        Need(bytes, position, 4);
                        int count = BitConverter.ToInt32(bytes, position); position += 4;
                        Require(count >= 0 && count <= 512, "switch resource bound");
                        Need(bytes, position, checked(count * 4));
                        int end = position + count * 4;
                        var targets = new int[count];
                        for (int i = 0; i < count; i++) { targets[i] = end + BitConverter.ToInt32(bytes, position); position += 4; }
                        operand = targets; break;
                    case OperandType.InlineField:
                    case OperandType.InlineMethod:
                    case OperandType.InlineType:
                    case OperandType.InlineTok:
                    case OperandType.InlineString:
                        Need(bytes, position, 4);
                        int token = BitConverter.ToInt32(bytes, position); position += 4;
                        var typeArguments = method.DeclaringType?.GetGenericArguments();
                        var methodArguments = method.IsGenericMethod ? method.GetGenericArguments() : null;
                        // A token is used only to resolve this instruction's symbolic operand.
                        if (opcode.OperandType == OperandType.InlineString) operand = method.Module.ResolveString(token);
                        else if (opcode.OperandType == OperandType.InlineField) operand = method.Module.ResolveField(token, typeArguments, methodArguments);
                        else if (opcode.OperandType == OperandType.InlineMethod) operand = method.Module.ResolveMethod(token, typeArguments, methodArguments);
                        else if (opcode.OperandType == OperandType.InlineType) operand = method.Module.ResolveType(token, typeArguments, methodArguments);
                        else operand = method.Module.ResolveMember(token, typeArguments, methodArguments);
                        Require(operand != null, "unresolved symbolic operand"); break;
                    default: throw Failure("unsupported operand " + opcode.OperandType);
                }
                offsets.Add(offset, instructions.Count);
                instructions.Add(new RecoveryInstruction(opcode, operand, offset));
                Require(instructions.Count <= 8192 && position >= start, "instruction resource bound");
            }
            Code = instructions.ToArray();
            foreach (var instruction in Code)
            {
                if (instruction.Op.OperandType == OperandType.InlineBrTarget ||
                    instruction.Op.OperandType == OperandType.ShortInlineBrTarget)
                {
                    Require(offsets.TryGetValue((int)instruction.Operand, out var target), "invalid branch boundary");
                    instruction.Targets = new[] { target };
                }
                else if (instruction.Op.OperandType == OperandType.InlineSwitch)
                {
                    var raw = (int[])instruction.Operand;
                    instruction.Targets = raw.Select(offset => offsets.TryGetValue(offset, out var target) ?
                        target : throw Failure("invalid switch boundary")).ToArray();
                }
            }
        }
        private void Need(byte[] bytes, int position, int count)
        { Require(position >= 0 && count >= 0 && position <= bytes.Length - count, "truncated IL"); }
        internal void Require(bool condition, string reason)
        { if (!condition) throw Failure(reason); }
        internal RecoveryContractException Failure(string reason)
        { return new RecoveryContractException(TypeName(Method.DeclaringType) + "." + Method.Name + ": " + reason); }
        internal bool Calls(MethodBase method) => Code.Any(i => i.Operand is MethodBase m && Same(m, method));
        internal static bool Same(MemberInfo a, MemberInfo b) =>
            a != null && b != null && a.Equals(b);
        internal static string Symbol(MemberInfo member)
        {
            if (member is FieldInfo field)
                return TypeName(field.DeclaringType) + "::" + field.Name + ":" + TypeName(field.FieldType);
            if (member is MethodBase method)
                return TypeName(method.DeclaringType) + "::" + method.Name + "(" +
                    string.Join(",", method.GetParameters().Select(p => TypeName(p.ParameterType))) + "):" +
                    (method is MethodInfo mi ? TypeName(mi.ReturnType) : "System.Void") +
                    (method.IsStatic ? ":static" : ":instance");
            return TypeName(member as Type);
        }
        internal static string TypeName(Type type)
        {
            if (type == null) return "?";
            if (type.IsByRef) return TypeName(type.GetElementType()) + "&";
            if (type.IsArray) return TypeName(type.GetElementType()) + "[]";
            if (type.IsGenericParameter) return "!" + type.GenericParameterPosition;
            if (type.IsGenericType)
                return type.GetGenericTypeDefinition().FullName + "<" +
                    string.Join(",", type.GetGenericArguments().Select(TypeName)) + ">";
            return type.FullName;
        }
    }

    internal sealed class RecoveryInstruction
    {
        internal readonly OpCode Op;
        internal readonly object Operand;
        internal readonly int Offset;
        internal int[] Targets = Array.Empty<int>();
        internal RecoveryInstruction(OpCode op, object operand, int offset)
        { Op = op; Operand = operand; Offset = offset; }
    }
}
