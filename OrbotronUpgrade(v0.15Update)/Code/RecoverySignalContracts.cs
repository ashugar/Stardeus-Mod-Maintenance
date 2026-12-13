using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;

namespace OrbotronUpgrade
{
    internal sealed partial class RecoveryContractInspection
    {
        private partial void SignalRefreshContracts()
        {
            var being = T("Game.Systems.Creatures.BeingData");
            var signalField = F(T("Game.GameSig"), "BeingJobsChanged");
            var signal = typeof(KL.Signals.Signal1<>).MakeGenericType(being);
            if (signalField.IsStatic || signalField.FieldType != signal)
                throw new RecoveryContractException("Game.GameSig.BeingJobsChanged: concrete signal type changed.");
            var parent = signal.BaseType;
            var listeners = F(parent, "listeners");
            var listener = listeners.FieldType.GetGenericArguments().Single();
            if (parent.GetGenericTypeDefinition() != typeof(KL.Signals.Signal<>) ||
                listeners.FieldType != typeof(List<>).MakeGenericType(listener) ||
                listener.BaseType != typeof(MulticastDelegate))
                throw new RecoveryContractException("BeingJobsChanged: native delegate/list ownership changed.");
            var send = M(signal, "Send", typeof(void), being);
            var begin = M(parent, "BeginSend", typeof(void));
            var end = M(parent, "EndSend", typeof(void));
            var invoke = M(listener, "Invoke", typeof(void), being);
            var count = M(listeners.FieldType, "get_Count", typeof(int));
            var item = M(listeners.FieldType, "get_Item", listener, typeof(int));
            var depth = F(parent, "sendDepth");
            var removed = F(parent, "hasRemovedWhileSending");
            if (depth.FieldType != typeof(int) || depth.IsStatic ||
                removed.FieldType != typeof(bool) || removed.IsStatic)
                throw new RecoveryContractException("BeingJobsChanged: send-depth fields changed.");
            var bi = new RecoveryIl(begin); var bf = new RecoveryFlow(bi); Acyclic(bi, bf);
            Only(bi, bf, new[] { depth }, Array.Empty<MethodBase>());
            bi.Require(bf.Paths.Count == 1, "send entry has conditional bookkeeping");
            RequireWrite(bi, bf.Paths[0], depth, A(0), new RecoveryValue("add", null, V(depth, A(0)), N(1)));
            SignalEndContract(end, listeners, depth, removed, listener, count, item);

            var il = new RecoveryIl(send); var flow = new RecoveryFlow(il);
            VerifySignalFinally(il, end, invoke);
            RecoveryLoopProof.Verify(il, flow, new[] { end });
            Only(il, flow, Array.Empty<FieldInfo>(), new[] { count, item, begin, invoke });
            var collection = V(listeners, A(0));
            var element = TraversedItem(il, flow, collection);
            var inRange = RecoveryBooleanProof.Not(new RecoveryValue("bge", null, element.Inputs[1],
                new RecoveryValue("length", null, collection)));
            var projected = ProjectTraversal(flow);
            DomainIs(il, projected.Where(p => p.Effects.Any(e => Member(e, item))),
                inRange, "listener indexing must follow its current-count guard");
            DomainIs(il, projected.Where(p => p.Effects.Any(e => Member(e, invoke))),
                RecoveryBooleanProof.And(inRange, element),
                "listener invocation must follow current-count and nonnull checks");
            foreach (var path in flow.Paths)
            {
                var beginnings = path.Effects.Where(e => Member(e, begin)).ToArray();
                il.Require(beginnings.Length == 1 && beginnings[0].Values.Length == 1 &&
                    beginnings[0].Values[0].Same(A(0)), "send must enter this signal once");
                var snapshot = path.Effects.Where(e => Member(e, count) &&
                    e.Instruction < beginnings[0].Instruction).ToArray();
                il.Require(snapshot.Length == 1 && snapshot[0].Values.Length == 1 &&
                    snapshot[0].Values[0].Same(collection), "send must snapshot this listener count before entry");
                foreach (var call in path.Effects.Where(e => Member(e, count)))
                    il.Require(call.Values.Length == 1 && call.Values[0].Same(collection),
                        "send reads a foreign listener collection");
                foreach (var call in path.Effects.Where(e => Member(e, item)))
                {
                    il.Require(call.Values.Length == 2 && call.Values[0].Same(collection) &&
                        call.Values[1].Same(element.Inputs[1]) &&
                        call.Instruction > beginnings[0].Instruction, "listener index provenance changed");
                    var rangeChecks = path.Conditions.Where(c => c.Value.Kind == "bge" &&
                        c.Value.Inputs[0].Same(element.Inputs[1]) &&
                        c.Value.Inputs[1].Same(new RecoveryValue("length", null, collection))).ToArray();
                    il.Require(rangeChecks.Length == 1 && !rangeChecks[0].True,
                        "listener index lacks its current-count check");
                    var fresh = path.Effects.Where(e => Member(e, count) &&
                        e.Instruction > beginnings[0].Instruction && e.Instruction < call.Instruction).ToArray();
                    il.Require(fresh.Length == 1 &&
                        rangeChecks[0].Value.Inputs[1].Producers.Contains(fresh[0].Instruction) &&
                        !rangeChecks[0].Value.Inputs[1].Producers.Contains(snapshot[0].Instruction),
                        "listener range check uses stale count instead of its fresh lookup");
                }
                foreach (var call in path.Effects.Where(e => Member(e, invoke)))
                    il.Require(call.Values.Length == 2 && call.Values[0].Same(element) &&
                        call.Values[1].Same(A(1)), "signal changes its listener or payload");
            }
            // Both possible traversal exits and arbitrary iterations were covered
            // above. Snapshot initialization and reverse induction are separately
            // proved by RecoveryLoopProof; subscribers themselves remain native.
            il.Require(flow.Paths.Any(p => p.LoopHeader >= 0) &&
                flow.Paths.Any(p => p.LoopHeader < 0), "signal has no proved traversal/exhaustion");
        }

