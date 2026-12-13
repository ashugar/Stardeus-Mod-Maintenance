using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;

namespace OrbotronUpgrade
{
    internal sealed class RecoveryValue
    {
        internal readonly string Kind;
        internal readonly object Data;
        internal readonly RecoveryValue[] Inputs;
        internal readonly HashSet<int> Origins = new HashSet<int>();
        internal readonly HashSet<int> Producers = new HashSet<int>();
        internal readonly int Depth;
        internal RecoveryValue(string kind, object data, params RecoveryValue[] inputs)
        {
            Kind = kind; Data = data; Inputs = inputs;
            Depth=1+(inputs.Length==0?0:inputs.Max(v=>v.Depth));
            if(Depth>192)throw new RecoveryContractException("Symbolic expression depth resource bound.");
            foreach(var input in inputs){Origins.UnionWith(input.Origins);Producers.UnionWith(input.Producers);}
        }
        internal RecoveryValue WithOrigin(int local)
        {
            var value=new RecoveryValue(Kind,Data,Inputs);
            value.Origins.UnionWith(Origins);value.Origins.Add(local);value.Producers.UnionWith(Producers);return value;
        }
        internal static RecoveryValue Simplify(RecoveryValue value)
        {
            if(value.Kind!="and" && value.Kind!="or")return value;
            var a=Simplify(value.Inputs[0]);var b=Simplify(value.Inputs[1]);
            if(a.Same(b))return a;
            if(a.Kind=="number" && b.Kind=="number" && (double)a.Data>=int.MinValue && (double)a.Data<=int.MaxValue &&
                (double)b.Data>=int.MinValue && (double)b.Data<=int.MaxValue &&
                Math.Truncate((double)a.Data)==(double)a.Data && Math.Truncate((double)b.Data)==(double)b.Data)
                return Number(value.Kind=="and" ? (int)(double)a.Data & (int)(double)b.Data : (int)(double)a.Data | (int)(double)b.Data);
            if(value.Kind=="and" && b.Kind=="number" && a.Kind==value.Kind && a.Inputs[1].Kind=="number")
                return Simplify(new RecoveryValue(value.Kind,null,a.Inputs[0],
                    Simplify(new RecoveryValue(value.Kind,null,a.Inputs[1],b))));
            return new RecoveryValue(value.Kind,null,a,b);
        }
        internal static RecoveryValue Arg(int n) => new RecoveryValue("arg", n);
        internal static RecoveryValue Number(object n) => new RecoveryValue("number", Convert.ToDouble(n));
        internal static RecoveryValue Null => new RecoveryValue("null", null);
        internal bool IsNumber(double n) => Kind == "number" && (double)Data == n;
        internal bool Same(RecoveryValue other)
        {
            if (other == null || Kind != other.Kind || Inputs.Length != other.Inputs.Length) return false;
            if (Data is MemberInfo member)
            { if (!(other.Data is MemberInfo om) || !RecoveryIl.Same(member, om)) return false; }
            else if (!Equals(Data, other.Data)) return false;
            for (int i = 0; i < Inputs.Length; i++) if (!Inputs[i].Same(other.Inputs[i])) return false;
            return true;
        }
        internal bool Contains(RecoveryValue value) => Same(value) || Inputs.Any(i => i.Contains(value));
        public override string ToString() => Kind + "[" +
            (Data is MemberInfo member ? RecoveryIl.Symbol(member) : Convert.ToString(Data)) +
            "](" + string.Join(",", Inputs.Select(i => i.ToString())) + ")";
    }

    internal sealed class RecoveryEffect
    {
        internal readonly string Kind;
        internal readonly MemberInfo Member;
        internal readonly RecoveryValue[] Values;
        internal readonly int Instruction;
        internal RecoveryEffect(string kind, MemberInfo member, int instruction, params RecoveryValue[] values)
        { Kind = kind; Member = member; Instruction = instruction; Values = values; }
    }

