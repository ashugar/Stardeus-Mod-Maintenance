using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using Game.Components;
using Game.Data;
using Game.Data.Factions;
using Game.Systems.BodyParts;
using Game.Systems.Creatures;
using Game.Systems.Diplomacy;
using Game.Systems.Items;
using Game.Systems.Mental;

// Isolated real-type fixtures. No Unity lifecycle, game process, save or player settings.
internal static class Program
{
    private const BindingFlags Flags = BindingFlags.Public | BindingFlags.NonPublic
        | BindingFlags.Instance | BindingFlags.Static;
    private static int checks;
    private static Type systemType, indexType, scopeType;
    private static Func<object, Dictionary<uint, ObjData>, ISet<Def>, uint, bool, (bool, uint[])> get;
    private static Action<object, uint> validate;
    private static Action<object> clear;
    private static Func<ObjData, Dictionary<uint, BeingData>, bool> core;
    private static Func<object, Mind, bool> hostile;
    private static Func<object, Dictionary<Def, int>, Dictionary<Def, int>> build;

    private static void Main()
    {
        var managed = Environment.GetEnvironmentVariable("MANAGED_ROOT");
        AssemblyLoadContext.Default.Resolving += (context, name) =>
        {
            var path = System.IO.Path.Combine(managed, name.Name + ".dll");
            if (!System.IO.File.Exists(path))
                path = System.IO.Path.Combine(Environment.GetEnvironmentVariable("LIVE_MODS"),
                    "AutoUtilitiesModFramework", "Libraries", name.Name + ".dll");
            return System.IO.File.Exists(path) ? context.LoadFromAssemblyPath(path) : null;
        };
        Run(Environment.GetEnvironmentVariable("MOD_DLL"));
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void Run(string dll)
    {
        var assembly = Assembly.LoadFrom(dll);
        systemType = assembly.GetType("AutoFactory.AutoFactorySys", true);
        indexType = assembly.GetType("AutoFactory.ObjectCandidateIndex", true);
        scopeType = assembly.GetType("AutoFactory.ObjectIndexScope", true);
        Bind();
        Membership();
        RowMembership(assembly.GetType("AutoFactory.RowMembershipTrial", true));
        Ownership();
        BuilderAndDelivery(false);
        BuilderAndDelivery(true);
        TrialIntegration();
        ActiveRows();
        Callbacks();
        Adaptive();
        Scope();
        Bench();
        RowBench();
        Console.WriteLine($"PASS {checks} actual candidate DLL assertions. Runtime={Environment.Version}; "
            + "dictionary mutation behavior here is .NET, not Unity Mono. See separate installed-Mono audit. Native faction-getter/component-message callbacks are exercised in this isolated process; Unity lifecycle is not.");
    }

    private static void Bind()
    {
        // Prebound calls exclude MethodInfo.Invoke boxing from performance measurements.
        var target = Expression.Parameter(typeof(object));
        var registry = Expression.Parameter(typeof(Dictionary<uint, ObjData>));
        var products = Expression.Parameter(typeof(ISet<Def>));
        var lastId = Expression.Parameter(typeof(uint));
        var supported = Expression.Parameter(typeof(bool));
        var ids = Expression.Variable(typeof(uint[]));
        var result = Expression.Variable(typeof(bool));
        var call = Expression.Call(Expression.Convert(target, indexType),
            indexType.GetMethod("TryGetCandidates", Flags), registry, products, lastId, supported, ids);
        get = Expression.Lambda<Func<object, Dictionary<uint, ObjData>, ISet<Def>, uint, bool, (bool, uint[])>>(
            Expression.Block(new[] { ids, result }, Expression.Assign(result, call),
                Expression.New(typeof(ValueTuple<bool, uint[]>).GetConstructor(new[] { typeof(bool), typeof(uint[]) }), result, ids)),
            target, registry, products, lastId, supported).Compile();
        validate = Expression.Lambda<Action<object, uint>>(Expression.Call(Expression.Convert(target, indexType),
            indexType.GetMethod("ValidateUnchanged", Flags), lastId), target, lastId).Compile();
        clear = Expression.Lambda<Action<object>>(Expression.Call(Expression.Convert(target, indexType),
            indexType.GetMethod("Clear", Flags)), target).Compile();
        core = (Func<ObjData, Dictionary<uint, BeingData>, bool>)systemType
            .GetMethod("IsCoreCountedObject", Flags).CreateDelegate(typeof(Func<ObjData, Dictionary<uint, BeingData>, bool>));
        var mind = Expression.Parameter(typeof(Mind));
        hostile = Expression.Lambda<Func<object, Mind, bool>>(Expression.Call(Expression.Convert(target, systemType),
            systemType.GetMethod("IsHostileMind", Flags), mind), target, mind).Compile();
        var counts = Expression.Parameter(typeof(Dictionary<Def, int>));
        build = Expression.Lambda<Func<object, Dictionary<Def, int>, Dictionary<Def, int>>>(
            Expression.Call(Expression.Convert(target, systemType), systemType.GetMethod("BuildOwnedObjectProductCounts", Flags), counts),
            target, counts).Compile();
    }

    private static T U<T>() => (T)RuntimeHelpers.GetUninitializedObject(typeof(T));
    private static void Check(bool value, string label)
    {
        if (!value) throw new InvalidOperationException(label);
        checks++;
    }
    private static object NewIndex() => Activator.CreateInstance(indexType, true);
    private static void Set(object instance, string name, object value)
    {
        for (var type = instance.GetType(); type != null; type = type.BaseType)
        {
            var field = type.GetField(name, Flags);
            if (field != null) { field.SetValue(instance, value); return; }
        }
        throw new MissingFieldException(instance.GetType().FullName, name);
    }
    private static object Field(object instance, string name) => instance.GetType().GetField(name, Flags).GetValue(instance);
    private static long Counter(object instance, string name)
    {
        var property = instance.GetType().GetProperty(name, Flags);
        return Convert.ToInt64(property == null ? Field(instance, name) : property.GetValue(instance));
    }
    private static ObjData Obj(uint id, Def product, ObjState state = ObjState.Stored)
    {
        var record = U<ObjData>(); record.Id = id; record.Def = product; record.State = state;
        return record;
    }
    private static void MindOf(ObjData record, FactionDef faction)
    {
        var mind = U<Mind>(); mind.Faction = faction;
        Set(record, "<Mind>k__BackingField", mind);
    }
    private static BeingData Wearer(bool player, bool missing = false)
    {
        var being = U<BeingData>(); being.Body = U<Body>();
        if (missing) being.Body.Flags = BodyFlags.Missing;
        being.Mind = U<Mind>(); being.Mind.Faction = U<FactionDef>();
        being.Mind.Faction.IsPlayer = player; being.Mind.Faction.IsBlank = !player;
        Set(being, "lastEffectiveFaction", being.Mind.Faction);
        return being;
    }

    private static void RowMembership(Type type)
    {
        object Fresh() => Activator.CreateInstance(type, true);
        var trial = Fresh();
        var registry = new object();
        var p = U<Def>(); var q = U<Def>();
        bool Begin(int size) => (bool)type.GetMethod("Begin", Flags).Invoke(trial, new object[] { registry, size });
        void Visit(Def product, bool member) =>
            type.GetMethod("Visit", Flags).Invoke(trial, new object[] { product, member });
        string Finish(bool completed) =>
            (string)type.GetMethod("Finish", Flags).Invoke(trial, new object[] { completed });
        void Sample(string label, int hits, int mismatches, int added, int removed,
            params (Def product, bool member)[] rows)
        {
            Check(Begin(rows.Length), label + " accepted");
            foreach (var row in rows) Visit(row.product, row.member);
            var report = Finish(true);
            var tokens = report.Split(' ');
            foreach (var expected in new[] { $"rows={rows.Length}", $"hits={hits}",
                $"misses={rows.Length - hits}", $"mismatches={mismatches}", $"added={added}", $"removed={removed}" })
                Check(tokens.Contains(expected), $"{label} expected {expected} in {report}");
        }

        Sample("cold duplicate rows", 0, 0, 4, 0, (p, true), (q, false), (p, true), (null, false));
        Sample("swap, change eligibility and grow", 2, 1, 1, 0,
            (q, false), (p, false), (p, false), (null, false), (q, false));
        Sample("shrink using refreshed eligibility", 3, 0, 0, 2, (q, false), (p, false), (p, false));
        Check(!Begin(3), "fourth sample rejected");

        trial = Fresh();
        Sample("initial registry", 0, 0, 1, 0, (p, true));
        registry = new object();
        Sample("replacement registry", 0, 0, 1, 0, (p, true));
        type.GetMethod("Clear", Flags).Invoke(trial, null);
        Sample("cleared registry", 0, 0, 1, 0, (p, true));
        Check(!Begin(1), "clear preserves sample limit");

        foreach (var completed in new[] { false, true })
        {
            trial = Fresh();
            Sample("before interruption", 0, 0, 1, 0, (p, true));
            Check(Begin(completed ? 2 : 1), "interrupted sample accepted");
            Visit(p, false);
            Check(Finish(completed).Contains("incomplete=true"), "aborted or short scan reported");
            Sample("interruption discards baseline", 0, 0, 1, 0, (p, true));
        }

        trial = Fresh();
        Sample("before oversize", 0, 0, 1, 0, (p, true));
        Check(!Begin(131073), "oversized registry rejected");
        Sample("oversize discards baseline", 0, 0, 1, 0, (p, true));
        trial = Fresh();
        Check(Begin(131072), "exact row limit accepted");
        Finish(false);
    }

    private static void Membership()
    {
        var p = U<Def>(); var q = U<Def>(); var products = new HashSet<Def> { p };
        var records = new Dictionary<uint, ObjData> {
            [1] = Obj(1, p), [2] = Obj(2, q), [3] = Obj(3, p, ObjState.Destroyed),
            [4] = Obj(4, p, ObjState.InDevice), [5] = Obj(5, p, ObjState.Equipped), [6] = null };
        var index = NewIndex();
        var first = get(index, records, products, 6, true);
        Check(first.Item1 && first.Item2.SequenceEqual(new uint[] { 1, 3, 4, 5 }), "all definition candidates, regardless of state");
        var reuse = get(index, records, products, 6, true);
        Check(reuse.Item1 && ReferenceEquals(first.Item2, reuse.Item2), "membership reuse");
        Check(Counter(index, "Seeds") == 1 && Counter(index, "Reuses") == 1, "seed/reuse counters");
        Check(Counter(index, "SeedRows") == 6, "seed work includes irrelevant and null rows");
        records.Remove(2); records.Add(7, Obj(7, p));
        var inserted = get(index, records, products, 7, true);
        Check(inserted.Item1 && inserted.Item2.SequenceEqual(records.Values.Where(x => x?.Def == p).Select(x => x.Id)), "remove/insert slot reuse order");
        records[3] = Obj(3, q);
        // LastId deliberately changes to cover replacement on .NET, whose version does not increment on overwrite.
        var replaced = get(index, records, products, 8, true);
        Check(replaced.Item1 && !replaced.Item2.Contains(3u), "same-count replacement detected with changed last-id guard");
        var unknown = get(index, records, products, 8, false);
        Check(!unknown.Item1, "unsupported mutation scope refuses cache");
        records[1].Def = q; records[3].Def = p;
        var changedDef = get(index, records, products, 8, false);
        Check(!changedDef.Item1, "definition changes require original scan on unsupported scope");
        var renewed = get(index, records, products, 8, true);
        Check(renewed.Item1 && renewed.Item2.SequenceEqual(records.Values.Where(x => x?.Def == p).Select(x => x.Id)), "fresh seed after unsupported scope");
        var replacementWorld = records.ToDictionary(x => x.Key, x => x.Value);
        var replacement = get(index, replacementWorld, products, 8, true);
        Check(replacement.Item1 && !ReferenceEquals(renewed.Item2, replacement.Item2), "registry replacement reseeds");
        clear(index); products.Add(q);
        var recatalog = get(index, replacementWorld, products, 8, true);
        Check(recatalog.Item1 && recatalog.Item2.Length == 5, "catalog clear/reseed includes both definitions");
        clear(index);
        Check(!get(index, null, products, 8, true).Item1, "null registry refuses indexing");
        Check(!get(index, records, null, 8, true).Item1, "null product set refuses indexing");
        var empty = get(index, new(), new HashSet<Def>(), 0, true);
        Check(empty.Item1 && empty.Item2.Length == 0, "empty registry and catalog");
        clear(index); var bad = new Dictionary<uint, ObjData> { [1] = Obj(99, p) };
        Check(!get(index, bad, products, 1, true).Item1, "key/record identity mismatch refuses indexing");
        clear(index); get(index, records, products, 8, true); records.Add(10, Obj(10, p));
        var mutationThrew = false;
        try { validate(index, 8); } catch (InvalidOperationException) { mutationThrew = true; }
        Check(mutationThrew, "membership mutation during evaluation throws");
        clear(index); get(index, records, products, 10, true);
        mutationThrew = false;
        try { validate(index, 11); } catch (InvalidOperationException) { mutationThrew = true; }
        Check(mutationThrew, "last-id mutation during evaluation throws");
    }

    private sealed class Fixture
    {
        internal object System;
        internal GameState State;
        internal Dictionary<uint, ObjData> Records = new();
        internal Dictionary<uint, BeingData> Beings = new();
        internal HashSet<Def> Products;
        internal HashSet<Def> Holders;
        internal Dictionary<Def, int> Last;
        internal Dictionary<Def, int> Pending;
    }

    private static object CreateScopeForTest()
    {
        var root = Environment.GetEnvironmentVariable("SCOPE_DIAGNOSTIC_TEST_ROOT")
            ?? System.IO.Path.Combine(System.IO.Path.GetTempPath(), "AF-ScopeNative-" + Guid.NewGuid().ToString("N"));
        var file = System.IO.Path.Combine(root, Guid.NewGuid().ToString("N"), "ObjectIndexScope.log");
        var constructor = scopeType.GetConstructor(Flags, null, new[] { typeof(string) }, null);
        if (constructor == null) throw new Exception("Candidate is missing the isolated diagnostic-path constructor");
        return constructor.Invoke(new object[] { file });
    }

    private static Fixture NewFixture(bool indexed = false)
    {
        var fixture = new Fixture { System = RuntimeHelpers.GetUninitializedObject(systemType), State = U<GameState>() };
        foreach (var field in systemType.GetFields(Flags).Where(x => !x.IsStatic))
        {
            var type = field.FieldType;
            if (type.IsGenericType && new[] { typeof(Dictionary<,>), typeof(HashSet<>), typeof(List<>) }.Contains(type.GetGenericTypeDefinition()))
                field.SetValue(fixture.System, Activator.CreateInstance(type));
        }
        Set(fixture.System, "objectCandidateIndex", NewIndex());
        foreach (var field in systemType.GetFields(Flags).Where(x => !x.IsStatic && x.FieldType.Name == "DiagnosticTiming"))
            field.SetValue(fixture.System, Activator.CreateInstance(field.FieldType, Flags, null, new object[] { "fixture" }, null));
        if (indexed)
        {
            var scope = RuntimeHelpers.GetUninitializedObject(scopeType);
            Set(scope, "generation", 0); Set(scope, "checkedGeneration", 0); Set(scope, "supported", true);
            Set(scope, "reviewedModules", new HashSet<Guid>());
            Set(fixture.System, "objectIndexScope", scope);
        }
        Set(fixture.System, "S", fixture.State);
        fixture.State.Sys = U<Game.Systems.GameSystems>();
        var diplomacy = new DiplomacySys();
        Set(fixture.State.Sys, "Diplomacy", diplomacy);
        var queryField = typeof(GameState).GetField("Query", Flags);
        var query = RuntimeHelpers.GetUninitializedObject(queryField.FieldType);
        queryField.SetValue(fixture.State, query);
        Respond(query, "GetAllObjs", (Func<Dictionary<uint, ObjData>>)(() => fixture.Records));
        Respond(query, "AllBeingData", (Func<Dictionary<uint, BeingData>>)(() => fixture.Beings));
        fixture.Products = (HashSet<Def>)Field(fixture.System, "planningRelevantObjectProducts");
        fixture.Holders = (HashSet<Def>)Field(fixture.System, "mindHolderObjectProducts");
        fixture.Last = (Dictionary<Def, int>)Field(fixture.System, "lastObjectInventoryCounts");
        fixture.Pending = (Dictionary<Def, int>)Field(fixture.System, "pendingObjectDeliveries");
        return fixture;
    }

    private static void Respond(object query, string name, Delegate responder)
    {
        var field = query.GetType().GetField(name, Flags);
        var request = Activator.CreateInstance(field.FieldType, new object[] { "fixture" });
        field.SetValue(query, request);
        var set = field.FieldType.GetMethod("SetResponder", Flags);
        set.Invoke(request, new object[] { Delegate.CreateDelegate(set.GetParameters()[0].ParameterType, responder.Target, responder.Method) });
    }

    private static Dictionary<Def, int> Original(Fixture fixture, Dictionary<Def, int> input, List<uint> trace = null)
    {
        var result = new Dictionary<Def, int>();
        foreach (var product in fixture.Products) result[product] = input != null && input.TryGetValue(product, out var count) ? count : 0;
        if (fixture.Holders.Count == 0 || fixture.Records == null) return result;
        foreach (var product in fixture.Holders) result[product] = 0;
        foreach (var record in fixture.Records.Values)
        {
            var product = record?.Def;
            if (product == null || !fixture.Holders.Contains(product)) continue;
            trace?.Add(record.Id);
            if (core(record, fixture.Beings) && !hostile(fixture.System, record.Mind)) result[product]++;
        }
        return result;
    }

    private static Dictionary<Def, int> Indexed(Fixture fixture, object index, Dictionary<Def, int> input, List<uint> trace = null)
    {
        var result = fixture.Products.ToDictionary(p => p, p => input != null && input.TryGetValue(p, out var value) ? value : 0);
        foreach (var product in fixture.Holders) result[product] = 0;
        var candidates = get(index, fixture.Records, fixture.Holders, ObjData.LastId, true);
        Check(candidates.Item1, "fixture index supported");
        foreach (var id in candidates.Item2)
        {
            if (!fixture.Records.TryGetValue(id, out var record) || record?.Def == null || !fixture.Holders.Contains(record.Def)) continue;
            trace?.Add(record.Id);
            if (core(record, fixture.Beings) && !hostile(fixture.System, record.Mind)) result[record.Def]++;
            validate(index, ObjData.LastId);
        }
        validate(index, ObjData.LastId);
        return result;
    }

    private static void Equal(Dictionary<Def, int> first, Dictionary<Def, int> second, string label)
    {
        Check(first.Count == second.Count && first.All(x => second.TryGetValue(x.Key, out var value) && value == x.Value), label);
    }

    private static void Ownership()
    {
        var fixture = NewFixture(true); var product = U<Def>(); var ordinary = U<Def>(); var second = U<Def>();
        fixture.Products.UnionWith(new[] { product, ordinary, second }); fixture.Holders.UnionWith(new[] { product, second });
        var friendly = U<FactionDef>(); friendly.IsPlayer = true;
        var neutral = U<FactionDef>(); var blank = U<FactionDef>(); blank.IsBlank = true;
        var enemy = U<FactionDef>(); enemy.Friendliness = -1;
        fixture.Beings[1] = Wearer(true); fixture.Beings[2] = Wearer(false); fixture.Beings[3] = Wearer(true, true);
        fixture.Beings[4] = Wearer(true); fixture.Beings[4].Body = null; fixture.Beings[5] = null;
        for (uint i = 1; i <= 12; i++) fixture.Records[i] = Obj(i, i == 12 ? second : product);
        fixture.Records[2].State = ObjState.Active;
        fixture.Records[3].State = ObjState.Destroyed; fixture.Records[4].State = ObjState.InDevice;
        for (uint i = 5; i <= 11; i++) { fixture.Records[i].State = ObjState.Equipped; fixture.Records[i].BeingDataId = i - 4; }
        MindOf(fixture.Records[1], friendly); MindOf(fixture.Records[2], neutral); MindOf(fixture.Records[11], blank); MindOf(fixture.Records[12], enemy);
        ObjData.LastId = 12;
        Check(Original(fixture, null)[product] == 5 && Original(fixture, null)[second] == 0, "expected ownership matrix and hostile exclusion");
        var index = NewIndex(); var input = new Dictionary<Def, int> { [ordinary] = 37, [product] = 999, [second] = 999 };
        for (int step = 0; step < 8; step++)
        {
            var oldTrace = new List<uint>(); var newTrace = new List<uint>();
            Equal(Original(fixture, input, oldTrace), Indexed(fixture, index, input, newTrace), "fresh ownership map step " + step);
            Check(oldTrace.SequenceEqual(newTrace), "candidate evaluation order step " + step);
            Equal(Original(fixture, input), build(fixture.System, input), "actual indexed builder ownership map step " + step);
            Equal(Original(fixture, null), Indexed(fixture, index, null), "null-input diplomacy map step " + step);
            switch (step)
            {
                case 0: fixture.Records[1].State = ObjState.InDevice; break;
                case 1: MindOf(fixture.Records[2], enemy); break;
                case 2: fixture.Records[3].State = ObjState.Stored; MindOf(fixture.Records[3], blank); break;
                case 3: fixture.Beings[1].Mind.Faction = blank; Set(fixture.Beings[1], "lastEffectiveFaction", blank); break;
                case 4: fixture.Records[5].BeingDataId = 999; break;
                case 5: enemy.Friendliness = 0; break;
                case 6: fixture.Beings = null; break;
            }
        }
        Check(Counter(index, "Seeds") == 1, "state/equipment/mind/faction changes reuse membership, not eligibility");
        Check(core(fixture.Records[5], null), "unresolved allBeingData remains countable");
        Check(!core(null, fixture.Beings), "null record state gate");
    }

    private static void BuilderAndDelivery(bool indexed)
    {
        var fixture = NewFixture(indexed); var product = U<Def>(); var ordinary = U<Def>();
        fixture.Products.UnionWith(new[] { product, ordinary }); fixture.Holders.Add(product);
        fixture.Records[1] = Obj(1, product); ObjData.LastId = 1;
        var input = new Dictionary<Def, int> { [product] = 99, [ordinary] = 9 };
        Equal(Original(fixture, input), build(fixture.System, input), "actual builder map indexed=" + indexed + "");
        Equal(Original(fixture, null), build(fixture.System, null), "actual null-input builder fallback");
        var priorScope = Field(fixture.System, "objectIndexScope"); Set(fixture.System, "objectIndexScope", null);
        fixture.Records[1].Def = ordinary;
        Equal(Original(fixture, input), build(fixture.System, input), "unsupported definition change removes holder");
        fixture.Records[1].Def = product;
        Equal(Original(fixture, input), build(fixture.System, input), "unsupported definition change discovers newly eligible holder");
        Set(fixture.System, "objectIndexScope", priorScope);
        var signal = systemType.GetMethod("OnObjCountChanged", Flags);
        Action emit = () => signal.Invoke(fixture.System, new object[] { input, new Dictionary<Def, int>() });
        fixture.Last[product] = 0; fixture.Pending[product] = 3; emit();
        Check(fixture.Last[product] == 1 && fixture.Pending[product] == 2, "actual positive growth consumes pending credit");
        emit(); Check(fixture.Pending[product] == 2, "unchanged count preserves pending credit");
        fixture.Records[1].State = ObjState.InDevice; emit();
        Check(fixture.Last[product] == 0 && fixture.Pending[product] == 2, "negative delta preserves pending credit");
        fixture.Records[1].State = ObjState.Stored;
        var diplomacy = systemType.GetMethod("OnFactionRelationChanged", Flags);
        diplomacy.Invoke(fixture.System, new object[] { null, null });
        Check(fixture.Last[product] == 1 && fixture.Pending[product] == 2, "diplomacy changes owned map without consuming delivery credit");
        emit(); Check(fixture.Pending[product] == 2, "later unchanged event does not consume diplomacy growth");
        fixture.Records.Add(2, Obj(2, product)); ObjData.LastId = 2; emit();
        Check(fixture.Pending[product] == 1, "subsequent real addition consumes one credit");
        fixture.Records.Add(3, Obj(3, product)); fixture.Records.Add(4, Obj(4, product)); ObjData.LastId = 4; emit();
        Check(!fixture.Pending.ContainsKey(product), "overdelivery clears pending entry");
        fixture.Records.Clear(); emit(); Check(fixture.Last[product] == 0, "last removal preserves explicit zero count");
        var index = Field(fixture.System, "objectCandidateIndex");
        var reuseBefore = Counter(index, "Reuses");
        Check(!indexed || Counter(index, "Seeds") > 0, "actual builder exercised supported index");
        Set(fixture.System, "objectCountBuildActive", true);
        Equal(Original(fixture, input), build(fixture.System, input), "nested builder uses full scan");
        Check(Counter(index, "Reuses") == reuseBefore, "nested builder does not alter outer index");
        Set(fixture.System, "objectCountBuildActive", false);
        fixture.Records[1] = Obj(1, product, ObjState.Equipped);
        fixture.Records[1].BeingDataId = 1; fixture.Beings[1] = Wearer(false);
        fixture.Beings[1].Mind.Faction.IsBlank = false; // Missing StatsBeing makes the ownership getter fail in this deliberately incomplete fixture.
        fixture.Pending[product] = 2; var beforeFailure = fixture.Last[product];
        try { emit(); Check(false, "ownership fixture exception expected"); }
        catch (TargetInvocationException e) { Check(e.InnerException is NullReferenceException, "ownership failure propagates"); }
        Check(!(bool)Field(fixture.System, "objectCountBuildActive"), "ownership failure releases busy guard");
        Check(fixture.Last[product] == beforeFailure && fixture.Pending[product] == 2, "failed map does not commit inventory or consume delivery credit");
        fixture.Beings[1].Mind.Faction.IsBlank = true;
        emit(); Check(fixture.Last[product] == 0 && fixture.Pending[product] == 2, "next valid count works after exception");
        fixture.Records = null;
        Equal(Original(fixture, input), build(fixture.System, input), "null registry preserves ordinary Core input");
    }

    public sealed class CallbackComponent : BaseComponent<CallbackComponent>
    {
        public Action Action;
        public override void Receive(IComponent sender, int message) => Action?.Invoke();
    }

    private static void CallbackOwner(Fixture fixture, Def product, Action callback)
    {
        fixture.Records[1] = Obj(1, product, ObjState.Equipped);
        fixture.Records[1].BeingDataId = 1;
        var wearer = Wearer(true);
        wearer.Being = U<Being>();
        var component = U<CallbackComponent>(); component.Action = callback;
        wearer.Being.Components = new IComponent[] { component };
        Set(wearer, "lastEffectiveFaction", null);
        fixture.Beings[1] = wearer; ObjData.LastId = 1;
    }

    private static void TrialIntegration()
    {
        var fixture = NewFixture();
        var product = U<Def>();
        var ordinary = U<Def>();
        fixture.Products.UnionWith(new[] { product, ordinary });
        fixture.Holders.Add(product);
        var scope = CreateScopeForTest();
        using var lifetime = (IDisposable)scope;
        Set(fixture.System, "objectIndexScope", scope);
        var trial = Activator.CreateInstance(systemType.Assembly.GetType("AutoFactory.RowMembershipTrial", true), true);
        Set(fixture.System, "membershipTrial", trial);
        int calls = 0;
        CallbackOwner(fixture, product, () =>
        {
            calls++;
            fixture.Records[2].Def = product;
            Check(build(fixture.System, null)[product] == 2, "nested scan sees in-place change");
        });
        fixture.Records[2] = Obj(2, ordinary);
        Check(build(fixture.System, null)[product] == 2 && calls == 1, "later row read after callback exactly once");
        var observer = Field(Field(scope, "diagnostics"), "nativeObservation");
        var path = (string)Field(scope, "diagnosticPath");
        fixture.Records[2].Def = ordinary;
        Set(observer, "started", Stopwatch.GetTimestamp() - 6L * Stopwatch.Frequency);
        Check(build(fixture.System, null)[product] == 1, "previously eligible definition leaves in place");
        EnableRows(fixture);
        Check(build(fixture.System, null)[product] == 1 && build(fixture.System, null)[product] == 1,
            "ordinary counts between independent sample passes");
        fixture.Holders.Add(ordinary);
        Set(observer, "started", Stopwatch.GetTimestamp() - 16L * Stopwatch.Frequency);
        Check(build(fixture.System, null)[ordinary] == 1, "live catalog wins even on a same-reference mismatch");
        var lines = System.IO.File.ReadAllLines(path).Where(x => x.StartsWith("membership-trial ")).ToArray();
        Check(lines.Length == 3 && lines[2].Contains("activeCompletedHits=1")
            && lines[2].Contains("activeCompletedMisses=3"), "private summary includes only completed active traversals");
        Check(lines.Length == 3 && lines[1].Contains("misses=1") && lines[2].Contains("mismatches=1"),
            "one private summary per sample, nested access never contributes");
        Check(Field(trial, "domain") == null && Counter(Field(fixture.System, "objectCandidateIndex"), "Seeds") == 0,
            "terminal observation releases references and never seeds ID index");

        using var second = (IDisposable)CreateScopeForTest();
        var pending = Activator.CreateInstance(trial.GetType(), true);
        Set(fixture.System, "objectIndexScope", second);
        Set(fixture.System, "membershipTrial", pending);
        Set(fixture.System, "lastMembershipSample", 0);
        build(fixture.System, null);
        Check(Field(pending, "domain") != null, "first comparison retained for next sample");
        Set(Field(second, "diagnostics"), "<Disabled>k__BackingField", true);
        Check(build(fixture.System, null)[product] == 1 && Field(pending, "domain") == null,
            "disabled sink discards earlier sample without losing counts");
    }

    private static void Callbacks()
    {
        var fixture = NewFixture(true); var product = U<Def>(); fixture.Products.Add(product); fixture.Holders.Add(product);
        var calls = 0; Dictionary<Def, int> nested = null;
        CallbackOwner(fixture, product, () => { calls++; nested = build(fixture.System, null); });
        var result = build(fixture.System, null);
        Check(calls == 1 && result[product] == 1 && nested[product] == 1, "actual ownership callback safely invokes nested full-scan builder");
        Check(Counter(Field(fixture.System, "objectCandidateIndex"), "Seeds") == 1
            && Counter(Field(fixture.System, "objectCandidateIndex"), "Reuses") == 0, "nested ownership callback does not reseed or reuse outer index");
        Check(!(bool)Field(fixture.System, "objectCountBuildActive"), "callback completion clears busy guard");
        foreach (var indexed in new[] { false, true })
        {
            fixture = NewFixture(indexed); product = U<Def>(); fixture.Products.Add(product); fixture.Holders.Add(product);
            calls = 0;
            CallbackOwner(fixture, product, () => { calls++; fixture.Records.Add(2, Obj(2, product)); ObjData.LastId = 2; });
            fixture.Last[product] = 0; fixture.Pending[product] = 2;
            var signal = systemType.GetMethod("OnObjCountChanged", Flags); var threw = false;
            try { signal.Invoke(fixture.System, new object[] { null, null }); }
            catch (TargetInvocationException e) { threw = e.InnerException is InvalidOperationException; }
            Check(threw && calls == 1, "final-candidate callback registry mutation fails once indexed=" + indexed);
            Check(fixture.Last[product] == 0 && fixture.Pending[product] == 2, "callback mutation never commits partial inventory/delivery indexed=" + indexed);
            Check(!(bool)Field(fixture.System, "objectCountBuildActive"), "callback failure releases busy guard indexed=" + indexed);
        }
        fixture = NewFixture(true); product = U<Def>(); fixture.Products.Add(product); fixture.Holders.Add(product);
        var liveScope = CreateScopeForTest();
        Set(liveScope, "generation", 0); Set(liveScope, "checkedGeneration", 0);
        Set(liveScope, "supported", true); Set(liveScope, "reviewedModules", new HashSet<Guid>());
        Set(fixture.System, "objectIndexScope", liveScope); calls = 0;
        CallbackOwner(fixture, product, () =>
        {
            calls++;
            System.Reflection.Emit.AssemblyBuilder.DefineDynamicAssembly(new AssemblyName("ObjectIndexCallbackScopeFixture"),
                System.Reflection.Emit.AssemblyBuilderAccess.Run);
        });
        var scopeThrew = false;
        try { build(fixture.System, null); } catch (InvalidOperationException) { scopeThrew = true; }
        Check(scopeThrew && calls == 1, "actual final-candidate assembly-load callback invalidates scope without retry");
        Check(!(bool)Field(fixture.System, "objectCountBuildActive"), "scope callback failure releases busy guard");
        ((IDisposable)liveScope).Dispose();
    }

    private static void Adaptive()
    {
        var fixture = NewFixture(true); var product = U<Def>(); var ordinary = U<Def>();
        fixture.Products.UnionWith(new[] { product, ordinary }); fixture.Holders.Add(product);
        fixture.Records[1] = Obj(1, product); fixture.Records[2] = Obj(2, ordinary); ObjData.LastId = 2;
        var input = new Dictionary<Def, int> { [ordinary] = 1 }; var index = Field(fixture.System, "objectCandidateIndex");
        for (var i = 0; i < 20; i++)
        {
            Equal(Original(fixture, input), build(fixture.System, input), "creation-heavy controller map parity " + i);
            var remove = fixture.Records.Keys.Last(); fixture.Records.Remove(remove);
            var next = ++ObjData.LastId; fixture.Records.Add(next, Obj(next, ordinary));
        }
        Check(Counter(index, "Seeds") <= 3 && Counter(index, "Fallbacks") > 0, "continuous churn bounds seeding and returns to full scan");
        Equal(Original(fixture, input), build(fixture.System, input), "final churn observation");
        var seeds = Counter(index, "Seeds");
        Equal(Original(fixture, input), build(fixture.System, input), "quiet query recovers index");
        Equal(Original(fixture, input), build(fixture.System, input), "quiet subsequent query reuses index");
        Check(Counter(index, "Seeds") > seeds && Counter(index, "Reuses") > 0, "quiet recovery seeds then reuses");
        clear(index); var resetSeeds = Counter(index, "Seeds");
        for (var i = 0; i < 20; i++)
        {
            if (i % 2 == 0)
            {
                var remove = fixture.Records.Keys.Last(); fixture.Records.Remove(remove);
                var next = ++ObjData.LastId; fixture.Records.Add(next, Obj(next, ordinary));
            }
            Equal(Original(fixture, input), build(fixture.System, input), "mixed reuse controller parity " + i);
        }
        Check(Counter(index, "Seeds") - resetSeeds == 10, "true reuse resets consecutive reseed streak");
        for (var i = 0; i < 8; i++)
        {
            var remove = fixture.Records.Keys.Last(); fixture.Records.Remove(remove);
            var next = ++ObjData.LastId; fixture.Records.Add(next, Obj(next, ordinary));
            build(fixture.System, input);
        }
        var beforeDomain = Counter(index, "Seeds");
        fixture.Records = new Dictionary<uint, ObjData>(fixture.Records);
        Equal(Original(fixture, input), build(fixture.System, input), "replacement world resets adaptive cooldown");
        Check(Counter(index, "Seeds") == beforeDomain + 1, "replacement world seeds immediately");
        var catalog = new HashSet<Def>(fixture.Holders);
        Check(get(index, fixture.Records, catalog, ObjData.LastId, true).Item1, "catalog identity change seeds immediately");
        Check(!get(index, fixture.Records, catalog, ObjData.LastId, false).Item1, "unsupported scope clears adaptive controller");
        Check(get(index, fixture.Records, catalog, ObjData.LastId, true).Item1, "supported scope can seed after refusal");
    }
    private static void Scope()
    {
        var parser = scopeType.GetMethod("TryParseModules", Flags);
        bool Parse(IEnumerable<string> lines, out HashSet<Guid> modules)
        {
            var arguments = new object[] { lines, null };
            var result = (bool)parser.Invoke(null, arguments); modules = (HashSet<Guid>)arguments[1]; return result;
        }
        var known = typeof(Def).Assembly.ManifestModule.ModuleVersionId;
        Check(Parse(new[] { known.ToString("D") }, out var parsed) && parsed.SetEquals(new[] { known }), "strict scope parser valid module");
        Check(!Parse(null, out parsed), "null scope table rejected");
        Check(!Parse(Array.Empty<string>(), out parsed), "empty scope table rejected");
        Check(!Parse(new[] { "" }, out parsed), "blank scope row rejected");
        Check(!Parse(new[] { "invalid" }, out parsed), "malformed scope row rejected");
        Check(!Parse(new[] { Guid.Empty.ToString("D") }, out parsed), "empty module identity rejected");
        Check(!Parse(new[] { known.ToString("D"), known.ToString("D") }, out parsed), "duplicate module identity rejected");
        Check(!Parse(new[] { known.ToString("N") }, out parsed), "noncanonical identity rejected");
        var scope = CreateScopeForTest();
        var supportedProperty = scopeType.GetProperty("IsSupported", Flags);
        var generationProperty = scopeType.GetProperty("Generation", Flags);
        var reviewed = scopeType.GetMethod("IsReviewedModule", Flags);
        var validateScope = scopeType.GetMethod("ValidateUnchanged", Flags);
        Check(!(bool)reviewed.Invoke(scope, new object[] { Guid.NewGuid() }), "unknown module rejected");
        Check(!(bool)supportedProperty.GetValue(scope), "unreviewed .NET host and dynamic expression assembly refuse optimization");
        var generation = (int)generationProperty.GetValue(scope);
        validateScope.Invoke(scope, new object[] { generation });
        System.Reflection.Emit.AssemblyBuilder.DefineDynamicAssembly(new AssemblyName("ObjectIndexScopeFixture"), System.Reflection.Emit.AssemblyBuilderAccess.Run);
        Check((int)generationProperty.GetValue(scope) != generation, "late assembly load changes scope generation");
        try { validateScope.Invoke(scope, new object[] { generation }); Check(false, "scope mutation must throw"); }
        catch (TargetInvocationException e) { Check(e.InnerException is InvalidOperationException, "scope mutation during evaluation throws without retry"); }
        ((IDisposable)scope).Dispose();
        Check(!(bool)supportedProperty.GetValue(scope), "disposed scope refuses optimization");
        try { validateScope.Invoke(scope, new object[] { (int)generationProperty.GetValue(scope) }); Check(false, "disposed scope must throw"); }
        catch (TargetInvocationException e) { Check(e.InnerException is InvalidOperationException, "disposed scope token invalid"); }
        var absent = RuntimeHelpers.GetUninitializedObject(scopeType);
        Check(!(bool)supportedProperty.GetValue(absent), "missing scope table refuses optimization");
    }
    private static object EnableRows(Fixture fixture)
    {
        var cache = Activator.CreateInstance(systemType.Assembly.GetType("AutoFactory.RowMembershipCache", true), true);
        Set(fixture.System, "rowMembershipCache", cache);
        return cache;
    }

    private static void ActiveRows()
    {
        var fixture = NewFixture();
        var cache = EnableRows(fixture);
        var p = U<Def>(); var q = U<Def>(); var r = U<Def>();
        fixture.Products.UnionWith(new[] { p, q, r });
        fixture.Holders.UnionWith(new[] { p, r });
        fixture.Records[1] = Obj(1, p);
        fixture.Records[2] = Obj(2, q);
        fixture.Records[3] = Obj(3, r);
        void Verify(string label) => Equal(Original(fixture, null), build(fixture.System, null), label);
        Verify("cold rows");
        Verify("warm rows");
        Check(Counter(cache, "Hits") > 0, "warm nonmember reused");
        fixture.Records[2].Def = p;
        Verify("same record enters in place");
        fixture.Records[2].Def = q;
        Verify("same record exits in place");
        fixture.Holders.Remove(r); fixture.Holders.Add(q);
        Verify("unchanged row references with same-size catalog swap");
        fixture.Holders.Remove(q); fixture.Holders.Add(r);
        Verify("restore catalog before callback");
        int calls = 0;
        CallbackOwner(fixture, p, () =>
        {
            calls++;
            fixture.Holders.Remove(r); fixture.Holders.Add(q);
            var nested = build(fixture.System, null);
            Check(nested[p] == 1 && nested[q] == 1 && nested[r] == 0, "nested scan reads new catalog");
        });
        var result = build(fixture.System, null);
        Check(calls == 1 && result[p] == 1 && result[q] == 1 && result[r] == 0,
            "callback replaces catalog entry before warmed negative row without replay");
        Verify("after nested access");
        fixture.Holders.Remove(q); fixture.Holders.Add(r);
        Verify("warm before definition callback");
        CallbackOwner(fixture, p, () => { calls++; fixture.Records[2].Def = p; });
        Check(build(fixture.System, null)[p] == 2 && calls == 2, "callback changes later Def before its turn");
        CallbackOwner(fixture, p, () => fixture.Records.Add(4, Obj(4, q)));
        try { build(fixture.System, null); Check(false, "interruption expected"); }
        catch (InvalidOperationException)
        {
            Check(fixture.Records.Count == 4 && !(bool)Field(fixture.System, "objectCountBuildActive"),
                "registry mutation propagates and releases row guard");
        }
        fixture.Records[1] = Obj(1, p);
        Verify("recovery after interrupted scan");
        fixture.Records.Add(5, null);
        for (uint i = 6; i <= 131072; i++) fixture.Records.Add(i, Obj(i, q));
        fixture.Records[131072] = Obj(131072, q);
        Verify("at capacity");
        var hits = Counter(cache, "Hits");
        Verify("reuse at capacity");
        Check(Counter(cache, "Hits") > hits, "exact capacity permits hits");
        var fallbacks = Counter(cache, "Fallbacks");
        fixture.Records.Add(131073, Obj(131073, p));
        Verify("oversized fallback counts final row");
        Check(Counter(cache, "Fallbacks") > fallbacks, "oversize uses full scan");
        fixture.Records.Remove(131073);
        fixture.Records[131072].Def = p;
        Verify("recovery after capacity fallback");
        var other = U<Def>();
        for (uint i = 6; i < 131072; i++) fixture.Records[i].Def = other;
        Verify("changed references trigger low-hit backoff");
        fallbacks = Counter(cache, "Fallbacks");
        hits = Counter(cache, "Hits");
        for (int i = 0; i < 18; i++) Verify("stable scans after high churn");
        Check(Counter(cache, "Fallbacks") > fallbacks && Counter(cache, "Hits") > hits,
            "temporary fallback followed by reuse");
    }

    private static void RowBench()
    {
        Console.WriteLine("Isolated DLL builder, unsupported ID index, 15 holder definitions. Alternating 7 pairs, "
            + "median per scan. Mutation, cache reset and parity checks outside timing. No Unity or FPS measurement.");
        MeasureRows("warm", 48573, 186, 0);
        MeasureRows("observed-churn", 48573, 186, 44);
        MeasureRows("cold", 48573, 186, 0, cold: true);
        MeasureRows("high-churn", 48573, 186, 48573 - 186);
        MeasureRows("member-heavy", 48573, 36000, 0);
        MeasureRows("catalog-churn", 48573, 186, 0, swapCatalog: true);
        MeasureRows("small", 128, 2, 0);
    }

    private static void MeasureRows(string name, int rows, int eligible, int changes, bool cold = false, bool swapCatalog = false)
    {
        var fixture = NewFixture();
        var holders = Enumerable.Range(0, 15).Select(_ => U<Def>()).ToArray();
        var alternate = U<Def>();
        var ordinary = Enumerable.Range(0, 64).Select(_ => U<Def>()).ToArray();
        fixture.Holders.UnionWith(holders);
        fixture.Products.UnionWith(holders);
        fixture.Products.UnionWith(ordinary);
        fixture.Products.Add(alternate);
        var input = fixture.Products.ToDictionary(p => p, p => 99);
        var others = new List<ObjData>();
        for (int i = 0; i < rows; i++)
        {
            var ordinal = i * eligible / rows;
            bool member = (i + 1) * eligible / rows != ordinal;
            var id = (uint)i + 1;
            var record = Obj(id, member ? holders[ordinal % holders.Length] : ordinary[others.Count % ordinary.Length]);
            fixture.Records.Add(id, record);
            if (!member) others.Add(record);
        }
        ObjData.LastId = (uint)rows;
        var expected = Original(fixture, input);
        Check(holders.Sum(p => expected[p]) == eligible, "benchmark candidate count " + name);
        var cache = EnableRows(fixture);
        var reset = (Action)cache.GetType().GetMethod("Clear", Flags).CreateDelegate(typeof(Action), cache);
        fixture.Holders.Remove(holders[0]); fixture.Holders.Add(alternate);
        var swapped = Original(fixture, input);
        fixture.Holders.Remove(alternate); fixture.Holders.Add(holders[0]);
        long fallbacks = 0, hits = 0, misses = 0;
        const int pairs = 7;
        int scans = rows < 1000 ? 500 : 50;
        var elapsed = new[] { new double[pairs], new double[pairs] };
        var allocated = new[] { new double[pairs], new double[pairs] };
        var ratios = new double[pairs];
        void Leg(int pair, int mode)
        {
            bool active = mode == 1;
            Set(fixture.System, "rowMembershipCache", active ? cache : null);
            reset();
            for (int i = 0; i < 3; i++) EqualNoCheck(expected, build(fixture.System, input));
            long priorFallbacks = Counter(cache, "Fallbacks");
            long priorHits = Counter(cache, "Hits"), priorMisses = Counter(cache, "Misses");
            long ticks = 0, bytes = 0;
            // Even scan count restores the exact initial references for each leg.
            for (int scan = 0; scan < scans; scan++)
            {
                for (int j = 0; j < changes; j++)
                {
                    int index = (int)((long)j * others.Count / changes);
                    others[index].Def = ordinary[(index + 1 - scan % 2) % ordinary.Length];
                }
                bool swappedCatalog = swapCatalog && scan % 2 == 0;
                if (swapCatalog)
                {
                    fixture.Holders.Remove(swappedCatalog ? holders[0] : alternate);
                    fixture.Holders.Add(swappedCatalog ? alternate : holders[0]);
                }
                if (cold) reset();
                long before = GC.GetAllocatedBytesForCurrentThread();
                long start = Stopwatch.GetTimestamp();
                var result = build(fixture.System, input);
                ticks += Stopwatch.GetTimestamp() - start;
                bytes += GC.GetAllocatedBytesForCurrentThread() - before;
                EqualNoCheck(swappedCatalog ? swapped : expected, result);
            }
            if (active)
            {
                fallbacks += Counter(cache, "Fallbacks") - priorFallbacks;
                hits += Counter(cache, "Hits") - priorHits;
                misses += Counter(cache, "Misses") - priorMisses;
            }
            elapsed[mode][pair] = ticks * 1000.0 / Stopwatch.Frequency / scans;
            allocated[mode][pair] = (double)bytes / scans;
        }
        for (int pair = 0; pair < pairs; pair++)
        {
            Leg(pair, pair % 2);
            Leg(pair, 1 - pair % 2);
            ratios[pair] = elapsed[1][pair] / elapsed[0][pair];
        }
        double Median(double[] samples) => samples.OrderBy(x => x).ElementAt(pairs / 2);
        Console.WriteLine($"rowBench={name} rows={rows} eligible={eligible} changed={changes} scansPerLeg={scans} "
            + $"fullMs={Median(elapsed[0]):F6} activeMs={Median(elapsed[1]):F6} pairedRatio={Median(ratios):F4} "
            + $"fullBytes={Median(allocated[0]):F0} activeBytes={Median(allocated[1]):F0} hits={hits} misses={misses} fallbacks={fallbacks}");
    }

    private static void Bench()
    {
        Console.WriteLine("Isolated actual-DLL candidate traversal benchmark: 48,575 real ObjData rows, 186 candidates; 411 calls; "
            + "alternating 5 runs. Includes actual production builder, seeding/reseeding/adaptive fallback, warmed cached scope check, fresh predicates and per-candidate guards; irrelevant remove/add mutation cost included in both loops. "
            + "Excludes first assembly-scope inventory/validation and pending accounting; supported host scope is a reflection fixture, not native guard evidence. Not Unity/FPS.");
        var fixture = NewFixture(true); var product = U<Def>(); var ordinary = U<Def>();
        fixture.Products.UnionWith(new[] { product, ordinary }); fixture.Holders.Add(product);
        for (uint i = 1; i <= 48575; i++) fixture.Records[i] = Obj(i, i <= 186 ? product : ordinary);
        ObjData.LastId = 48575;
        var input = new Dictionary<Def, int> { [product] = 186, [ordinary] = 48389 };
        foreach (var mutationEvery in new[] { 0, 2, 1 })
        {
            double oldMs = 0, newMs = 0; long oldBytes = 0, newBytes = 0, seeds = 0, reuses = 0, seedRows = 0, visits = 0, fallbacks = 0, adaptiveFallbacks = 0;
            var reference = Original(fixture, input);
            for (int repeat = 0; repeat < 5; repeat++)
            {
                var index = NewIndex(); Set(fixture.System, "objectCandidateIndex", index);
                uint rotatingId = fixture.Records.Keys.Last();
                Action mutate = () => { fixture.Records.Remove(rotatingId); rotatingId = ++ObjData.LastId; fixture.Records.Add(rotatingId, Obj(rotatingId, ordinary)); };
                Action old = () => { for (int i = 0; i < 411; i++) { if (mutationEvery > 0 && i % mutationEvery == 0) mutate(); EqualNoCheck(reference, Original(fixture, input)); } };
                Action current = () => { for (int i = 0; i < 411; i++) { if (mutationEvery > 0 && i % mutationEvery == 0) mutate(); EqualNoCheck(reference, build(fixture.System, input)); } };
                if (repeat % 2 == 0) { var x = Time(old); oldMs += x.Item1; oldBytes += x.Item2; x = Time(current); newMs += x.Item1; newBytes += x.Item2; }
                else { var x = Time(current); newMs += x.Item1; newBytes += x.Item2; x = Time(old); oldMs += x.Item1; oldBytes += x.Item2; }
                seeds += Counter(index, "Seeds"); reuses += Counter(index, "Reuses");
                seedRows += Counter(index, "SeedRows"); visits += Counter(index, "CandidateVisits"); fallbacks += Counter(index, "Fallbacks"); adaptiveFallbacks += Counter(index, "AdaptiveFallbacks");
            }
            Console.WriteLine($"mutationEvery={mutationEvery} oldMs={oldMs:F3} indexMs={newMs:F3} oldBytes={oldBytes} indexBytes={newBytes} seeds={seeds} reuse={reuses} seedRows={seedRows} candidateVisits={visits} fallbacks={fallbacks} adaptiveFallbacks={adaptiveFallbacks}");
        }
    }
    private static void EqualNoCheck(Dictionary<Def, int> first, Dictionary<Def, int> second)
    {
        if (first.Count != second.Count || first.Any(x => !second.TryGetValue(x.Key, out var value) || value != x.Value))
            throw new Exception("benchmark output mismatch");
    }
    private static (double, long) Time(Action action)
    {
        var bytes = GC.GetAllocatedBytesForCurrentThread(); var start = Stopwatch.GetTimestamp(); action();
        return (Stopwatch.GetElapsedTime(start).TotalMilliseconds, GC.GetAllocatedBytesForCurrentThread() - bytes);
    }
}