        private static RecoveryPath[] ProjectTraversal(RecoveryFlow flow)
        {
            var ignored = flow.Loops.TraversalBranches;
            return flow.Paths.Select(path =>
            {
                var copy = new RecoveryPath { Returned = path.Returned, LoopHeader = path.LoopHeader,
                    LoopLatch = path.LoopLatch, Throws = path.Throws, ExitLocals = path.ExitLocals };
                copy.Effects.AddRange(path.Effects);
                copy.Conditions.AddRange(path.Conditions.Where(c => !ignored.Contains(c.Instruction)));
                return copy;
            }).ToArray();
        }
        private static int StoredLocal(RecoveryInstruction instruction)
        {
            var op = instruction.Op;
            if (op == OpCodes.Stloc_0) return 0;
            if (op == OpCodes.Stloc_1) return 1;
            if (op == OpCodes.Stloc_2) return 2;
            if (op == OpCodes.Stloc_3) return 3;
            if (op == OpCodes.Stloc || op == OpCodes.Stloc_S) return (int)instruction.Operand;
            return -1;
        }
        private void SignalEndContract(MethodBase method, FieldInfo listeners, FieldInfo depth,
            FieldInfo removed, Type listener, MethodBase count, MethodBase item)
        {
            var il = new RecoveryIl(method);
            var preview = new RecoveryFlow(il);
            var candidates = il.Locals.Where(l => l.LocalType == typeof(int) &&
                !preview.Loops.CounterLocals.Contains(l.LocalIndex) &&
                il.Code.Count(i => StoredLocal(i) == l.LocalIndex) > 1).ToArray();
            il.Require(candidates.Length == 1, "signal compaction has no unique carried-count state");
            int kept = candidates[0].LocalIndex;
            var flow = new RecoveryFlow(il, symbolicLoopLocals: new[] { kept });
            var put = M(listeners.FieldType, "set_Item", typeof(void), typeof(int), listener);
            var trim = M(listeners.FieldType, "RemoveRange", typeof(void), typeof(int), typeof(int));
            var notEqual = typeof(Delegate).GetMethod("op_Inequality", new[] { typeof(Delegate), typeof(Delegate) });
            Only(il, flow, new[] { depth, removed }, new[] { count, item, put, trim, notEqual });
            var collection = V(listeners, A(0));
            var element = TraversedItem(il, flow, collection);
            var boxed = new RecoveryValue("box", listener, element);
            var present = C(notEqual, boxed, RecoveryValue.Null);
            var afterDepth = new RecoveryValue("sub", null, V(depth, A(0)), N(1));
            var outer = RecoveryBooleanProof.And(
                RecoveryBooleanProof.Not(new RecoveryValue("bgt", null, afterDepth, N(0))), V(removed, A(0)));
            il.Require(flow.Loops.States.Count == 1, "signal compaction has multiple carried-count contexts");
            var state = flow.Loops.States.Single();
            flow.Loops.ProveState(state, N(0), flow, (path, exit) =>
            {
                var writes = path.Effects.Where(e => Member(e, put)).ToArray();
                bool keep = path.When(present, true);
                if (!keep && !path.When(present, false)) return false;
                var expected = keep ? new RecoveryValue("add", null, state.Symbol, N(1)) : state.Symbol;
                return exit.Same(expected) && writes.Length == (keep ? 1 : 0) &&
                    (!keep || writes[0].Values.Length == 3 && writes[0].Values[0].Same(collection) &&
                     writes[0].Values[1].Same(state.Symbol) && writes[0].Values[2].Same(element));
            });
            RecoveryLoopProof.Verify(il, flow);
            var projected = ProjectTraversal(flow);
            DomainIs(il, projected.Where(p => p.Effects.Any(e => e.Kind == "write" && Same(e.Member, removed))),
                outer, "signal removal flag cleanup domain changed");
            DomainIs(il, projected.Where(p => p.Effects.Any(e => Member(e, trim))),
                outer, "signal suffix cleanup must occur exactly when outermost and tombstoned");
            DomainIs(il, projected.Where(p => p.Effects.Any(e => Member(e, put))),
                RecoveryBooleanProof.And(outer, present), "signal compaction must keep exactly nonnull listeners");
            foreach (var path in flow.Paths)
            {
                RequireWrite(il, path, depth, A(0), afterDepth);
                var removals = path.Effects.Where(e => e.Kind == "write" && Same(e.Member, removed)).ToArray();
                il.Require(removals.Length <= 1 && removals.All(e => e.Values[0].Same(A(0)) && e.Values[1].IsNumber(0)),
                    "signal cleanup flag write changed");
                var trims = path.Effects.Where(e => Member(e, trim)).ToArray();
                il.Require(trims.Length <= 1, "signal compaction trims repeatedly");
                foreach (var call in path.Effects.Where(e => Member(e, count)))
                    il.Require(call.Values.Length == 1 && call.Values[0].Same(collection),
                        "signal compaction count belongs to a different list");
                foreach (var call in path.Effects.Where(e => Member(e, item)))
                    il.Require(call.Values.Length == 2 && call.Values[0].Same(collection) &&
                        call.Values[1].Same(element.Inputs[1]), "signal compaction reads a different element");
                if (trims.Length == 1)
                {
                    il.Require(path.ExitLocals.TryGetValue(kept, out var keptValue), "signal final count is unavailable");
                    var suffix = new RecoveryValue("sub", null, new RecoveryValue("length", null, collection), keptValue);
                    il.Require(trims[0].Values.Length == 3 && trims[0].Values[0].Same(collection) &&
                        trims[0].Values[1].Same(keptValue) && trims[0].Values[2].Same(suffix),
                        "signal compaction removes more than its unused suffix");
                }
            }
        }

