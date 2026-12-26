#if STARDEUS_1_0_OR_NEWER
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using static OrbotronUpgrade.RecoveryBooleanProof;

namespace OrbotronUpgrade
{
    internal sealed partial class RecoveryContractInspection
    {
        // Combat is independent of the mind's minimum working age. The body
        // can still rule it out, and the job must exist and be enabled.
        private MethodBase CombatCapability(Type jobs)
        {
            var slot = T("Game.Systems.Mental.JobSlot");
            var slots = F(jobs, "JobSlots");
            var lookup = typeof(Dictionary<,>).MakeGenericType(typeof(int), slot)
                .GetMethod("TryGetValue", new[] { typeof(int), slot.MakeByRefType() });
            var incapable = M(slot, "get_Incapable", typeof(bool));
            var baby = M(jobs, "get_IsOwnerBaby", typeof(bool));
            CombatOwner(jobs, baby);
            var method = M(jobs, "CanFightWith", typeof(bool), typeof(int));
            var il = new RecoveryIl(method);
            var flow = new RecoveryFlow(il);
            Acyclic(il, flow);
            Only(il, flow, Array.Empty<FieldInfo>(), new[] { baby, lookup, incapable });
            il.Require(!method.IsVirtual && !baby.IsVirtual && !incapable.IsVirtual,
                "combat capability dispatch changed");
            var collection = V(slots, A(0));
            var contains = new RecoveryValue("contains", null, collection, A(1));
            var found = new RecoveryValue("lookup", null, collection, A(1));
            var positive = new RecoveryValue("cgt", null, V(F(slot, "Priority"), found), N(0));
            var canLookUp = Not(C(baby, A(0)));
            var canInspect = And(canLookUp, contains);
            il.Require(Equivalent(il, ReturnValue(flow.Paths), And(canInspect, And(Not(C(incapable, found)), positive))),
                "combat requires a non-baby body, capable slot and positive priority");
            CombatCall(il, flow, baby, N(1), A(0));
            CombatCall(il, flow, incapable, canInspect, found);
            var queried = flow.Paths.Where(p => p.Effects.Any(e => Member(e, lookup)));
            il.Require(Equivalent(il, Domain(queried), canLookUp), "combat lookup must follow the body check");
            foreach (var path in queried)
            {
                var calls = path.Effects.Where(e => Member(e, lookup)).ToArray();
                il.Require(calls.Length == 1 && calls[0].Values.Length == 3 &&
                    calls[0].Values[0].Same(collection) && calls[0].Values[1].Same(A(1)) &&
                    calls[0].Values[2].Kind == "local-address", "combat job key or owner changed");
            }
            return method;
        }

        private void CombatOwner(Type jobs, MethodBase getter)
        {
            var mind = T("Game.Systems.Mental.Mind");
            var being = T("Game.Systems.Creatures.BeingData");
            var growth = T("Game.Systems.Creatures.BeingGrowth");
            var isBaby = MS(growth, "IsBaby", typeof(bool), being);
            var il = new RecoveryIl(getter);
            var flow = new RecoveryFlow(il);
            Acyclic(il, flow);
            Only(il, flow, Array.Empty<FieldInfo>(), new[] { isBaby });
            var owner = V(F(jobs, "Owner"), A(0));
            var data = V(F(mind, "Owner"), owner);
            var live = And(owner, And(data, Equal(V(F(being, "Mind"), data), owner)));
            CombatCall(il, flow, isBaby, live, data);
            il.Require(Equivalent(il, ReturnValue(flow.Paths), And(live, C(isBaby, data))),
                "baby check requires the current mind's own body");

            // Core owns life stage selection. Only its Baby stage excludes combat.
            var stage = T("Game.Systems.Creatures.LifeStageDef");
            var development = F(stage, "DevelopmentalStage");
            var young = MS(growth, "YoungStage", stage, being);
            var bi = new RecoveryIl(isBaby);
            var bf = new RecoveryFlow(bi);
            Acyclic(bi, bf);
            Only(bi, bf, Array.Empty<FieldInfo>(), new[] { young });
            CombatCall(bi, bf, young, N(1), A(0));
            var selected = C(young, A(0));
            var type = T("Game.Systems.Creatures.DevelopmentalStage");
            var baby = N(Convert.ToInt32(Enum.Parse(type, "Baby")));
            bi.Require(development.FieldType == type &&
                Equivalent(bi, ReturnValue(bf.Paths), And(selected, Equal(V(development, selected), baby))),
                "body stage must be Baby for the supplied being");
        }

        private static void CombatCall(RecoveryIl il, RecoveryFlow flow, MethodBase method,
            RecoveryValue domain, RecoveryValue argument)
        {
            var paths = flow.Paths.Where(p => p.Effects.Any(e => Member(e, method)));
            il.Require(Equivalent(il, Domain(paths), domain), "combat check condition changed for " + method.Name);
            foreach (var path in paths)
            {
                var calls = path.Effects.Where(e => Member(e, method)).ToArray();
                il.Require(calls.Length == 1 && calls[0].Values.Length == 1 && calls[0].Values[0].Same(argument),
                    "combat check target or count changed for " + method.Name);
            }
        }
    }
}
#endif
