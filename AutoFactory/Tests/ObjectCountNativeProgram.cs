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
    private static Type systemType, scopeType;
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
        RowBench();
        Console.WriteLine($"PASS {checks} actual candidate DLL assertions. Runtime={Environment.Version}; "
            + "dictionary mutation behavior here is .NET, not Unity Mono. See separate installed-Mono audit. Native faction-getter/component-message callbacks are exercised in this isolated process; Unity lifecycle is not.");
    }

    private static void Bind()
    {
        // Prebound calls exclude MethodInfo.Invoke boxing from performance measurements.
        var target = Expression.Parameter(typeof(object));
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

    private sealed class CustomComparer : IEqualityComparer<Def>
    {
        public bool Equals(Def x, Def y) => ReferenceEquals(x, y);
        public int GetHashCode(Def value) => RuntimeHelpers.GetHashCode(value);
    }

    private static void Membership()
    {
        using var fixture = NewFixture(true);
        var p = U<Def>(); var q = U<Def>();
        fixture.Products.UnionWith(new[] { p, q });
        fixture.Holders.Add(p);
        var cache = Field(fixture.System, "rowMembershipCache");
        var scope = (IDisposable)Field(fixture.System, "objectIndexScope");
        long Completed() => Counter(cache, "Hits") + Counter(cache, "Misses");
        void Verify(string label) => Equal(Original(fixture, null), build(fixture.System, null), label);
        void Fallback(string label)
        {
            var before = Completed();
            Verify(label);
            Check(Completed() == before && Field(cache, "registry") == null, label + " discards cache");
        }
        Verify("empty registry");
        fixture.Records[1] = Obj(99, p);
        fixture.Records[2] = Obj(2, q);
        fixture.Records[3] = null;
        Verify("count by value despite key mismatch");
        Verify("warm negative row");
        Check(Counter(cache, "Hits") > 0, "real scope admits row reuse");
        fixture.Records.Remove(2);
        fixture.Records.Add(4, Obj(4, p));
        Verify("remove and reuse registry slot");
        fixture.Records[4] = Obj(4, q);
        Verify("overwrite without changing LastId");
        Verify("warm overwritten row");
        var hits = Counter(cache, "Hits");
        fixture.Records = new Dictionary<uint, ObjData>(fixture.Records);
        Verify("replacement registry");
        Check(Counter(cache, "Hits") == hits && ReferenceEquals(Field(cache, "registry"), fixture.Records),
            "same rows in a new registry start cold");
        Verify("warm replacement registry");
        Set(fixture.System, "objectIndexScope", null);
        Fallback("missing scope");
        Set(fixture.System, "objectIndexScope", scope);
        Verify("scope restored");
        var original = fixture.Holders;
        fixture.Holders = new HashSet<Def>(original, new CustomComparer());
        Set(fixture.System, "mindHolderObjectProducts", fixture.Holders);
        Fallback("unsupported comparer");
        fixture.Holders = original;
        Set(fixture.System, "mindHolderObjectProducts", original);
        Verify("supported comparer restored");
        Verify("re-warm before disposal");
        Check(Counter(cache, "Hits") > hits, "reuse resumes");
        scope.Dispose();
        fixture.Records[4].Def = p;
        Fallback("disposed scope");
    }

    private sealed class Fixture : IDisposable
    {
        public void Dispose() => (Field(System, "objectIndexScope") as IDisposable)?.Dispose();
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
        var constructor = scopeType.GetConstructor(Flags, null, new[] { typeof(string), typeof(Func<MethodBase, bool>) }, null);
        if (constructor == null) throw new Exception("Candidate is missing the isolated diagnostic-path constructor");
        // The desktop test host cannot initialize Unity Mono detours.
        Func<MethodBase, bool> inspect = method => false;
        return constructor.Invoke(new object[] { file, inspect });
    }

    private static Fixture NewFixture(bool cached = false)
    {
        var fixture = new Fixture { System = RuntimeHelpers.GetUninitializedObject(systemType), State = U<GameState>() };
        foreach (var field in systemType.GetFields(Flags).Where(x => !x.IsStatic))
        {
            var type = field.FieldType;
            if (type.IsGenericType && new[] { typeof(Dictionary<,>), typeof(HashSet<>), typeof(List<>) }.Contains(type.GetGenericTypeDefinition()))
                field.SetValue(fixture.System, Activator.CreateInstance(type));
        }
        foreach (var field in systemType.GetFields(Flags).Where(x => !x.IsStatic && x.FieldType.Name == "DiagnosticTiming"))
            field.SetValue(fixture.System, Activator.CreateInstance(field.FieldType, Flags, null, new object[] { "fixture" }, null));
        if (cached)
        {
            var scope = CreateScopeForTest();
            Set(scope, "diagnosticsDisabled", true);
            EnableRows(fixture);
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

    private static Dictionary<Def, int> Original(Fixture fixture, Dictionary<Def, int> input)
    {
        var result = new Dictionary<Def, int>();
        foreach (var product in fixture.Products) result[product] = input != null && input.TryGetValue(product, out var count) ? count : 0;
        if (fixture.Holders.Count == 0 || fixture.Records == null) return result;
        foreach (var product in fixture.Holders) result[product] = 0;
        foreach (var record in fixture.Records.Values)
        {
            var product = record?.Def;
            if (product == null || !fixture.Holders.Contains(product)) continue;
            if (core(record, fixture.Beings) && !hostile(fixture.System, record.Mind)) result[product]++;
        }
        return result;
    }

    private static void Equal(Dictionary<Def, int> first, Dictionary<Def, int> second, string label)
    {
        Check(first.Count == second.Count && first.All(x => second.TryGetValue(x.Key, out var value) && value == x.Value), label);
    }

    private static void Ownership()
    {
        using var fixture = NewFixture(true); var product = U<Def>(); var ordinary = U<Def>(); var second = U<Def>();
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
        var input = new Dictionary<Def, int> { [ordinary] = 37, [product] = 999, [second] = 999 };
        for (int step = 0; step < 8; step++)
        {
            Equal(Original(fixture, input), build(fixture.System, input), "actual cached builder ownership map step " + step);
            Equal(Original(fixture, null), build(fixture.System, null), "null-input diplomacy map step " + step);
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
        Check(core(fixture.Records[5], null), "unresolved allBeingData remains countable");
        Check(!core(null, fixture.Beings), "null record state gate");
    }

    private static void BuilderAndDelivery(bool cached)
    {
        using var fixture = NewFixture(cached); var product = U<Def>(); var ordinary = U<Def>();
        fixture.Products.UnionWith(new[] { product, ordinary }); fixture.Holders.Add(product);
        fixture.Records[1] = Obj(1, product); ObjData.LastId = 1;
        var input = new Dictionary<Def, int> { [product] = 99, [ordinary] = 9 };
        Equal(Original(fixture, input), build(fixture.System, input), "actual builder map cached=" + cached);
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
        Check(Field(trial, "domain") == null, "terminal observation releases references");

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
        using var fixture = NewFixture(true); var product = U<Def>(); fixture.Products.Add(product); fixture.Holders.Add(product);
        var calls = 0; Dictionary<Def, int> nested = null;
        CallbackOwner(fixture, product, () => { calls++; nested = build(fixture.System, null); });
        var result = build(fixture.System, null);
        Check(calls == 1 && result[product] == 1 && nested[product] == 1, "actual ownership callback safely invokes nested full-scan builder");
        Check(Counter(Field(fixture.System, "rowMembershipCache"), "Misses") == 1,
            "only outer scan updates row cache");
        Check(!(bool)Field(fixture.System, "objectCountBuildActive"), "callback completion clears busy guard");
        foreach (var cached in new[] { false, true })
        {
            using var interrupted = NewFixture(cached); interrupted.Products.Add(product); interrupted.Holders.Add(product);
            calls = 0;
            CallbackOwner(interrupted, product, () => { calls++; interrupted.Records.Add(2, Obj(2, product)); ObjData.LastId = 2; });
            interrupted.Last[product] = 0; interrupted.Pending[product] = 2;
            var signal = systemType.GetMethod("OnObjCountChanged", Flags); var threw = false;
            try { signal.Invoke(interrupted.System, new object[] { null, null }); }
            catch (TargetInvocationException e) { threw = e.InnerException is InvalidOperationException; }
            Check(threw && calls == 1, "final-candidate callback registry mutation fails once cached=" + cached);
            Check(interrupted.Last[product] == 0 && interrupted.Pending[product] == 2, "callback mutation never commits partial inventory/delivery cached=" + cached);
            Check(!(bool)Field(interrupted.System, "objectCountBuildActive"), "callback failure releases busy guard cached=" + cached);
        }
        var q = U<Def>();
        fixture.Records[2] = Obj(2, q);
        var cache = Field(fixture.System, "rowMembershipCache");
        foreach (var load in new[] { true, false })
        {
            fixture.Records[2].Def = q;
            build(fixture.System, null);
            var hits = Counter(cache, "Hits");
            build(fixture.System, null);
            Check(Counter(cache, "Hits") > hits, "warmed before callback");
            calls = 0;
            CallbackOwner(fixture, product, () =>
            {
                calls++;
                if (load)
                    System.Reflection.Emit.AssemblyBuilder.DefineDynamicAssembly(new AssemblyName("ObjectIndexCallbackScopeFixture"),
                        System.Reflection.Emit.AssemblyBuilderAccess.Run);
                else
                    cache.GetType().GetMethod("Clear", Flags).Invoke(cache, null);
                fixture.Records[2].Def = product;
            });
            Check(build(fixture.System, null)[product] == 2 && calls == 1, "callback continues once after invalidation load=" + load);
            Check(!(bool)Field(fixture.System, "objectCountBuildActive") && Field(cache, "registry") == null,
                "callback releases guard and discards interrupted cache load=" + load);
        }
    }

    private static object EnableRows(Fixture fixture)
    {
        var cache = Activator.CreateInstance(systemType.Assembly.GetType("AutoFactory.RowMembershipCache", true), true);
        Set(fixture.System, "rowMembershipCache", cache);
        return cache;
    }

    private static void ActiveRows()
    {
        using var fixture = NewFixture(true);
        var cache = Field(fixture.System, "rowMembershipCache");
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
        Console.WriteLine("Isolated DLL builder, live membership contract, 15 holder definitions. Alternating 7 pairs, "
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
        using var fixture = NewFixture(true);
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
        var cache = Field(fixture.System, "rowMembershipCache");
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

    private static void EqualNoCheck(Dictionary<Def, int> first, Dictionary<Def, int> second)
    {
        if (first.Count != second.Count || first.Any(x => !second.TryGetValue(x.Key, out var value) || value != x.Value))
            throw new Exception("benchmark output mismatch");
    }
}
