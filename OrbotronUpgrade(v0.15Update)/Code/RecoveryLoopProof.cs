using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;

namespace OrbotronUpgrade
{
    internal sealed class RecoveryTraversalMethods
    {
        internal readonly MemberInfo Length;
        internal readonly MethodBase Item;
        internal RecoveryTraversalMethods(MethodBase length, MethodBase item)
        {
            if (length == null || item == null || length.IsStatic || item.IsStatic ||
                length.DeclaringType != item.DeclaringType || !(length is MethodInfo li) ||
                li.ReturnType != typeof(int) || length.GetParameters().Length != 0 ||
                !item.GetParameters().Select(p => p.ParameterType).SequenceEqual(new[] {typeof(int)}))
                throw new RecoveryContractException("Unsupported verified collection traversal descriptor.");
            Length = length; Item = item;
        }
        internal RecoveryTraversalMethods(FieldInfo length,MethodBase item)
        {
            if(length==null || item==null || length.IsStatic || item.IsStatic ||
                length.DeclaringType!=item.DeclaringType || length.FieldType!=typeof(int) ||
                !item.GetParameters().Select(p=>p.ParameterType).SequenceEqual(new[]{typeof(int)}))
                throw new RecoveryContractException("Unsupported verified field-length collection descriptor.");
            Length=length;Item=item;
        }
    }
    internal sealed class RecoveryLoopState
    {
        internal readonly int Header, LocalIndex;
        internal readonly RecoveryValue Initial, Symbol;
        internal bool Proven;
        internal RecoveryLoopState(int header, int local, RecoveryValue initial)
        { Header=header;LocalIndex=local;Initial=initial;Symbol=new RecoveryValue("loop-state",Tuple.Create(header,local)); }
    }
    // Explicit natural traversal obligations. This does not infer loops from a
    // successful bounded execution: induction and use restrictions are checked.
    internal sealed class RecoveryLoopProof
    {
        private sealed class Loop
        {
            internal int Header, Latch, Counter = -1, Direction;
            internal RecoveryValue Index, Array;
            internal MethodBase MoveNext;
            internal bool Entered, ElementObserved;
        }
        private readonly RecoveryIl il;
        private readonly List<Loop> loops = new List<Loop>();
        private readonly int[] symbolicLocals;
        private readonly RecoveryTraversalMethods[] traversal;
        internal readonly List<RecoveryLoopState> States = new List<RecoveryLoopState>();
        internal int[] CounterLocals => loops.Where(l=>l.Counter>=0).Select(l=>l.Counter).Distinct().ToArray();
        internal int[] TraversalBranches => loops.Select(l=>l.Latch).Distinct().ToArray();
        internal int HeaderForCounter(int local) => loops.Single(l=>l.Counter==local).Header;
        internal int LatchForHeader(int header) => loops.Single(l=>l.Header==header).Latch;
        internal RecoveryLoopProof(RecoveryIl method, IEnumerable<int> symbolicLoopLocals = null,
            IEnumerable<RecoveryTraversalMethods> collections = null)
        {
            il = method;
            symbolicLocals = symbolicLoopLocals?.Distinct().ToArray() ?? Array.Empty<int>();
            traversal = collections?.ToArray() ?? Array.Empty<RecoveryTraversalMethods>();
            for (int n = 0; n < il.Code.Length; n++)
                foreach (int target in il.Code[n].Targets.Where(t => t <= n))
                {
                    il.Require(il.Code[n].Targets.Length == 1 &&
                        il.Code[n].Op.FlowControl == FlowControl.Cond_Branch, "unproved non-natural loop");
                    var loop = new Loop { Header = target, Latch = n };
                    int previous = Previous(n);
                    if (previous >= 0 && il.Code[previous].Operand is MethodBase move && move.Name == "MoveNext" &&
                        Framework(move) && !move.IsStatic && move is MethodInfo mi &&
                        mi.ReturnType == typeof(bool) && move.GetParameters().Length == 0)
                    {
                        il.Require(il.Code[n].Op == OpCodes.Brtrue || il.Code[n].Op == OpCodes.Brtrue_S,
                            "enumerator traversal branch changed");
                        loop.MoveNext = move;
                    }
                    else
                    {
                        var candidates = new List<Tuple<int, int>>();
                        for (int at = target; at < n; at++)
                        {
                            if (!Variable(il.Code[at], true, out int local)) continue;
                            int operation = Previous(at), literal = Previous(operation), load = Previous(literal);
                            if (load < 0 || !Variable(il.Code[load], false, out int loaded) || loaded != local ||
                                !RecoveryFlow.Constant(il.Code[literal].Op, il.Code[literal].Operand, out double step) ||
                                step != 1 || il.Code[operation].Op != OpCodes.Add && il.Code[operation].Op != OpCodes.Sub)
                                continue;
                            bool nearBound=false;int back=Previous(n);
                            for(int countBack=0;back>=target&&countBack<8;countBack++,back=Previous(back))
                                if(Variable(il.Code[back],false,out int used)&&used==local)nearBound=true;
                            if (nearBound) candidates.Add(Tuple.Create(local, il.Code[operation].Op == OpCodes.Add ? 1 : -1));
                        }
                        il.Require(candidates.Count == 1, "array loop lacks unique unit induction");
                        loop.Counter = candidates[0].Item1; loop.Direction = candidates[0].Item2;
                        il.Require(Enumerable.Range(target, n - target).Count(k =>
                            Variable(il.Code[k], true, out int v) && v == loop.Counter) == 1,
                            "array induction has extra assignments");
                        for (int k = target; k < n; k++)
                        {
                            if (!Variable(il.Code[k], false, out int v) || v != loop.Counter) continue;
                            int next = Next(k);
                            bool element = next >= 0 && il.Code[next].Op.Name.StartsWith("ldelem", StringComparison.Ordinal);
                            if (next >= 0 && il.Code[next].Operand is MethodBase listCall && ListMethod(listCall))
                                element = listCall.Name == "get_Item" || listCall.Name == "RemoveAt";
                            if (next >= 0 && il.Code[next].Operand is MethodBase indexedCall &&
                                traversal.Any(t => RecoveryIl.Same(t.Item,indexedCall))) element = true;
                            bool increment = next >= 0 &&
                                RecoveryFlow.Constant(il.Code[next].Op, il.Code[next].Operand, out double one) && one == 1 &&
                                Next(next) >= 0 && (il.Code[Next(next)].Op == OpCodes.Add || il.Code[Next(next)].Op == OpCodes.Sub);
                            bool bound = k >= n - 8;
                            bool comparison = false;
                            int comparisonSteps=0;
                            for(int probe=next;probe>=0 && probe<n && comparisonSteps++<8;probe=Next(probe))
                            {
                                var current=il.Code[probe];
                                if(current.Op.FlowControl==FlowControl.Cond_Branch) { comparison=true;break; }
                                if(current.Op==OpCodes.Stfld || current.Op==OpCodes.Stsfld ||
                                    current.Op==OpCodes.Newobj || current.Operand is MethodBase call &&
                                    !(ListMethod(call) && call.Name=="get_Count")) break;
                            }
                            il.Require(element || increment || bound || comparison, "induction index influences unproved body behavior");
                        }
                        loop.Index = new RecoveryValue("loop-index", loop.Header);
                    }
                    loops.Add(loop);
                }
        }
        private int Previous(int at)
        { do { at--; } while (at >= 0 && il.Code[at].Op == OpCodes.Nop); return at; }
        private int Next(int at)
        { do { at++; } while (at < il.Code.Length && il.Code[at].Op == OpCodes.Nop); return at < il.Code.Length ? at : -1; }
        internal bool IsHeader(int at) => loops.Any(loop => loop.Header == at);
        private static bool Variable(RecoveryInstruction i, bool store, out int variable)
        {
            variable = -1;
            if (i.Op == (store ? OpCodes.Stloc_0 : OpCodes.Ldloc_0)) variable = 0;
            else if (i.Op == (store ? OpCodes.Stloc_1 : OpCodes.Ldloc_1)) variable = 1;
            else if (i.Op == (store ? OpCodes.Stloc_2 : OpCodes.Ldloc_2)) variable = 2;
            else if (i.Op == (store ? OpCodes.Stloc_3 : OpCodes.Ldloc_3)) variable = 3;
            else if (i.Op == (store ? OpCodes.Stloc : OpCodes.Ldloc) || i.Op == (store ? OpCodes.Stloc_S : OpCodes.Ldloc_S))
                variable = (int)i.Operand;
            return variable >= 0;
        }
        internal void Enter(int at, Dictionary<int, RecoveryValue> locals)
        {
            if (IsHeader(at))
                foreach(int local in symbolicLocals)
                {
                    il.Require(locals.TryGetValue(local,out var initial),"uninitialized quantified loop state");
                    var state=new RecoveryLoopState(at,local,initial);
                    States.Add(state);locals[local]=state.Symbol;
                }
            foreach (var loop in loops.Where(l => l.Header == at && l.Counter >= 0))
            {
                il.Require(locals.TryGetValue(loop.Counter, out var initial), "uninitialized array induction");
                initial = Strip(initial);
                if (loop.Direction == 1) il.Require(initial.IsNumber(0), "array traversal must initialize at zero");
                else
                {
                    il.Require(initial.Kind == "sub" && Strip(initial.Inputs[0]).Kind == "length" &&
                        initial.Inputs[1].IsNumber(1), "reverse traversal must initialize at length minus one");
                    loop.Array = Strip(initial.Inputs[0]).Inputs[0];
                }
                locals[loop.Counter] = loop.Index;
                loop.Entered = true;
            }
        }
        internal void ProveState(RecoveryLoopState state, RecoveryValue initial,
            RecoveryFlow flow, Func<RecoveryPath,RecoveryValue,bool> transfer)
        {
            il.Require(States.Contains(state) && state.Initial.Same(initial), "loop-state initialization not proved");
            var cycles=flow.Paths.Where(p=>p.LoopHeader==state.Header).ToArray();
            il.Require(cycles.Length>0,"loop-state has no analyzed transition");
            foreach(var path in cycles)
                il.Require(path.ExitLocals.TryGetValue(state.LocalIndex,out var value) && transfer(path,value),
                    "quantified loop-state transition not proved");
            state.Proven=true;
        }
        internal bool IsLength(MethodBase method) => traversal.Any(t=>RecoveryIl.Same(t.Length,method)) ||
            ListMethod(method) && method.Name=="get_Count";
        internal bool IsLengthField(FieldInfo field) => traversal.Any(t=>RecoveryIl.Same(t.Length,field));
        internal bool IsItem(MethodBase method) => traversal.Any(t=>RecoveryIl.Same(t.Item,method)) ||
            ListMethod(method) && method.Name=="get_Item";
        internal RecoveryValue Element(RecoveryValue array, RecoveryValue index)
        {
            var loop = loops.SingleOrDefault(l => l.Index != null && l.Index.Same(Strip(index)));
            if (loop == null) return new RecoveryValue("element", null, array, index);
            if (loop.Array == null) loop.Array = array;
            il.Require(loop.Array.Same(array), "traversal reads an array outside its proven bound");
            loop.ElementObserved = true;
            return new RecoveryValue("iteration-element", null, array, loop.Index);
        }
        internal static RecoveryValue Strip(RecoveryValue value)
        {
            return value.Kind == "convert" && Equals(value.Data, "conv.i4") &&
                (value.Inputs[0].Kind == "length" || value.Inputs[0].Kind == "loop-index" ||
                 value.Inputs[0].Kind == "add" || value.Inputs[0].Kind == "sub")
                ? Strip(value.Inputs[0]) : value;
        }
        internal static bool ListMethod(MethodBase method) =>
            method?.DeclaringType != null && method.DeclaringType.IsGenericType &&
            method.DeclaringType.GetGenericTypeDefinition() == typeof(List<>);
        internal static bool Framework(MethodBase method)
        {
            if (method?.DeclaringType == null ||
                method.DeclaringType.Assembly != typeof(Dictionary<,>).Assembly) return false;
            string name = method.DeclaringType.FullName ?? "";
            return name.StartsWith("System.Collections.", StringComparison.Ordinal) ||
                method.DeclaringType == typeof(IDisposable);
        }
        internal static MethodBase[] EnumerationCalls(RecoveryIl il)
        {
            return il.Code.Select(i => i.Operand).OfType<MethodBase>().Where(m => Framework(m) &&
                (m.Name == "GetEnumerator" || m.Name == "MoveNext" || m.Name == "get_Current" ||
                 m.Name == "Dispose" || m.Name == "get_Values")).Distinct().ToArray();
        }
        internal static void Verify(RecoveryIl il, RecoveryFlow flow, IEnumerable<MethodBase> verifiedFinallyCalls = null)
        {
            il.Require(flow.Loops.States.All(s=>s.Proven),"undischarged quantified loop-state obligation");
            var finallyCalls=verifiedFinallyCalls?.ToArray() ?? Array.Empty<MethodBase>();
            foreach (var loop in flow.Loops.loops)
            {
                var written=flow.Paths.SelectMany(p=>p.LocalAccesses).Where(a=>a.Write&&
                    a.Instruction>=loop.Header&&a.Instruction<=loop.Latch).Select(a=>a.Local).Distinct().ToArray();
                foreach(int local in written)
                {
                    if(local==loop.Counter || flow.Loops.States.Any(s=>s.Header==loop.Header&&s.LocalIndex==local&&s.Proven))continue;
                    foreach(var path in flow.Paths)
                    {
                        var first=path.LocalAccesses.FirstOrDefault(a=>a.Local==local&&
                            a.Instruction>=loop.Header&&a.Instruction<=loop.Latch);
                        il.Require(first==null || first.Write,"unproved loop-carried local state");
                    }
                }
                var paths = flow.Paths.Where(p => p.LoopHeader == loop.Header).ToArray();
                il.Require(paths.Length != 0, "loop traversal body not analyzed");
                if (loop.MoveNext != null)
                {
                    foreach (var path in paths)
                    {
                        var guard = path.Conditions.LastOrDefault(c => c.Instruction == loop.Latch);
                        il.Require(guard != null && guard.True && guard.Value.Kind == "call" &&
                            guard.Value.Data is MethodBase move && RecoveryIl.Same(move, loop.MoveNext),
                            "loop backedge must use enumerator MoveNext result");
                        var receiver = guard.Value.Inputs.Single();
                        il.Require(receiver.Kind == "call" && receiver.Data is MethodBase acquire &&
                            Framework(acquire) && acquire.Name == "GetEnumerator", "enumerator has no proved collection origin");
                        var currents = path.Effects.Where(e => e.Member is MethodBase method &&
                            Framework(method) && method.Name == "get_Current").ToArray();
                        il.Require(currents.Any(e => e.Values.Length == 1 && e.Values[0].Same(receiver)),
                            "loop element does not originate in its enumerator");
                    }
                }
                else
                {
                    il.Require(loop.Entered && loop.ElementObserved && loop.Array != null, "array loop body/element not proved");
                    foreach (var path in paths)
                    {
                        var guard = path.Conditions.LastOrDefault(c => c.Instruction == loop.Latch);
                        il.Require(guard != null && guard.True, "array backedge missing traversal condition");
                        var condition = guard.Value;
                        string comparison = loop.Direction == 1 ? "blt" : "bge";
                        var step = new RecoveryValue(loop.Direction == 1 ? "add" : "sub", null, loop.Index, RecoveryValue.Number(1));
                        il.Require(condition.Kind == comparison && Strip(condition.Inputs[0]).Same(step), "array bound or unit step changed");
                        if (loop.Direction == 1)
                            il.Require(Strip(condition.Inputs[1]).Kind == "length" &&
                                Strip(condition.Inputs[1]).Inputs[0].Same(loop.Array), "forward bound must be this array length");
                        else il.Require(condition.Inputs[1].IsNumber(0), "reverse bound must include zero");
                    }
                }
            }
            foreach (var exception in il.Exceptions)
            {
                il.Require(exception.Flags == ExceptionHandlingClauseOptions.Finally, "unsupported recovery contract exception region");
                var handler = il.Code.Where(i => i.Offset >= exception.HandlerOffset &&
                    i.Offset < exception.HandlerOffset + exception.HandlerLength).ToArray();
                il.Require(handler.All(i =>
                    i.Op == OpCodes.Nop || i.Op == OpCodes.Endfinally || i.Op == OpCodes.Constrained ||
                    Variable(i, false, out _) || i.Op == OpCodes.Ldloca || i.Op == OpCodes.Ldloca_S ||
                    i.Op == OpCodes.Ldarg_0 && finallyCalls.Length>0 ||
                    (i.Op == OpCodes.Call || i.Op == OpCodes.Callvirt) &&
                        i.Operand is MethodBase m && !m.IsStatic && m.GetParameters().Length == 0 &&
                        (Framework(m) && m.Name == "Dispose" || finallyCalls.Any(f=>RecoveryIl.Same(f,m)))),
                    "finally has unproved side effect");
            }
        }
    }
}
