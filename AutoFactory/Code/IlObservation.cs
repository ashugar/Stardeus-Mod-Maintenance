using System;
using System.Reflection;
using System.Collections.Generic;

namespace AutoFactory
{
    // Metadata observations only. Resolved targets do not prove execution or data flow.
    internal static class IlObservation
    {
        internal const int MaxBodyBytes = 16384;
        internal const int MaxInstructions = 4096;

        internal sealed class Progress
        {
            internal byte[] Body;
            internal string Signature;
            internal int NextOperand, Attempts, Emitted, Resolved;
            internal bool Finished, ResolutionIncomplete;
        }

        internal static bool Observe(MethodBase method, Action<string> emit,
            ref int remainingOperands)
        { return Observe(method, emit, ref remainingOperands, new Progress(), null); }

        internal static bool Observe(MethodBase method, Action<string> emit,
            ref int remainingOperands, Progress progress, Func<string, bool> accept)
        {
            try
            {
                var body = method.GetMethodBody();
                if (body == null)
                {
                    emit("il incomplete=true reason=no-managed-body");
                    return false;
                }
                var bytes = body.GetILAsByteArray() ?? Array.Empty<byte>();
                if (bytes.Length <= MaxBodyBytes)
                {
                    var signature = method.ToString();
                    if (signature == null || signature.Length > 4096)
                    { emit("il incomplete=true reason=signature-snapshot-limit max=4096 resumable=false"); return false; }
                    var unchanged = progress.Body != null && progress.Signature == signature && progress.Body.Length == bytes.Length;
                    if (unchanged) for (var i = 0; i < bytes.Length; i++) if (progress.Body[i] != bytes[i]) { unchanged = false; break; }
                    if (!unchanged)
                    {
                        if (progress.Body != null) emit("il incomplete=true reason=body-or-signature-changed cursorReset=true");
                        progress.Body = (byte[])bytes.Clone(); progress.Signature = signature;
                        progress.NextOperand = 0; progress.Attempts = 0; progress.Emitted = 0; progress.Resolved = 0;
                        progress.Finished = false; progress.ResolutionIncomplete = false;
                    }
                }
                var types = method.DeclaringType?.GetGenericArguments() ?? Type.EmptyTypes;
                var args = method.IsGenericMethod ? method.GetGenericArguments() : Type.EmptyTypes;
                return Analyze(bytes, (token, kind) =>
                {
                    MemberInfo member;
                    if (kind == "field") member = method.Module.ResolveField(token, types, args);
                    else if (kind == "method") member = method.Module.ResolveMethod(token, types, args);
                    else if (kind == "type") member = method.Module.ResolveType(token, types, args);
                    else if (kind == "signature") { var signature = method.Module.ResolveSignature(token); if (signature.Length > 64) throw new NotSupportedException("Signature byte limit"); return "signature=" + BitConverter.ToString(signature); }
                    else member = method.Module.ResolveMember(token, types, args);
                    return Describe(member);
                }, emit, ref remainingOperands, progress, accept);
            }
            catch (Exception error)
            {
                emit("il incomplete=true reason=body-unavailable error=" + error.GetType().Name);
                return false;
            }
        }

        internal static string Describe(MemberInfo member)
        {
            if (member == null) return null;
            var role = "member";
            if (member is ConstructorInfo) role = "constructor";
            else if (member is MethodInfo)
            {
                if (member.Name.StartsWith("set_", StringComparison.Ordinal)) role = "setter";
                else if (member.Name.StartsWith("get_", StringComparison.Ordinal)) role = "getter";
                else if (member.Name == "OnAfterDeserialize" || member.Name == "OnBeforeSerialize") role = "serialization-callback";
                else if (member.Name == "GetFormatter" || member.Name == "GetFormatterWithVerify") role = "formatter-resolver";
                else if (member.Name == "Serialize" || member.Name == "Deserialize") role = "formatter-call";
                else role = "method";
            }
            else if (member is FieldInfo) role = "field";
            else if (member is Type) role = "type";
            return "role=" + role + " owner=" + Clean(member.DeclaringType?.FullName)
                + " member=" + Clean(member.ToString()) + " module=" + Clean(member.Module.Name)
                + " moduleMvid=" + member.Module.ModuleVersionId.ToString("D");
        }

        internal static bool Analyze(byte[] bytes, Func<int, string, string> resolver,
            Action<string> emit, ref int remainingOperands)
        { return Analyze(bytes, resolver, emit, ref remainingOperands, new Progress(), null); }