        private static void VerifySignalFinally(RecoveryIl il, MethodBase end, MethodBase invoke)
        {
            il.Require(il.Exceptions.Count == 1 &&
                il.Exceptions[0].Flags == ExceptionHandlingClauseOptions.Finally,
                "signal dispatch must propagate listener exceptions through one finally");
            var region = il.Exceptions[0];
            var handler = il.Code.Where(i => i.Offset >= region.HandlerOffset &&
                i.Offset < region.HandlerOffset + region.HandlerLength).ToArray();
            var stack = new List<RecoveryValue>(); int calls = 0; bool ended = false;
            foreach (var instruction in handler)
            {
                if (instruction.Op == OpCodes.Nop) continue;
                if (RecoveryFlow.Argument(instruction.Op, instruction.Operand, out int argument))
                { stack.Add(A(argument)); continue; }
                if (instruction.Op == OpCodes.Call || instruction.Op == OpCodes.Callvirt)
                {
                    il.Require(instruction.Operand is MethodBase target && Same(target, end) &&
                        stack.Count == 1 && stack[0].Same(A(0)), "signal finally calls a different cleanup target");
                    stack.Clear(); calls++; continue;
                }
                if (instruction.Op == OpCodes.Endfinally)
                { il.Require(stack.Count == 0, "signal finally stack changed"); ended = true; continue; }
                throw il.Failure("signal finally has an unsupported effect");
            }
            il.Require(calls == 1 && ended, "signal finally must always clean up this signal exactly once");
            foreach (var instruction in il.Code.Where(i => i.Operand is MethodBase m && Same(m, invoke)))
                il.Require(instruction.Offset >= region.TryOffset &&
                    instruction.Offset < region.TryOffset + region.TryLength,
                    "listener dispatch lies outside native cleanup protection");
        }
    }
}
