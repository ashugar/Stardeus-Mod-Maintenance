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
        private void AgeEligibility()
        {
            var ages = T("Game.Systems.Mental.JobAges");
            var config = T("Game.Systems.Mental.SpeciesJobs");
            var data = T("Game.Systems.Creatures.BeingData");
            var species = T("Game.Systems.Creatures.Species");
            var mind = T("Game.Systems.Mental.Mind");
            var growth = T("Game.Systems.Creatures.BeingGrowth");
            var check = MS(ages, "IsTooYoungFor", typeof(bool), data, typeof(int));
            var min = MS(ages, "MinAgeOf", typeof(int), data, typeof(int));
            var until = MS(ages, "TooYoungUntil", typeof(int), data, typeof(int));
            var jobs = MS(ages, "JobsOf", config, data);
            var find = MS(config, "TryFor", typeof(bool), species, config.MakeByRefType());
            var threshold = M(config, "MinAgeOf", typeof(int), typeof(int));
            var baby = MS(growth, "IsBaby", typeof(bool), data);
            var end = MS(growth, "BabyUntilYears", typeof(int), species);
            var owner = V(F(data, "Mind"), A(0));
            var bodySpecies = V(F(data, "Species"), A(0));
            var mindSpecies = V(F(mind, "Species"), owner);
            var age = F(mind, "Age");

            var il = new RecoveryIl(check);
            var flow = AgeRead(il, min, until);
            il.Require(ages.IsVisible && check.IsPublic && flow.Paths.All(p => p.Effects.Count == 2) &&
                Equivalent(il, ReturnValue(flow.Paths),
                    new RecoveryValue("cgt", null, C(until, A(0), C(min, A(0), A(1))), N(0))),
                "age test must use this being and the requested job's minimum");

            il = new RecoveryIl(min);
            flow = AgeRead(il, jobs, threshold);
            var configured = C(jobs, A(0));
            AgeDomain(il, flow, p => p.Returned.Same(C(threshold, configured, A(1))) &&
                p.Effects.Count == 2, configured);
            AgeDomain(il, flow, p => p.Returned.IsNumber(0) && p.Effects.Count == 1 &&
                Member(p.Effects[0], jobs) && p.Effects[0].Values[0].Same(A(0)), Not(configured));

            AgeSpeciesLookup(jobs, find, owner, mindSpecies, bodySpecies);
            AgeTables(config, species, find, threshold);

            // Native growth owns the life stage and its duration. For a baby the
            // duration can never lower the mind's minimum or the one-year floor.
            il = new RecoveryIl(until);
            flow = AgeRead(il, baby, end);
            il.Require(age.FieldType == typeof(float), "mind age is no longer measured as float");
            var live = And(A(0), owner);
            var young = And(Not(new RecoveryValue("ble", null, A(1), N(0))),
                new RecoveryValue("blt", null, V(age, owner), new RecoveryValue("convert", "conv.r4", A(1))));
            var isBaby = C(baby, A(0));
            var years = C(end, bodySpecies);
            AgeDomain(il, flow, p => p.Effects.Count == 0 && p.Returned.IsNumber(0), Not(live));
            AgeDomain(il, flow, p => p.Effects.Count(e => Member(e, baby)) == 1, live);
            AgeDomain(il, flow, p => p.Effects.Count(e => Member(e, end)) == 1, And(live, isBaby));
            foreach (var path in flow.Paths)
            {
                il.Require(path.Effects.GroupBy(e => e.Member).All(group => group.Count() == 1),
                    "unexpected repeated growth calls");
                foreach (var e in path.Effects)
                    il.Require(e.Values.Single().Same(Member(e, baby) ? A(0) : bodySpecies),
                        "growth must inspect the current body");
            }

            // Check every result domain, including both sides of the signed max
            // and clamp, without relying on branch offsets or local numbering.
            foreach (var value in new[] { N(0), A(1), years, N(1) })
            {
                var expected = N(0);
                foreach (var initial in new[] { N(0), A(1) })
                {
                    var start = And(live, initial.IsNumber(0) ? Not(young) : young);
                    if (value.Same(initial)) expected = Or(expected, And(start, Not(isBaby)));
                    var keep = new RecoveryValue("ble", null, years, initial);
                    foreach (var candidate in new[] { initial, years })
                    {
                        var selected = And(And(start, isBaby), candidate.Same(initial) ? keep : Not(keep));
                        var positive = new RecoveryValue("bge", null, candidate, N(1));
                        if (value.Same(candidate)) expected = Or(expected, And(selected, positive));
                        if (value.IsNumber(1)) expected = Or(expected, And(selected, Not(positive)));
                    }
                }
                AgeDomain(il, flow, p => p.Effects.Count > 0 && p.Returned.Same(value), expected);
            }
        }

        private static RecoveryFlow AgeRead(RecoveryIl il, params MethodBase[] methods)
        {
            var flow = new RecoveryFlow(il);
            Acyclic(il, flow);
            Only(il, flow, Array.Empty<FieldInfo>(), methods);
            return flow;
        }

        private static void AgeDomain(RecoveryIl il, RecoveryFlow flow,
            Func<RecoveryPath, bool> matches, RecoveryValue expected)
        {
            il.Require(Equivalent(il, Domain(flow.Paths.Where(matches)), expected),
                "age restriction result, lookup provenance or branch condition changed");
        }

        private static void AgeSpeciesLookup(MethodBase jobs, MethodBase find,
            RecoveryValue owner, RecoveryValue mindSpecies, RecoveryValue bodySpecies)
        {
            var il = new RecoveryIl(jobs);
            var flow = AgeRead(il, find);
            var useMind = And(And(A(0), owner), mindSpecies);
            var useBody = And(And(A(0), Not(useMind)), bodySpecies);
            AgeDomain(il, flow, p => p.Effects.Count == 0 && p.Returned.Same(RecoveryValue.Null),
                Not(Or(useMind, useBody)));
            foreach (var source in new[] { mindSpecies, bodySpecies })
            {
                var subset = flow.Paths.Where(p => p.Effects.Count == 1 &&
                    p.Effects[0].Values[0].Same(source)).ToArray();
                il.Require(Equivalent(il, Domain(subset), source.Same(mindSpecies) ? useMind : useBody),
                    "job ages must follow the mind's species before the body's");
                foreach (var path in subset)
                {
                    var output = path.Effects[0].Values[1];
                    var success = C(find, source, output);
                    il.Require(output.Kind == "local-address" &&
                        ((path.When(success, true) && path.Returned.Same(new RecoveryValue("out", find, success, N(1)))) ||
                         (path.When(success, false) && path.Returned.Same(RecoveryValue.Null))),
                        "species job lookup must return the found record or null");
                }
            }
        }

        private void AgeTables(Type config, Type species, MethodBase find, MethodBase threshold)
        {
            var bySpecies = V(F(config, "bySpecies"), RecoveryValue.Null);
            var lookup = M(typeof(Dictionary<,>).MakeGenericType(species, config), "TryGetValue",
                typeof(bool), species, config.MakeByRefType());
            var il = new RecoveryIl(find);
            var flow = new RecoveryFlow(il);
            Acyclic(il, flow);
            Only(il, flow, Array.Empty<FieldInfo>(), new[] { lookup }, true);
            il.Require(flow.Paths.All(p => p.Effects.Count == 2 &&
                p.Returned.Same(new RecoveryValue("contains", null, bySpecies, A(0))) &&
                p.Effects.Count(e => e.Kind == "out-write" && e.Values[0].Same(A(1)) &&
                    e.Values[1].Same(new RecoveryValue("lookup", null, bySpecies, A(0)))) == 1),
                "species registry lookup changed");

            il = new RecoveryIl(threshold);
            flow = AgeRead(il, M(typeof(Dictionary<int, int>), "TryGetValue",
                typeof(bool), typeof(int), typeof(int).MakeByRefType()));
            var table = V(F(config, "minAgeByJob"), A(0));
            var found = new RecoveryValue("contains", null, table, A(1));
            var fallback = V(F(config, "oldestJobAge"), A(0));
            AgeDomain(il, flow, p => p.Effects.Count == 0 && p.Returned.IsNumber(0), Not(table));
            AgeDomain(il, flow, p => p.Effects.Count == 1 && p.Returned.Same(fallback), And(table, Not(found)));
            AgeDomain(il, flow, p => p.Effects.Count == 1 &&
                p.Returned.Same(new RecoveryValue("lookup", null, table, A(1))), And(table, found));
        }
    }
}
#endif
