using System;
using System.Linq;
using System.Reflection;

namespace OrbotronUpgrade
{
    internal sealed partial class RecoveryContractInspection
    {
        private partial void SlotLevel(Type slot, Type mind, Type job, MethodBase setter)
        {
            var level = F(slot, "level"); var owner = F(slot, "Owner"); var callback = F(slot, "changedB");
            var jobField = F(slot, "Job"); var providesStats = F(job, "ProvidesStats");
            Type being = T("Game.Systems.Creatures.BeingData");
            var mindOwner = F(mind, "Owner"); var beingMind = F(being, "Mind");
            var refresh = MS(T("Game.Systems.Stats.SkillStatSource"), "Refresh", typeof(void), being, job);
            var invoke = M(callback.FieldType, "Invoke", typeof(void));
            var getter = M(slot, "get_Level", typeof(byte));
            var gi = new RecoveryIl(getter); var gf = new RecoveryFlow(gi); Acyclic(gi, gf);
            Only(gi, gf, Array.Empty<FieldInfo>(), Array.Empty<MethodBase>());
            gi.Require(gf.Paths.All(p => p.Returned != null && p.Returned.Same(V(level, A(0)))),
                "level getter storage changed");
            var il = new RecoveryIl(setter); var flow = new RecoveryFlow(il); Acyclic(il, flow);
            Only(il, flow, new[] { level }, new[] { invoke, refresh });
            var changed = RecoveryBooleanProof.Not(RecoveryBooleanProof.Equal(V(level, A(0)), A(1)));
            var writes = flow.Paths.Where(p => p.Effects.Any(e => e.Kind == "write"));
            il.Require(RecoveryBooleanProof.Equivalent(il, RecoveryBooleanProof.Domain(writes), changed),
                "level must write exactly on changed value");
            foreach (var path in writes) RequireWrite(il, path, level, A(0), A(1));
            var callbacks = flow.Paths.Where(p => p.Effects.Any(e => Member(e, invoke)));
            il.Require(RecoveryBooleanProof.Equivalent(il, RecoveryBooleanProof.Domain(callbacks),
                RecoveryBooleanProof.And(changed, V(callback, A(0)))), "changed callback condition changed");
            foreach (var path in callbacks)
            {
                il.Require(path.Effects.Count(e => Member(e, invoke) && e.Values.Length == 1 &&
                    e.Values[0].Same(V(callback, A(0)))) == 1, "changed callback target changed");
                il.Require(path.Effects.Single(e => e.Kind == "write").Instruction <
                    path.Effects.Single(e => Member(e, invoke)).Instruction, "level storage must precede changed callback");
            }
            var liveMind = V(owner, A(0)); var data = V(mindOwner, liveMind); var currentJob = V(jobField, A(0));
            var shouldRefresh = RecoveryBooleanProof.And(changed, RecoveryBooleanProof.And(liveMind,
                RecoveryBooleanProof.And(data, RecoveryBooleanProof.And(V(providesStats, currentJob),
                    RecoveryBooleanProof.Equal(V(beingMind, data), liveMind)))));
            var refreshPaths = flow.Paths.Where(p => p.Effects.Any(e => Member(e, refresh)));
            il.Require(RecoveryBooleanProof.Equivalent(il, RecoveryBooleanProof.Domain(refreshPaths), shouldRefresh),
                "same-live-owner skill refresh condition changed");
            foreach (var path in refreshPaths)
            {
                il.Require(path.Effects.Count(e => Member(e, refresh) && e.Values.Length == 2 &&
                    e.Values[0].Same(data) && e.Values[1].Same(currentJob)) == 1, "skill refresh arguments changed");
                il.Require(path.Effects.Single(e => e.Kind == "write").Instruction <
                    path.Effects.Single(e => Member(e, refresh)).Instruction, "level storage must precede stat refresh");
                var callbackEffect=path.Effects.SingleOrDefault(e=>Member(e,invoke));
                if(callbackEffect!=null)
                    il.Require(callbackEffect.Instruction<path.Effects.Single(e=>Member(e,refresh)).Instruction,
                        "changed callback must precede stat refresh");
            }
        }
        private partial void SlotRestrictions(Type slot)
        {
            var flags = F(slot, "Flags"); var lacks = F(slot, "LacksAbilities"); var priority = F(slot, "Priority");
            int incapable = Convert.ToInt32(Enum.Parse(flags.FieldType, "Incapable"));
            int loves = Convert.ToInt32(Enum.Parse(flags.FieldType, "Loves"));
            if (Enum.GetUnderlyingType(flags.FieldType) != typeof(byte) ||
                incapable != (int)Game.Systems.Mental.JobAffinityFlags.Incapable ||
                loves != (int)Game.Systems.Mental.JobAffinityFlags.Loves)
                throw new RecoveryContractException(flags.FieldType.FullName + ": copied affinity flag values changed.");
            var getter = M(slot, "get_Incapable", typeof(bool));
            var il = new RecoveryIl(getter); var flow = new RecoveryFlow(il); Acyclic(il, flow);
            Only(il, flow, Array.Empty<FieldInfo>(), Array.Empty<MethodBase>());
            var permanent = RecoveryBooleanProof.Equal(
                new RecoveryValue("and", null, V(flags, A(0)), N(incapable)), N(incapable));
            il.Require(RecoveryBooleanProof.Equivalent(il, RecoveryBooleanProof.ReturnValue(flow.Paths),
                RecoveryBooleanProof.Or(V(lacks, A(0)), permanent)), "permanent/temporary incapability changed");
            var doable = M(slot, "get_IsDoable", typeof(bool));
            var di = new RecoveryIl(doable); var df = new RecoveryFlow(di); Acyclic(di, df);
            Only(di, df, Array.Empty<FieldInfo>(), new[] { getter });
            var positive = new RecoveryValue("cgt", null, V(priority, A(0)), N(0));
            di.Require(RecoveryBooleanProof.Equivalent(di, RecoveryBooleanProof.ReturnValue(df.Paths),
                RecoveryBooleanProof.And(RecoveryBooleanProof.Not(C(getter, A(0))), positive)),
                "doable requires capability and positive priority");
        }
    }
}