    internal sealed class RecoveryCondition
    {
        internal readonly RecoveryValue Value;
        internal readonly bool True;
        internal readonly int Instruction;
        internal RecoveryCondition(RecoveryValue value, bool truth, int instruction)
        { Value = value; True = truth; Instruction = instruction; }
    }
    internal sealed class RecoveryLocalAccess
    {
        internal readonly int Local,Instruction;
        internal readonly bool Write;
        internal RecoveryLocalAccess(int local,int instruction,bool write)
        { Local=local;Instruction=instruction;Write=write; }
    }

    internal sealed class RecoveryPath
    {
        internal readonly List<RecoveryEffect> Effects = new List<RecoveryEffect>();
        internal readonly List<RecoveryCondition> Conditions = new List<RecoveryCondition>();
        internal readonly List<RecoveryLocalAccess> LocalAccesses = new List<RecoveryLocalAccess>();
        internal RecoveryValue Returned;
        internal int LoopHeader = -1;
        internal int LoopLatch = -1;
        internal bool Throws;
        internal Dictionary<int,RecoveryValue> ExitLocals = new Dictionary<int,RecoveryValue>();
        internal bool When(RecoveryValue value, bool truth) =>
            Conditions.Any(c => c.True == truth && c.Value.Same(value));
        internal RecoveryPath Copy()
        {
            var copy = new RecoveryPath();
            copy.Effects.AddRange(Effects); copy.Conditions.AddRange(Conditions);
            copy.LocalAccesses.AddRange(LocalAccesses);
            return copy;
        }
    }