        internal static bool Analyze(byte[] bytes, Func<int, string, string> resolver,
            Action<string> emit, ref int remainingOperands, Progress progress, Func<string, bool> accept = null,
            bool callsOnly = false)
        {
            if (bytes == null)
            {
                emit("il incomplete=true reason=missing-body");
                return false;
            }
            if (bytes.Length > MaxBodyBytes)
            {
                emit("il incomplete=true reason=body-byte-limit length=" + bytes.Length);
                return false;
            }
            var complete = !progress.ResolutionIncomplete;
            var offset = 0;
            var instructions = 0;
            var pending = new List<Operand>();
            while (offset < bytes.Length)
            {
                if (++instructions > MaxInstructions)
                {
                    emit("il incomplete=true reason=instruction-limit");
                    return false;
                }
                var start = offset;
                var code = (int)bytes[offset++];
                var index = code;
                if (code == 0xfe)
                {
                    if (offset >= bytes.Length) return Invalid(emit, start, "truncated-opcode");
                    code = 0xfe00 | bytes[offset++];
                    index = 256 + (code & 255);
                }
                var kind = IlOpcodeTable.Kinds[index];
                var name = IlOpcodeTable.Names[index];
                if (kind == 0 || name == null || name.StartsWith("prefix", StringComparison.Ordinal)) return Invalid(emit, start, "unknown-opcode");
                var size = Size(kind);
                if (kind == 11)
                {
                    if (bytes.Length - offset < 4) return Invalid(emit, start, "truncated-switch");
                    var entries = BitConverter.ToInt32(bytes, offset);
                    if (entries < 0 || entries > (bytes.Length - offset - 4) / 4)
                        return Invalid(emit, start, "invalid-switch-bounds");
                    size = 4 + entries * 4;
                }
                if (size < 0 || bytes.Length - offset < size)
                    return Invalid(emit, start, "truncated-operand");
                var category = Category(code);
                if (category != null && (!callsOnly || code == 0x28 || code == 0x6f))
                {
                    var tokenKind = kind == 12 ? "field" : kind == 13 ? "method"
                        : kind == 14 ? "type" : kind == 16 ? "signature" : kind == 17 ? "token" : null;
                    pending.Add(new Operand { Offset = start, Code = code, Name = name,
                        Category = category, Kind = tokenKind,
                        Token = tokenKind == null ? 0 : BitConverter.ToInt32(bytes, offset) });
                }
                offset += size;
            }
            // Inspect writes/addresses before ordinary calls so a small quota cannot
            // be consumed entirely by repeated reader/writer helper calls.
            pending.Sort((a, b) => { var p = Priority(a).CompareTo(Priority(b)); return p != 0 ? p : a.Offset.CompareTo(b.Offset); });
            for (var operandIndex = progress.NextOperand; operandIndex < pending.Count; operandIndex++)
            {
                var item = pending[operandIndex];
                if (remainingOperands <= 0)
                {
                    emit("il incomplete=true reason=operand-quota remaining=" + (pending.Count - operandIndex)
                        + " nextOperand=" + progress.NextOperand + " resumable=true decodedBody=true");
                    return false;
                }
                remainingOperands--;
                progress.Attempts++;
                var line = "operand offset=" + item.Offset + " opcode=" + item.Name + " category=" + item.Category;
                if (item.Kind != null)
                {
                    line += " token=0x" + item.Token.ToString("X8");
                    try
                    {
                        var target = resolver?.Invoke(item.Token, item.Kind);
                        if (target == null) { complete = false; line += " resolved=false reason=unavailable"; }
                        else { line += " resolved=true " + Clean(target); progress.Resolved++; }
                    }
                    catch (Exception error) { complete = false; line += " resolved=false error=" + error.GetType().Name; }
                }
                else line += " resolved=not-applicable indirectTarget=unobserved";
                if (item.Code == 0x29) { line += " indirectTarget=unobserved signatureOnly=true"; complete = false; }
                progress.ResolutionIncomplete |= !complete;
                if (accept != null ? !accept(line) : !Emit(emit, line))
                {
                    emit("il incomplete=true reason=operand-output-limit nextOperand=" + progress.NextOperand + " resumable=true");
                    return false;
                }
                progress.Emitted++;
                progress.NextOperand = operandIndex + 1;
            }
            progress.Finished = true;
            emit("il decodedInstructions=" + instructions + " bytes=" + bytes.Length
                + " complete=" + (complete ? "true" : "false")
                + " dataFlow=unproven execution=unobserved transitiveCalls=unobserved");
            return complete;
        }

        private sealed class Operand
        {
            internal int Offset, Code, Token;
            internal string Name, Category, Kind;
        }
        private static bool Emit(Action<string> emit, string line) { emit(line); return true; }

        private static int Priority(Operand operand)
        {
            return operand.Category == "call-or-function-target" ? 2 : operand.Category == "constructor" ? 1 : 0;
        }
        private static int Size(int kind)
        {
            switch (kind)
            {
                case 1: return 0;
                case 2: case 3: case 9: return 1;
                case 4: return 2;
                case 6: case 8: return 8;
                case 5: case 7: case 10: case 12: case 13: case 14:
                case 15: case 16: case 17: return 4;
                default: return -1;
            }
        }

        private static string Category(int code)
        {
            if (code == 0x7d || code == 0x80) return "field-store";
            if (code == 0x7c || code == 0x7f) return "field-address";
            if (code == 0x27 || code == 0x28 || code == 0x6f || code == 0xfe06 || code == 0xfe07) return "call-or-function-target";
            if (code == 0x73) return "constructor";
            if (code == 0x29) return "indirect-call";
            if (code == 0x70 || code == 0x81 || code == 0xfe15) return "object-write";
            if ((code >= 0x51 && code <= 0x57) || code == 0xdf) return "indirect-write";
            if ((code >= 0x9b && code <= 0xa2) || code == 0xa4) return "array-write";
            if (code == 0xfe17 || code == 0xfe18) return "block-write";
            if (code == 0x0f || code == 0x12 || code == 0xfe0a || code == 0xfe0d || code == 0x8f) return "address-taken";
            return null;
        }

        private static bool Invalid(Action<string> emit, int offset, string reason)
        {
            emit("il incomplete=true offset=" + offset + " reason=" + reason);
            return false;
        }

        private static string Clean(string value)
        {
            if (value == null) return "unavailable";
            if (value.Length > 2048) value = value.Substring(0, 2048) + "<truncated>";
            var slash = ((char)92).ToString();
            return value.Replace(slash, slash + slash).Replace("\r", slash + 'r').Replace("\n", slash + 'n');
        }
    }
}
