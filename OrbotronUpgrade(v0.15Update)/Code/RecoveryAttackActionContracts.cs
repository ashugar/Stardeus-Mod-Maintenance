using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace OrbotronUpgrade
{
    internal sealed partial class RecoveryContractInspection
    {
        // BCL List/Dictionary behavior is a framework boundary, bound by actual
        // constructed Type/MethodInfo identity. Native receivers, values,
        // traversal conditions and effects are proved below without execution.
        internal partial void AttackAndActionRefresh();
        internal partial void AttackAndActionRefresh()
        {
            AttackCanDo();
            ActionIndexDirty();
            AttackListRefresh();
            ActionAvailability();
        }
        private void AttackCanDo()
        {
            var jobs = T("Game.Systems.Mental.Jobs");
            var slot = T("Game.Systems.Mental.JobSlot");
            var slots = F(jobs, "JobSlots");
            var dictionary = typeof(Dictionary<,>).MakeGenericType(typeof(int), slot);
            var lookup = dictionary.GetMethod("TryGetValue", new[] { typeof(int), slot.MakeByRefType() });
            var doable = M(slot, "get_IsDoable", typeof(bool));
            var method = M(jobs, "CanDo", typeof(bool), typeof(int));
            var il = new RecoveryIl(method); var flow = new RecoveryFlow(il); Acyclic(il, flow);
            Only(il, flow, Array.Empty<FieldInfo>(), new[] { lookup, doable });
            var collection = V(slots, A(0));
            var contains = new RecoveryValue("contains", null, collection, A(1));
            var found = new RecoveryValue("lookup", null, collection, A(1));
            il.Require(RecoveryBooleanProof.Equivalent(il, RecoveryBooleanProof.ReturnValue(flow.Paths),
                RecoveryBooleanProof.And(contains, C(doable, found))), "job capability lookup or priority restriction changed");
            foreach (var path in flow.Paths)
            {
                var calls = path.Effects.Where(e => Member(e, lookup)).ToArray();
                il.Require(calls.Length == 1 && calls[0].Values.Length == 3 &&
                    calls[0].Values[0].Same(collection) && calls[0].Values[1].Same(A(1)) &&
                    calls[0].Values[2].Kind == "local-address", "capability lookup provenance changed");
                foreach (var call in path.Effects.Where(e => Member(e, doable)))
                    il.Require(call.Values.Length == 1 && call.Values[0].Same(found),
                        "capability must inspect the same retrieved slot");
            }
        }
        private void ActionIndexDirty()
        {
            var type = T("Game.Systems.AI.AIActionIndex");
            var dirty = F(type, "indexedCount");
            var il = new RecoveryIl(M(type, "MarkDirty", typeof(void)));
            var flow = new RecoveryFlow(il); Acyclic(il, flow);
            Only(il, flow, new[] { dirty }, Array.Empty<MethodBase>());
            il.Require(dirty.FieldType == typeof(int) && !dirty.IsStatic, "action index dirty field changed");
            foreach (var path in flow.Paths) RequireWrite(il, path, dirty, A(0), N(-1));
        }
        private static IEnumerable<RecoveryValue> AAValues(RecoveryValue value)
        {
            if (value == null) yield break;
            yield return value;
            foreach (var child in value.Inputs)
                foreach (var nested in AAValues(child)) yield return nested;
        }
        private static RecoveryValue AAElement(RecoveryIl il, RecoveryFlow flow, RecoveryValue collection)
        {
            var all = flow.Paths.SelectMany(p => p.Conditions.Select(c => c.Value)
                .Concat(p.Effects.SelectMany(e => e.Values)).Concat(new[] { p.Returned }))
                .SelectMany(AAValues).Where(v => v.Kind == "iteration-element" &&
                    v.Inputs.Length == 2 && v.Inputs[0].Same(collection)).ToArray();
            var distinct = new List<RecoveryValue>();
            foreach (var value in all) if (!distinct.Any(x => x.Same(value))) distinct.Add(value);
            il.Require(distinct.Count == 1, "required collection has no unique proven traversal element");
            return distinct[0];
        }
        private void AttackListRefresh()
        {
            var body = T("Game.Systems.BodyParts.Body");
            var data = T("Game.Systems.Creatures.BeingData");
            var mind = T("Game.Systems.Mental.Mind");
            var jobs = T("Game.Systems.Mental.Jobs");
            var attack = T("Game.Systems.AI.Combat.AttackMethod");
            var active = F(body, "AttackMethods"); var disabled = F(body, "disabledAttackMethods");
            var version = F(body, "AttackMethodsVersion");
            var list = typeof(List<>).MakeGenericType(attack);
            var count = list.GetMethod("get_Count", Type.EmptyTypes);
            var item = list.GetMethod("get_Item", new[] { typeof(int) });
            var add = list.GetMethod("Add", new[] { attack });
            var remove = list.GetMethod("RemoveAt", new[] { typeof(int) });
#if STARDEUS_1_0_OR_NEWER
            var canDo = CombatCapability(jobs);
#else
            var canDo = M(jobs, "CanDo", typeof(bool), typeof(int));
#endif
            var il = new RecoveryIl(M(body, "ValidateAttackMethods", typeof(void)));
            var flow = new RecoveryFlow(il); RecoveryLoopProof.Verify(il, flow);
            il.Require(il.Exceptions.Count == 0 && !active.IsStatic && !disabled.IsStatic &&
                active.FieldType == list && disabled.FieldType == list && active.IsInitOnly && disabled.IsInitOnly,
                "attack collection ownership or exception flow changed");
            Only(il, flow, new[] { version }, new[] { count, item, add, remove, canDo });
            var ownedJobs = V(F(mind, "Jobs"), V(F(data, "Mind"), V(F(body, "Owner"), A(0))));
            var ids = typeof(Game.CodeGen.JobTypeIdH);
            var meleeKey = N(Convert.ToInt32(ids.GetField("Melee").GetRawConstantValue()));
            var shootingKey = N(Convert.ToInt32(ids.GetField("Shooting").GetRawConstantValue()));
            var melee = C(canDo, ownedJobs, meleeKey); var shooting = C(canDo, ownedJobs, shootingKey);
            var activeValue = V(active, A(0)); var disabledValue = V(disabled, A(0));
            foreach (var path in flow.Paths)
            {
                RequireWrite(il, path, version, A(0), new RecoveryValue("add", null, V(version, A(0)), N(1)));
                var capabilities = path.Effects.Where(e => Member(e, canDo)).ToArray();
                il.Require(capabilities.Length == 2 &&
                    capabilities.Count(e => e.Values.Length == 2 && e.Values[0].Same(ownedJobs) && e.Values[1].Same(meleeKey)) == 1 &&
                    capabilities.Count(e => e.Values.Length == 2 && e.Values[0].Same(ownedJobs) && e.Values[1].Same(shootingKey)) == 1,
                    "attack checks must use the owning mind's melee and shooting jobs");
                foreach (var call in path.Effects.Where(e => Member(e, count)))
                    il.Require(call.Values.Length == 1 &&
                        (call.Values[0].Same(activeValue) || call.Values[0].Same(disabledValue)),
                        "attack count collection changed");
            }
            AttackMove(il, flow, activeValue, disabledValue, F(attack, "IsMelee"), melee, shooting,
                item, add, remove, false);
            AttackMove(il, flow, disabledValue, activeValue, F(attack, "IsMelee"), melee, shooting,
                item, add, remove, true);
        }
        private static void AttackMove(RecoveryIl il, RecoveryFlow flow, RecoveryValue source,
            RecoveryValue destination, FieldInfo isMelee, RecoveryValue melee, RecoveryValue shooting,
            MethodInfo item, MethodInfo add, MethodInfo remove, bool enable)
        {
            var element = AAElement(il, flow, source);
            il.Require(element.Inputs[1].Kind == "loop-index", "attack item has no induction origin");
            int header = Convert.ToInt32(element.Inputs[1].Data);
            var cycling = flow.Paths.Where(p => p.LoopHeader == header).ToArray();
            il.Require(cycling.Length != 0, "attack traversal has no induction backedge");
            int latch = cycling.Select(p => p.LoopLatch).Distinct().Single();
            var paths = flow.Paths.Where(p => p.Effects.Any(e => Member(e, item) &&
                e.Values[0].Same(source) && e.Instruction >= header && e.Instruction <= latch)).ToArray();
            il.Require(paths.Length != 0, "attack traversal body missing");
            var capability = RecoveryBooleanProof.Or(
                RecoveryBooleanProof.And(V(isMelee, element), melee),
                RecoveryBooleanProof.And(RecoveryBooleanProof.Not(V(isMelee, element)), shooting));
            var move = enable ? capability : RecoveryBooleanProof.Not(capability);
            var moved = paths.Where(p => p.Effects.Any(e => Member(e, remove) &&
                e.Values[0].Same(source) && e.Instruction >= header && e.Instruction <= latch)).ToArray();
            il.Require(RecoveryBooleanProof.Equivalent(il, RecoveryBooleanProof.Domain(moved),
                RecoveryBooleanProof.And(RecoveryBooleanProof.Domain(paths), move)),
                "attack move must follow the matching job's capability");
            foreach (var path in paths)
            {
                var reads = path.Effects.Where(e => Member(e, item) && e.Values[0].Same(source) &&
                    e.Instruction >= header && e.Instruction <= latch).ToArray();
                il.Require(reads.Length == 1 && reads[0].Values.Length == 2 &&
                    reads[0].Values[1].Same(element.Inputs[1]), "attack must read each current induction item");
                var removals = path.Effects.Where(e => Member(e, remove) && e.Instruction >= header && e.Instruction <= latch).ToArray();
                var additions = path.Effects.Where(e => Member(e, add) && e.Instruction >= header && e.Instruction <= latch).ToArray();
                bool moving = moved.Contains(path);
                il.Require(removals.Length == (moving ? 1 : 0) && additions.Length == (moving ? 1 : 0),
                    "attack traversal has an extra or missing collection mutation");
                if (!moving) continue;
                var r = removals[0]; var a = additions[0];
                il.Require(r.Values.Length == 2 && r.Values[0].Same(source) &&
                    r.Values[1].Same(element.Inputs[1]) && a.Values.Length == 2 &&
                    a.Values[0].Same(destination) && a.Values[1].Same(element),
                    "attack move must retain its same item and owned collection");
                il.Require(enable ? a.Instruction < r.Instruction : r.Instruction < a.Instruction,
                    "attack transfer ordering changed");
            }
            foreach (var path in flow.Paths)
                foreach (var effect in path.Effects.Where(e => Member(e, remove) && e.Values[0].Same(source)))
                    il.Require(effect.Instruction >= header && effect.Instruction <= latch &&
                        effect.Values[1].Same(element.Inputs[1]), "attack removal escaped its proven traversal");
        }
        private void ActionAvailability()
        {
            var action = T("Game.Systems.AI.AIAction"); var agent = T("Game.Systems.AI.AIAgentComp");
            var being = T("Game.Systems.Creatures.BeingData"); var mind = T("Game.Systems.Mental.Mind");
            var jobs = T("Game.Systems.Mental.Jobs"); var slot = T("Game.Systems.Mental.JobSlot");
            var species = T("Game.Systems.Creatures.Species");
            var jobField = F(action, "JobType"); var need = F(action, "RequiredNeed");
            var required = F(action, "RequiredAbilities"); var flags = F(action, "Flags");
            var requiredFlags = F(action, "FlagsRequired"); var forbidden = F(action, "FlagsForbidden");
            var mindForbidden = F(action, "MindFlagsForbidden");
            var dataField = F(agent, "BeingData"); var mindField = F(being, "Mind");
            var speciesField = F(being, "Species"); var mindSpecies = F(mind, "Species");
            var speciesFlags = F(species, "StatFlags"); var health = F(mind, "Health");
            var getJobs = M(agent, "get_Jobs", jobs); var tryJob = M(jobs, "TryJob", typeof(bool), typeof(int), slot.MakeByRefType());
            var incapable = M(slot, "get_Incapable", typeof(bool));
            var hasNeed = M(being, "HasNeed", typeof(bool), typeof(int));
            var noAbilities = M(action, "get_DoesNotRequireAbilities", typeof(bool));
            var hasAbilities = MS(T("Game.Systems.Creatures.BeingUtils"), "HasAbilities", typeof(bool), being, required.FieldType);
            var diagnostic = MS(typeof(KL.Utils.D), "Err", typeof(void), typeof(string), typeof(object));
            var method = (MethodInfo)M(action, "IsAvailableFor", typeof(bool), agent);
            var il = new RecoveryIl(method); var flow = new RecoveryFlow(il); Acyclic(il, flow);
            il.Require(!method.IsVirtual, "action availability became virtual dispatch");
            Only(il, flow, Array.Empty<FieldInfo>(), new[] { getJobs, tryJob, incapable, hasNeed, noAbilities, hasAbilities, diagnostic });
            var data = V(dataField, A(1)); var owningMind = V(mindField, data);
            var ownJobs = V(F(mind, "Jobs"), V(mindField, V(dataField, A(0))));
            AAPureGetter(getJobs, ownJobs);
            int noAbilityMask = Convert.ToInt32(Enum.Parse(flags.FieldType, "DoesNotRequireAbilities"));
            var getterResult = RecoveryBooleanProof.Equal(new RecoveryValue("and", null, V(flags, A(0)), N(noAbilityMask)), N(noAbilityMask));
            AAPureGetter(noAbilities, getterResult);
            var lookups = flow.Paths.SelectMany(p => p.Effects).Where(e => Member(e, tryJob)).ToArray();
            il.Require(lookups.Length != 0, "action job lookup missing");
            var lookup = C(tryJob, C(getJobs, A(1)), V(jobField, A(0)), lookups[0].Values[2]);
            var found = new RecoveryValue("out", tryJob, lookup, N(1));
            var jobAllowed = RecoveryBooleanProof.Or(RecoveryBooleanProof.Not(V(jobField, A(0))),
                RecoveryBooleanProof.And(lookup, RecoveryBooleanProof.Not(C(incapable, found))));
            var needAllowed = RecoveryBooleanProof.Or(RecoveryBooleanProof.Not(V(need, A(0))), C(hasNeed, data, V(need, A(0))));
            var bodyFlags = V(speciesFlags, V(speciesField, data));
            var req = V(requiredFlags, A(0)); var forbid = V(forbidden, A(0)); var mForbid = V(mindForbidden, A(0));
            var flagsAllowed = RecoveryBooleanProof.And(
                RecoveryBooleanProof.Or(RecoveryBooleanProof.Not(req), RecoveryBooleanProof.Equal(new RecoveryValue("and", null, req, bodyFlags), req)),
                RecoveryBooleanProof.Or(RecoveryBooleanProof.Not(forbid), RecoveryBooleanProof.Not(new RecoveryValue("and", null, forbid, bodyFlags))));
            var speciesOfMind = V(mindSpecies, owningMind);
            var mindFlagsAllowed = RecoveryBooleanProof.Or(RecoveryBooleanProof.Not(mForbid),
                RecoveryBooleanProof.Or(RecoveryBooleanProof.Not(owningMind),
                RecoveryBooleanProof.Or(RecoveryBooleanProof.Not(speciesOfMind),
                    RecoveryBooleanProof.Not(new RecoveryValue("and", null, mForbid, V(speciesFlags, speciesOfMind))))));
            int mentalMask = Convert.ToInt32(Enum.Parse(flags.FieldType, "RequiresMentalHealth"));
            var requiresHealth = RecoveryBooleanProof.Equal(new RecoveryValue("and", null, V(flags, A(0)), N(mentalMask)), N(mentalMask));
            var mentalAllowed = RecoveryBooleanProof.Or(RecoveryBooleanProof.Not(requiresHealth), V(health, owningMind));
            var lengthField = F(required.FieldType, "Length");
            var length = V(lengthField, new RecoveryValue("field-address", required, A(0)));
            var no = C(noAbilities, A(0));
            var abilitiesAllowed = RecoveryBooleanProof.Or(
                RecoveryBooleanProof.And(no, new RecoveryValue("ble", null, length, N(0))),
                RecoveryBooleanProof.And(RecoveryBooleanProof.Not(no),
                    RecoveryBooleanProof.And(length, C(hasAbilities, data, V(required, A(0))))));
            var wanted = RecoveryBooleanProof.And(jobAllowed, RecoveryBooleanProof.And(needAllowed,
                RecoveryBooleanProof.And(flagsAllowed, RecoveryBooleanProof.And(mindFlagsAllowed,
                    RecoveryBooleanProof.And(mentalAllowed, abilitiesAllowed)))));
            il.Require(RecoveryBooleanProof.Equivalent(il, RecoveryBooleanProof.ReturnValue(flow.Paths), wanted),
                "action job, need, flags, mental-health or ability restrictions changed");
            foreach (var path in flow.Paths)
            {
                il.Require(path.Effects.Count(e => Member(e, tryJob)) <= 1 &&
                    path.Effects.Count(e => Member(e, incapable)) <= 1, "action repeats slot inspection");
                foreach (var e in path.Effects)
                {
                    if (Member(e, getJobs)) il.Require(e.Values.Length == 1 && e.Values[0].Same(A(1)), "action jobs owner changed");
                    if (Member(e, tryJob)) il.Require(e.Values.Length == 3 && e.Values[0].Same(C(getJobs, A(1))) &&
                        e.Values[1].Same(V(jobField, A(0))) && e.Values[2].Same(lookups[0].Values[2]) &&
                        e.Values[2].Kind == "local-address", "action lookup key/ownership changed");
                    if (Member(e, incapable)) il.Require(e.Values.Length == 1 && e.Values[0].Same(found), "action must inspect the retrieved slot");
                    if (Member(e, hasNeed)) il.Require(e.Values.Length == 2 && e.Values[0].Same(data) && e.Values[1].Same(V(need, A(0))), "action need receiver changed");
                    if (Member(e, noAbilities)) il.Require(e.Values.Length == 1 && e.Values[0].Same(A(0)), "action ability flag receiver changed");
                    if (Member(e, hasAbilities)) il.Require(e.Values.Length == 2 && e.Values[0].Same(data) && e.Values[1].Same(V(required, A(0))), "action abilities receiver changed");
                }
            }
            ActionReadHelpers(hasNeed, hasAbilities, being, required.FieldType);
        }
        private static void AAPureGetter(MethodBase method, RecoveryValue wanted)
        {
            var il = new RecoveryIl(method); var flow = new RecoveryFlow(il); Acyclic(il, flow);
            Only(il, flow, Array.Empty<FieldInfo>(), Array.Empty<MethodBase>());
            bool boolean = method is MethodInfo mi && mi.ReturnType == typeof(bool);
            il.Require(boolean ? RecoveryBooleanProof.Equivalent(il, RecoveryBooleanProof.ReturnValue(flow.Paths), wanted) :
                flow.Paths.All(p => p.Returned != null && p.Returned.Same(wanted)), "getter value provenance changed");
        }
        private void ActionReadHelpers(MethodBase hasNeed, MethodBase hasAbilities, Type being, Type frugal)
        {
            ActionNeedMembership(hasNeed, being);
            ActionAllAbilities(hasAbilities, being, frugal);
        }
        private void ActionNeedMembership(MethodBase method, Type being)
        {
            var sources = F(being, "NeedSources");
            var source = T("Game.Systems.AI.NeedSource");
            var need = F(source, "Need"); var id = F(need.FieldType, "IdH");
            var list = typeof(List<>).MakeGenericType(source);
            var count = list.GetMethod("get_Count", Type.EmptyTypes);
            var get = list.GetMethod("get_Item", new[] { typeof(int) });
            var il = new RecoveryIl(method); var flow = new RecoveryFlow(il); RecoveryLoopProof.Verify(il, flow);
            il.Require(sources.FieldType == list, "need collection element type changed");
            Only(il, flow, Array.Empty<FieldInfo>(), new[] { count, get });
            var collection = V(sources, A(0)); var element = AAElement(il, flow, collection);
            var matched = RecoveryBooleanProof.Equal(V(id, V(need, element)), A(1));
            var visits = flow.Paths.Where(p => p.Effects.Any(e => Member(e, get))).ToArray();
            var success = flow.Paths.Where(p => p.Returned != null && p.Returned.IsNumber(1)).ToArray();
            il.Require(RecoveryBooleanProof.Equivalent(il, RecoveryBooleanProof.Domain(success),
                RecoveryBooleanProof.And(RecoveryBooleanProof.Domain(visits), matched)),
                "need membership must return true only for the requested need");
            foreach (var path in flow.Paths)
            {
                if (path.Returned != null) il.Require(path.Returned.IsNumber(0) || path.Returned.IsNumber(1), "need return is not boolean");
                var reads = path.Effects.Where(e => Member(e, get)).ToArray();
                il.Require(reads.Length <= 1 && (path.LoopHeader < 0 || reads.Length == 1), "need traversal skips or repeats an element");
                foreach (var read in reads) il.Require(read.Values.Length == 2 && read.Values[0].Same(collection) &&
                    read.Values[1].Same(element.Inputs[1]), "need traversal collection/index changed");
                foreach (var call in path.Effects.Where(e => Member(e, count)))
                    il.Require(call.Values.Length == 1 && call.Values[0].Same(collection), "need traversal count receiver changed");
            }
            var empty = flow.Paths.Where(p => !p.Effects.Any(e => Member(e, get))).ToArray();
            var bound = new RecoveryValue("bge", null,
                new RecoveryValue("sub", null, new RecoveryValue("length", null, collection), N(1)), N(0));
            il.Require(RecoveryBooleanProof.Equivalent(il, RecoveryBooleanProof.Domain(empty), RecoveryBooleanProof.Not(bound)),
                "need traversal may skip a nonempty collection");
            foreach (var path in empty) il.Require(path.Returned != null && path.Returned.IsNumber(0), "empty need collection must not match");
        }
        private void ActionAllAbilities(MethodBase method, Type being, Type frugal)
        {
            var length = F(frugal, "Length"); var first = F(frugal, "First"); var second = F(frugal, "Second"); var items = F(frugal, "Items");
            var get = M(frugal, "get_Item", typeof(int), typeof(int));
            var gi = new RecoveryIl(get); var gf = new RecoveryFlow(gi); Acyclic(gi, gf);
            Only(gi, gf, Array.Empty<FieldInfo>(), Array.Empty<MethodBase>());
            gi.Require(length.FieldType == typeof(int) && first.FieldType == typeof(int) &&
                second.FieldType == typeof(int) && items.FieldType == typeof(int[]), "ability collection storage changed");
            var zero = RecoveryBooleanProof.Not(A(1));
            var one = RecoveryBooleanProof.And(A(1), RecoveryBooleanProof.Equal(A(1), N(1)));
            var other = RecoveryBooleanProof.And(A(1), RecoveryBooleanProof.Not(RecoveryBooleanProof.Equal(A(1), N(1))));
            var arrayItem = new RecoveryValue("element", null, V(items, A(0)), A(1));
            gi.Require(RecoveryBooleanProof.Equivalent(gi, RecoveryBooleanProof.Domain(gf.Paths.Where(p => p.Returned != null && p.Returned.Same(V(first, A(0))))), zero) &&
                RecoveryBooleanProof.Equivalent(gi, RecoveryBooleanProof.Domain(gf.Paths.Where(p => p.Returned != null && p.Returned.Same(V(second, A(0))))), one) &&
                RecoveryBooleanProof.Equivalent(gi, RecoveryBooleanProof.Domain(gf.Paths.Where(p => p.Returned != null && p.Returned.Same(arrayItem))), other),
                "ability collection index-to-storage mapping changed");
            var hasAbility = M(being, "HasAbility", typeof(bool), typeof(int));
            var il = new RecoveryIl(method);
            var flow = new RecoveryFlow(il, traversal: new[] { new RecoveryTraversalMethods(length, get) });
            RecoveryLoopProof.Verify(il, flow);
            Only(il, flow, Array.Empty<FieldInfo>(), new[] { get, hasAbility });
            var element = AAElement(il, flow, A(1));
            var predicate = C(hasAbility, A(0), element);
            foreach (var path in flow.Paths)
            {
                var calls = path.Effects.Where(e => Member(e, hasAbility)).ToArray();
                var reads = path.Effects.Where(e => Member(e, get)).ToArray();
                il.Require(calls.Length <= 1 && reads.Length == calls.Length &&
                    (path.LoopHeader < 0 || calls.Length == 1), "required ability traversal skips or repeats the test");
                foreach (var read in reads)
                {
                    var receiver = read.Values[0];
                    if (receiver.Kind == "arg-address") receiver = A(Convert.ToInt32(receiver.Data));
                    il.Require(read.Values.Length == 2 && receiver.Same(A(1)) &&
                        read.Values[1].Same(element.Inputs[1]), "required ability storage receiver/index changed");
                }
                foreach (var call in calls) il.Require(call.Values.Length == 2 && call.Values[0].Same(A(0)) &&
                    call.Values[1].Same(element), "required ability must use the same being and current ability ID");
                if (path.Returned == null)
                    il.Require(path.When(predicate, true), "ability traversal continues after an unavailable ability");
                else if (path.Returned.IsNumber(0))
                    il.Require(calls.Length == 1 && path.When(predicate, false), "abilities may refuse without a missing requirement");
                else
                    il.Require(path.Returned.IsNumber(1) && !path.When(predicate, false), "abilities may accept a missing requirement");
            }
            var noReads = flow.Paths.Where(p => !p.Effects.Any(e => Member(e, get))).ToArray();
            var nonempty = new RecoveryValue("blt", null, N(0), new RecoveryValue("length", null, A(1)));
            il.Require(RecoveryBooleanProof.Equivalent(il, RecoveryBooleanProof.Domain(noReads), RecoveryBooleanProof.Not(nonempty)),
                "required abilities may skip a nonempty collection");
            foreach (var path in noReads) il.Require(path.Returned != null && path.Returned.IsNumber(1), "empty abilities must be accepted");
        }
    }
}