    // Path facts are symbolic expressions derived from arguments/fields/call operands.
    // Local indices are only interpreter storage; they are never contract criteria.
    internal sealed class RecoveryFlow
    {
        internal readonly RecoveryIl Il;
        internal readonly RecoveryLoopProof Loops;
        internal readonly List<RecoveryPath> Paths = new List<RecoveryPath>();
        internal readonly Dictionary<int,List<Dictionary<int,RecoveryValue>>> HeaderEntries =
            new Dictionary<int,List<Dictionary<int,RecoveryValue>>>();
        private int steps;
        private sealed class State
        {
            internal int At;
            internal readonly List<RecoveryValue> Stack = new List<RecoveryValue>();
            internal readonly Dictionary<int, RecoveryValue> Locals = new Dictionary<int, RecoveryValue>();
            internal readonly HashSet<int> Visited = new HashSet<int>();
            internal readonly List<Tuple<RecoveryValue,RecoveryValue>> Fields = new List<Tuple<RecoveryValue,RecoveryValue>>();
            internal RecoveryPath Path = new RecoveryPath();
            internal State Copy()
            {
                var s = new State { At = At, Path = Path.Copy() };
                s.Stack.AddRange(Stack);
                foreach (var pair in Locals) s.Locals.Add(pair.Key, pair.Value);
                s.Visited.UnionWith(Visited);
                s.Fields.AddRange(Fields);
                return s;
            }
        }
        internal RecoveryFlow(RecoveryIl il, IEnumerable<int> symbolicLoopLocals = null,
            IEnumerable<RecoveryTraversalMethods> traversal = null)
        {
            Il = il;
            Loops = new RecoveryLoopProof(il,symbolicLoopLocals,traversal);
            var initial = new State();
            if (il.InitLocals)
                foreach (var local in il.Locals)
                    initial.Locals[local.LocalIndex] = !local.LocalType.IsValueType ? RecoveryValue.Null :
                        local.LocalType.IsPrimitive || local.LocalType.IsEnum ? RecoveryValue.Number(0) :
                        new RecoveryValue("default", local.LocalType);
            Visit(initial);
            Il.Require(Paths.Count != 0, "no reachable exit");
        }
        private RecoveryValue Pop(State state)
        {
            Il.Require(state.Stack.Count != 0, "unproved stack underflow");
            int i = state.Stack.Count - 1;
            var v = state.Stack[i]; state.Stack.RemoveAt(i); return v;
        }
        private void Visit(State state)
        {
            while (true)
            {
                Il.Require(++steps <= 40000 && Paths.Count <= 1024, "symbolic analysis resource bound");
                Il.Require(state.At >= 0 && state.At < Il.Code.Length, "flow leaves method");
                int at = state.At;
                bool firstVisit = state.Visited.Add(at);
                if (!firstVisit && Loops.IsHeader(at))
                {
                    // This is a proof obligation, not a claim that one iteration proves a loop.
                    state.Path.LoopHeader = at;
                    state.Path.ExitLocals = new Dictionary<int,RecoveryValue>(state.Locals);
                    state.Path.LoopLatch = state.Path.Conditions.Count == 0 ? at :
                        state.Path.Conditions[state.Path.Conditions.Count - 1].Instruction;
                    Paths.Add(state.Path);
                    return;
                }
                if (firstVisit)
                {
                    if(Loops.IsHeader(at))
                    {
                        if(!HeaderEntries.TryGetValue(at,out var entries))
                            HeaderEntries[at]=entries=new List<Dictionary<int,RecoveryValue>>();
                        entries.Add(new Dictionary<int,RecoveryValue>(state.Locals));
                    }
                    Loops.Enter(at, state.Locals);
                }
                var i = Il.Code[at]; var op = i.Op;
                state.At++;
                int variable;
                if (op == OpCodes.Nop || op == OpCodes.Readonly || op == OpCodes.Constrained) continue;
                if (Argument(op, i.Operand, out variable))
                {
                    state.Stack.Add(RecoveryValue.Arg(variable)); continue;
                }
                if (Local(op, i.Operand, false, out variable))
                {
                    Il.Require(state.Locals.TryGetValue(variable, out var value), "unassigned local read");
                    state.Path.LocalAccesses.Add(new RecoveryLocalAccess(variable,at,false));
                    state.Stack.Add(value.WithOrigin(variable)); continue;
                }
                if (Local(op, i.Operand, true, out variable))
                { state.Locals[variable] = Pop(state);state.Path.LocalAccesses.Add(new RecoveryLocalAccess(variable,at,true));continue; }
                if (op == OpCodes.Ldloca || op == OpCodes.Ldloca_S)
                {
                    state.Stack.Add(new RecoveryValue("local-address", (int)i.Operand)); continue;
                }
                if (op == OpCodes.Ldarga || op == OpCodes.Ldarga_S)
                { state.Stack.Add(new RecoveryValue("arg-address", (int)i.Operand)); continue; }
                if (Constant(op, i.Operand, out var number))
                { state.Stack.Add(RecoveryValue.Number(number)); continue; }
                if (op == OpCodes.Ldnull) { state.Stack.Add(RecoveryValue.Null); continue; }
                if (op == OpCodes.Ldstr) { state.Stack.Add(new RecoveryValue("string", i.Operand)); continue; }
                if (op == OpCodes.Dup)
                { var v = Pop(state); state.Stack.Add(v); state.Stack.Add(v); continue; }
                if (op == OpCodes.Pop) { Pop(state); continue; }
                if (op == OpCodes.Ldfld || op == OpCodes.Ldsfld ||
                    op == OpCodes.Ldflda || op == OpCodes.Ldsflda)
                {
                    var target = op == OpCodes.Ldsfld || op == OpCodes.Ldsflda ?
                        RecoveryValue.Null : Pop(state);
                    if (target.Kind == "local-address" || target.Kind=="arg-address") target = Dereference(state,target);
                    if(op==OpCodes.Ldflda || op==OpCodes.Ldsflda)
                        state.Stack.Add(new RecoveryValue("field-address",i.Operand,target));
                    else state.Stack.Add(ReadField(state,(FieldInfo)i.Operand,target));
                    continue;
                }
                if (op == OpCodes.Stfld || op == OpCodes.Stsfld)
                {
                    var value = Pop(state);
                    var target = op == OpCodes.Stsfld ? RecoveryValue.Null : Pop(state);
                    if (target.Kind == "local-address" || target.Kind=="arg-address") target = Dereference(state,target);
                    var field=(FieldInfo)i.Operand;var previous=ReadField(state,field,target);
                    value=RecoveryValue.Simplify(value);
                    var key=new RecoveryValue("field",field,target);
                    state.Fields.RemoveAll(pair=>pair.Item1.Same(key));state.Fields.Add(Tuple.Create(key,value));
                    state.Path.Effects.Add(new RecoveryEffect("write", field, at, target, value, previous)); continue;
                }
                if (op == OpCodes.Call || op == OpCodes.Callvirt || op == OpCodes.Newobj)
                {
                    Invoke(state, i, at); continue;
                }
                if (op == OpCodes.Ldlen)
                { state.Stack.Add(new RecoveryValue("length", null, Pop(state))); continue; }
                if (op.Name.StartsWith("ldelem", StringComparison.Ordinal))
                {
                    var index = Pop(state); var array = Pop(state);
                    state.Stack.Add(Loops.Element(array, index)); continue;
                }
                if (op == OpCodes.Ldind_Ref || op.Name.StartsWith("ldind.", StringComparison.Ordinal) ||
                    op == OpCodes.Ldobj)
                {
                    var address = Pop(state);
                    state.Stack.Add(Dereference(state, address)); continue;
                }
                if (op.Name.StartsWith("stind.", StringComparison.Ordinal) || op == OpCodes.Stobj)
                {
                    var value = Pop(state); var address = Pop(state);
                    if (address.Kind == "local-address") AssignAddress(state,address,value);
                    else state.Path.Effects.Add(new RecoveryEffect("indirect-write", null, at, address, value));
                    continue;
                }
                if (op == OpCodes.Initobj)
                {
                    var target = Pop(state);
                    Il.Require(target.Kind == "local-address", "unproved initobj target");
                    state.Locals[(int)target.Data] = new RecoveryValue("default", (Type)i.Operand);
                    state.Path.LocalAccesses.Add(new RecoveryLocalAccess((int)target.Data,at,true));continue;
                }
                if (op == OpCodes.Box || op == OpCodes.Unbox_Any || op == OpCodes.Castclass ||
                    op == OpCodes.Isinst)
                { state.Stack.Add(new RecoveryValue(op.Name, i.Operand, Pop(state))); continue; }
                if (op.Name.StartsWith("conv.", StringComparison.Ordinal))
                { state.Stack.Add(new RecoveryValue("convert", op.Name, Pop(state))); continue; }
                if (Binary(op))
                {
                    var right = Pop(state); var left = Pop(state);
                    state.Stack.Add(RecoveryValue.Simplify(new RecoveryValue(op.Name, null, left, right))); continue;
                }
                if (op == OpCodes.Not || op == OpCodes.Neg)
                { state.Stack.Add(new RecoveryValue(op.Name, null, Pop(state))); continue; }
                if (op == OpCodes.Br || op == OpCodes.Br_S || op == OpCodes.Leave || op == OpCodes.Leave_S)
                {
                    if (op == OpCodes.Leave || op == OpCodes.Leave_S) state.Stack.Clear();
                    state.At = i.Targets[0]; continue;
                }
                if (op.FlowControl == FlowControl.Cond_Branch && op != OpCodes.Switch)
                {
                    RecoveryValue condition;
                    bool branchTruth = true;
                    if (op == OpCodes.Brfalse || op == OpCodes.Brfalse_S) { condition = Pop(state); branchTruth = false; }
                    else if (op == OpCodes.Brtrue || op == OpCodes.Brtrue_S) condition = Pop(state);
                    else
                    {
                        var right = Pop(state); var left = Pop(state);
                        condition = new RecoveryValue(BranchComparison(op), null, left, right);
                    }
                    var branch = state.Copy();
                    branch.At = i.Targets[0];
                    branch.Path.Conditions.Add(new RecoveryCondition(condition, branchTruth, at));
                    state.Path.Conditions.Add(new RecoveryCondition(condition, !branchTruth, at));
                    bool branchPossible = Possible(branch.Path);
                    bool fallthroughPossible = Possible(state.Path);
                    if (branchPossible) Visit(branch);
                    if (!fallthroughPossible) return;
                    continue;
                }
                if (op == OpCodes.Ret)
                {
                    bool value = Il.Method is MethodInfo mi && mi.ReturnType != typeof(void);
                    state.Path.Returned = value ? Pop(state) : null;
                    state.Path.ExitLocals = new Dictionary<int,RecoveryValue>(state.Locals);
                    Il.Require(state.Stack.Count == 0, "unproved return stack");
                    Paths.Add(state.Path); return;
                }
                if (op == OpCodes.Throw)
                { Pop(state); state.Path.Throws = true; state.Path.ExitLocals=new Dictionary<int,RecoveryValue>(state.Locals);Paths.Add(state.Path); return; }
                if (op == OpCodes.Endfinally)
                { state.Path.Throws = true;state.Path.ExitLocals=new Dictionary<int,RecoveryValue>(state.Locals);Paths.Add(state.Path); return; }
                throw Il.Failure("unsupported flow opcode " + op.Name);
            }
        }
        private RecoveryValue ReadField(State state,FieldInfo field,RecoveryValue target)
        {
            var key=new RecoveryValue("field",field,target);
            var found=state.Fields.LastOrDefault(pair=>pair.Item1.Same(key));
            return found?.Item2 ?? (Loops.IsLengthField(field) ? new RecoveryValue("length",null,target) : key);
        }
        private static bool Possible(RecoveryPath path)
        {
            var seen = new List<KeyValuePair<RecoveryValue, bool>>();
            foreach (var condition in path.Conditions)
            {
                var value = condition.Value;
                bool truth = condition.True;
                if (value.Kind == "null") { if (truth) return false; continue; }
                if (value.Kind == "number") { if (!value.IsNumber(0) != truth) return false; continue; }
                if (value.Kind == "ne") { value = new RecoveryValue("ceq", null, value.Inputs); truth = !truth; }
                if (value.Kind == "ceq" && value.Inputs[0].Same(value.Inputs[1]))
                { if (!truth) return false; continue; }
                if (seen.Any(old => old.Key.Same(value) && old.Value != truth)) return false;
                seen.Add(new KeyValuePair<RecoveryValue, bool>(value, truth));
            }
            return true;
        }
        private RecoveryValue Dereference(State state, RecoveryValue address)
        {
            if(address.Kind=="arg-address")return RecoveryValue.Arg((int)address.Data);
            if (address.Kind == "local-address")
            {
                Il.Require(state.Locals.TryGetValue((int)address.Data, out var value), "unassigned local address read");
                state.Path.LocalAccesses.Add(new RecoveryLocalAccess((int)address.Data,state.At-1,false));
                return value;
            }
            return new RecoveryValue("read-address", null, address);
        }
        private void Invoke(State state, RecoveryInstruction instruction, int at)
        {
            var method = (MethodBase)instruction.Operand;
            var parameters = method.GetParameters();
            var inputs = new RecoveryValue[parameters.Length + (method.IsStatic || instruction.Op == OpCodes.Newobj ? 0 : 1)];
            for (int n = inputs.Length - 1; n >= 0; n--) inputs[n] = Pop(state);
            var resolvedInputs = inputs.Select((v, n) =>
                v.Kind == "local-address" && !(n - (method.IsStatic ? 0 : 1) >= 0 &&
                n - (method.IsStatic ? 0 : 1) < parameters.Length &&
                parameters[n - (method.IsStatic ? 0 : 1)].IsOut) ? Dereference(state, v) :
                v.Kind=="arg-address" && !method.IsStatic && n==0 ? RecoveryValue.Arg((int)v.Data) : v).ToArray();
            bool lookup = method.Name == "TryGetValue" && method.DeclaringType.IsGenericType &&
                method.DeclaringType.GetGenericTypeDefinition() == typeof(Dictionary<,>) && parameters.Length == 2;
            RecoveryValue result;
            if (lookup)
            {
                result = new RecoveryValue("contains", null, inputs[0], inputs[1]);
                var found = new RecoveryValue("lookup", null, inputs[0], inputs[1]);
                AssignAddress(state, inputs[2], found);
            }
            else if (Loops.IsLength(method) && parameters.Length == 0)
                result = new RecoveryValue("length", null, resolvedInputs[0]);
            else if (Loops.IsItem(method) && parameters.Length == 1)
                result = Loops.Element(resolvedInputs[0], resolvedInputs[1]);
            else
            {
                result = new RecoveryValue(instruction.Op == OpCodes.Newobj ? "new" : "call", method, resolvedInputs);
                for (int n = 0; n < parameters.Length; n++)
                {
                    if (!parameters[n].ParameterType.IsByRef || !parameters[n].IsOut) continue;
                    var argument = inputs[n + (method.IsStatic ? 0 : 1)];
                    AssignAddress(state, argument, new RecoveryValue("out", method, result, RecoveryValue.Number(n)));
                }
            }
            state.Path.Effects.Add(new RecoveryEffect(instruction.Op == OpCodes.Newobj ? "new" : "call", method, at, resolvedInputs));
            result.Producers.Add(at);
            if (instruction.Op == OpCodes.Newobj || method is MethodInfo mi && mi.ReturnType != typeof(void))
                state.Stack.Add(result);
        }
        private void AssignAddress(State state, RecoveryValue address, RecoveryValue value)
        {
            if (address.Kind == "local-address")
            {
                state.Locals[(int)address.Data] = value;
                state.Path.LocalAccesses.Add(new RecoveryLocalAccess((int)address.Data,state.At-1,true));
            }
            else state.Path.Effects.Add(new RecoveryEffect("out-write", null, state.At - 1, address, value));
        }
        internal static bool Argument(OpCode op, object operand, out int variable)
        {
            variable = -1;
            if (op == OpCodes.Ldarg_0) variable = 0;
            else if (op == OpCodes.Ldarg_1) variable = 1;
            else if (op == OpCodes.Ldarg_2) variable = 2;
            else if (op == OpCodes.Ldarg_3) variable = 3;
            else if (op == OpCodes.Ldarg || op == OpCodes.Ldarg_S) variable = (int)operand;
            return variable >= 0;
        }
        internal static bool Local(OpCode op, object operand, bool store, out int variable)
        {
            variable = -1;
            if (op == (store ? OpCodes.Stloc_0 : OpCodes.Ldloc_0)) variable = 0;
            else if (op == (store ? OpCodes.Stloc_1 : OpCodes.Ldloc_1)) variable = 1;
            else if (op == (store ? OpCodes.Stloc_2 : OpCodes.Ldloc_2)) variable = 2;
            else if (op == (store ? OpCodes.Stloc_3 : OpCodes.Ldloc_3)) variable = 3;
            else if (op == (store ? OpCodes.Stloc : OpCodes.Ldloc) ||
                op == (store ? OpCodes.Stloc_S : OpCodes.Ldloc_S)) variable = (int)operand;
            return variable >= 0;
        }
        internal static bool Constant(OpCode op, object operand, out double value)
        {
            value = 0;
            if (op == OpCodes.Ldc_I4_M1) value = -1;
            else if (op == OpCodes.Ldc_I4_0) value = 0;
            else if (op == OpCodes.Ldc_I4_1) value = 1;
            else if (op == OpCodes.Ldc_I4_2) value = 2;
            else if (op == OpCodes.Ldc_I4_3) value = 3;
            else if (op == OpCodes.Ldc_I4_4) value = 4;
            else if (op == OpCodes.Ldc_I4_5) value = 5;
            else if (op == OpCodes.Ldc_I4_6) value = 6;
            else if (op == OpCodes.Ldc_I4_7) value = 7;
            else if (op == OpCodes.Ldc_I4_8) value = 8;
            else if (op == OpCodes.Ldc_I4 || op == OpCodes.Ldc_I4_S || op == OpCodes.Ldc_I8 ||
                op == OpCodes.Ldc_R4 || op == OpCodes.Ldc_R8) value = Convert.ToDouble(operand);
            else return false;
            return true;
        }
        private static bool Binary(OpCode op) => op == OpCodes.Add || op == OpCodes.Sub ||
            op == OpCodes.Mul || op == OpCodes.Div || op == OpCodes.And || op == OpCodes.Or ||
            op == OpCodes.Xor || op == OpCodes.Ceq || op == OpCodes.Cgt || op == OpCodes.Cgt_Un ||
            op == OpCodes.Clt || op == OpCodes.Clt_Un || op == OpCodes.Rem;
        private static string BranchComparison(OpCode op)
        {
            string name = op.Name.Replace(".s", "");
            if (name == "beq") return "ceq";
            if (name == "bne.un") return "ne";
            return name;
        }
    }
}
