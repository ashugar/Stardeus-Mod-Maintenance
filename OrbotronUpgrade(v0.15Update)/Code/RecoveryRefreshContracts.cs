using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace OrbotronUpgrade
{
    internal sealed partial class RecoveryContractInspection
    {
        internal partial void RefreshPaths()
        {
            SkillRefreshContracts();
            AttackAndActionRefresh();
            SignalRefreshContracts();
        }
        private partial void SignalRefreshContracts();

        private static IEnumerable<RecoveryValue> RefreshValues(RecoveryValue value)
        {
            if (value == null) yield break;
            yield return value;
            foreach (var input in value.Inputs)
                foreach (var nested in RefreshValues(input)) yield return nested;
        }
        private static IEnumerable<RecoveryValue> RefreshValues(RecoveryFlow flow) =>
            flow.Paths.SelectMany(p => p.Conditions.SelectMany(c => RefreshValues(c.Value))
                .Concat(p.Effects.SelectMany(e => e.Values.SelectMany(RefreshValues)))
                .Concat(RefreshValues(p.Returned)));
        private static RecoveryValue TraversedItem(RecoveryIl il, RecoveryFlow flow, RecoveryValue collection)
        {
            var items = new List<RecoveryValue>();
            foreach (var value in RefreshValues(flow).Where(v => v.Kind == "iteration-element" &&
                v.Inputs.Length == 2 && v.Inputs[0].Same(collection)))
                if (!items.Any(i => i.Same(value))) items.Add(value);
            il.Require(items.Count == 1, "required collection has no unique proved traversal item");
            return items[0];
        }
        private static RecoveryValue ForwardEntry(RecoveryValue collection) =>
            new RecoveryValue("blt", null, N(0),
                new RecoveryValue("convert", "conv.i4", new RecoveryValue("length", null, collection)));
        private static RecoveryValue ReverseEntry(RecoveryValue collection) =>
            new RecoveryValue("bge", null,
                new RecoveryValue("sub", null,
                    new RecoveryValue("convert", "conv.i4", new RecoveryValue("length", null, collection)), N(1)), N(0));
        private static void DomainIs(RecoveryIl il, IEnumerable<RecoveryPath> paths,
            RecoveryValue expected, string reason) =>
            il.Require(RecoveryBooleanProof.Equivalent(il, RecoveryBooleanProof.Domain(paths), expected), reason);
        private static void OutputEffects(RecoveryIl il, RecoveryFlow flow,
            IEnumerable<MethodBase> calls, params int[] outputArguments)
        {
            Only(il, flow, Array.Empty<FieldInfo>(), calls, true);
            foreach (var effect in flow.Paths.SelectMany(p => p.Effects)
                .Where(e => e.Kind == "out-write" || e.Kind == "indirect-write"))
                il.Require(effect.Values.Length == 2 && outputArguments.Any(n => effect.Values[0].Same(A(n))),
                    "write is not to the required output argument");
        }
        private static RecoveryValue MethodCall(RecoveryEffect effect) =>
            new RecoveryValue("call", effect.Member, effect.Values);
        private static RecoveryValue OutputOf(RecoveryEffect effect, int parameter) =>
            new RecoveryValue("out", effect.Member, MethodCall(effect), N(parameter));
        private static bool CallHas(RecoveryEffect effect, MethodBase method,
            params RecoveryValue[] requiredPrefix) =>
            Member(effect, method) && effect.Values.Length >= requiredPrefix.Length &&
                requiredPrefix.Select((v, i) => effect.Values[i].Same(v)).All(v => v);

        private void SkillRefreshContracts()
        {
            Type being = T("Game.Systems.Creatures.BeingData"), job = T("Game.Systems.Mental.JobType"),
                source = T("Game.Systems.Stats.SkillStatSource"), stat = T("Game.Systems.Stats.Stat"),
                container = T("Game.Systems.Stats.StatsContainer");
            var find = M(container, "Find", typeof(bool), typeof(int), stat.MakeByRefType());
            var dirty = M(stat, "SourcesChanged", typeof(void));
            var dirtyField = F(stat, "IsSourcesDirty");
            var di = new RecoveryIl(dirty); var df = new RecoveryFlow(di); Acyclic(di, df);
            Only(di, df, new[] { dirtyField }, Array.Empty<MethodBase>());
            di.Require(dirtyField.FieldType == typeof(bool) && !dirtyField.IsStatic &&
                df.Paths.Count == 1, "stat dirty flag shape changed");
            RequireWrite(di, df.Paths[0], dirtyField, A(0), N(1));

            var all = F(container, "AllStats"); var id = F(stat, "Id");
            var fi = new RecoveryIl(find); var ff = new RecoveryFlow(fi);
            RecoveryLoopProof.Verify(fi, ff);
            OutputEffects(fi, ff, Array.Empty<MethodBase>(), 2);
            fi.Require(all.FieldType == stat.MakeArrayType() && id.FieldType == typeof(int),
                "stat lookup key or collection type changed");
            var array = V(all, A(0)); var item = TraversedItem(fi, ff, array);
            var match = RecoveryBooleanProof.Equal(V(id, item), A(1));
            var entry = ReverseEntry(array);
            var next = new RecoveryValue("bge", null,
                new RecoveryValue("sub", null, item.Inputs[1], N(1)), N(0));
            var found = ff.Paths.Where(p => p.Returned != null && p.Returned.IsNumber(1)).ToArray();
            var absent = ff.Paths.Where(p => p.Returned != null && p.Returned.IsNumber(0)).ToArray();
            DomainIs(fi, found, RecoveryBooleanProof.And(entry, match), "stat lookup matching return condition changed");
            var noMatch = RecoveryBooleanProof.And(entry, RecoveryBooleanProof.Not(match));
            DomainIs(fi, absent, RecoveryBooleanProof.Or(RecoveryBooleanProof.Not(entry),
                RecoveryBooleanProof.And(noMatch, RecoveryBooleanProof.Not(next))),
                "stat lookup exhaustion condition changed");
            DomainIs(fi, ff.Paths.Where(p => p.LoopHeader >= 0),
                RecoveryBooleanProof.And(noMatch, next), "stat lookup continuation changed");
            foreach (var path in found.Concat(absent))
            {
                var writes = path.Effects.ToArray();
                fi.Require(writes.Length == 1 && writes[0].Kind == "indirect-write" &&
                    writes[0].Values[0].Same(A(2)) && writes[0].Values[1].Same(
                        path.Returned.IsNumber(1) ? item : RecoveryValue.Null),
                    "stat lookup output reference changed");
            }
            fi.Require(ff.Paths.Where(p => p.LoopHeader >= 0).All(p => p.Effects.Count == 0),
                "stat lookup mutates state while scanning");

            var refresh = MS(source, "Refresh", typeof(void), being, job);
            var stats = F(being, "StatsBeing"); var provides = F(job, "ProvidesStats");
            var ri = new RecoveryIl(refresh); var rf = new RecoveryFlow(ri);
            RecoveryLoopProof.Verify(ri, rf);
            Only(ri, rf, Array.Empty<FieldInfo>(), new[] { find, dirty });
            var definitions = V(provides, A(1)); var definition = TraversedItem(ri, rf, definitions);
            var statId = F(provides.FieldType.GetElementType(), "StatIdH");
            var safe = RecoveryBooleanProof.And(A(0), RecoveryBooleanProof.And(V(stats, A(0)), definitions));
            var expectedLookup = RecoveryBooleanProof.And(safe, ForwardEntry(definitions));
            var lookupPaths = rf.Paths.Where(p => p.Effects.Any(e => Member(e, find))).ToArray();
            DomainIs(ri, lookupPaths, expectedLookup, "stat refresh skips or adds lookup domains");
            foreach (var path in lookupPaths)
            {
                var lookups = path.Effects.Where(e => Member(e, find)).ToArray();
                ri.Require(lookups.Length == 1 && lookups[0].Values.Length == 3 &&
                    CallHas(lookups[0], find, V(stats, A(0)), V(statId, definition)) &&
                    lookups[0].Values[2].Kind == "local-address", "stat refresh lookup provenance changed");
                var call = MethodCall(lookups[0]); var notifications = path.Effects.Where(e => Member(e, dirty)).ToArray();
                bool accepts = RecoveryBooleanProof.Equivalent(ri, RecoveryBooleanProof.Domain(new[] { path }),
                    RecoveryBooleanProof.And(RecoveryBooleanProof.Domain(new[] { path }), call));
                ri.Require(notifications.Length == (accepts ? 1 : 0),
                    "stat refresh notification must follow a successful lookup only");
                if (accepts)
                    ri.Require(notifications[0].Values.Length == 1 &&
                        notifications[0].Values[0].Same(OutputOf(lookups[0], 1)) &&
                        notifications[0].Instruction > lookups[0].Instruction,
                        "stat refresh notifies a different stat or before lookup");
            }
            SkillEffectContract(source, being, job, stat);
        }

        private void SkillEffectContract(Type source, Type being, Type job, Type stat)
        {
            Type mind = T("Game.Systems.Mental.Mind"), jobs = T("Game.Systems.Mental.Jobs"),
                slot = T("Game.Systems.Mental.JobSlot");
            var owner = F(source, "owner"); var sourceJob = F(source, "job"); var definition = F(source, "source");
            var mindField = F(being, "Mind"); var jobsField = F(mind, "Jobs"); var key = F(job, "IdHash");
            var id = F(stat, "Id"); var statId = F(definition.FieldType, "StatIdH");
            var curveGetter = M(definition.FieldType, "get_Curve",
                definition.FieldType.GetProperty("Curve", BindingFlags.Public | BindingFlags.Instance).PropertyType);
            var curveType = ((MethodInfo)curveGetter).ReturnType;
            var evaluate = M(curveType, "Evaluate", typeof(float), typeof(float));
            var level = M(slot, "get_Level", typeof(byte));
            var lookup = M(jobs, "TryJob", typeof(bool), typeof(int), slot.MakeByRefType());
            var method = M(source, "GetEffectFor", typeof(bool), stat, typeof(float).MakeByRefType(), typeof(float).MakeByRefType());
            var il = new RecoveryIl(method); var flow = new RecoveryFlow(il); Acyclic(il, flow);
            OutputEffects(il, flow, new[] { lookup, curveGetter, evaluate, level }, 2, 3);
            var data = V(owner, A(0)); var currentMind = V(mindField, data); var currentJobs = V(jobsField, currentMind);
            var currentJob = V(sourceJob, A(0)); var currentDefinition = V(definition, A(0));
            var matching = RecoveryBooleanProof.Equal(V(id, A(1)), V(statId, currentDefinition));
            var baseDomain = RecoveryBooleanProof.And(matching, RecoveryBooleanProof.And(currentMind, currentJobs));
            var lookups = flow.Paths.SelectMany(p => p.Effects).Where(e => Member(e, lookup)).ToArray();
            il.Require(lookups.Length != 0 && lookups.All(e => e.Values.Length == 3 &&
                CallHas(e, lookup, currentJobs, V(key, currentJob)) && e.Values[2].Kind == "local-address"),
                "skill effect no longer uses the current owned job lookup");
            var lookupValue = MethodCall(lookups[0]);
            DomainIs(il, flow.Paths.Where(p => p.Effects.Any(e => Member(e, lookup))), baseDomain,
                "skill effect lookup condition changed");
            var success = RecoveryBooleanProof.And(baseDomain, lookupValue);
            var evaluates = flow.Paths.Where(p => p.Effects.Any(e => Member(e, evaluate))).ToArray();
            DomainIs(il, evaluates, success, "skill effect evaluates without a current matching job");
            foreach (var path in flow.Paths)
            {
                var writes = path.Effects.Where(e => e.Kind == "indirect-write" || e.Kind == "out-write").ToArray();
                il.Require(writes.Count(e => e.Values[0].Same(A(3))) == 1 &&
                    writes.First(e => e.Values[0].Same(A(3))).Values[1].IsNumber(0),
                    "skill effect limit output changed");
                var additions = writes.Where(e => e.Values[0].Same(A(2))).ToArray();
                il.Require(additions.Length >= 1 && additions[0].Values[1].IsNumber(0), "skill effect default is not zero");
                var evaluation = path.Effects.Where(e => Member(e, evaluate)).ToArray();
                if (evaluation.Length == 0)
                {
                    il.Require(additions.Length == 1 && path.Returned != null && path.Returned.IsNumber(0) &&
                        path.Effects.All(e => e.Member == null || Member(e, lookup)), "absent job must have no skill effect");
                    continue;
                }
                var found = path.Effects.Single(e => Member(e, lookup));
                var gotLevel = path.Effects.Single(e => Member(e, level));
                var gotCurve = path.Effects.Single(e => Member(e, curveGetter));
                il.Require(evaluation.Length == 1 && gotLevel.Values.Length == 1 &&
                    gotLevel.Values[0].Same(OutputOf(found, 1)) && gotCurve.Values.Length == 1 &&
                    gotCurve.Values[0].Same(currentDefinition), "skill effect level/curve provenance changed");
                var expectedLevel = new RecoveryValue("convert", "conv.r4", MethodCall(gotLevel));
                il.Require(evaluation[0].Values.Length == 2 && evaluation[0].Values[0].Same(MethodCall(gotCurve)) &&
                    evaluation[0].Values[1].Same(expectedLevel) && additions.Length == 2 &&
                    additions[1].Values[1].Same(MethodCall(evaluation[0])) &&
                    additions[1].Instruction > evaluation[0].Instruction,
                    "skill effect does not publish the current slot curve value");
                var nonzero = RecoveryBooleanProof.Not(RecoveryBooleanProof.Equal(
                    new RecoveryValue("read-address", null, A(2)), N(0)));
                il.Require(RecoveryBooleanProof.Equivalent(il, path.Returned, nonzero),
                    "skill effect return does not describe its output");
            }
        }
    }
}
