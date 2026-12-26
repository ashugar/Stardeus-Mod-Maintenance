using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;

static partial class Program
{
    sealed class PanelTestRow
    {
        internal string Key;
        internal int Count;
        internal bool Valid = true;
    }

    sealed class UnreviewedCallbacks
    {
        public void WithParameter(int count) { }
        public int WithReturnValue() => 0;
        public void Generic<T>() { }
    }

    static void MaterialPanelTests()
    {
        int firstCheck = checks;
        ActualNativeGateMetadataTests();
        var patch = ModAssembly.GetType("Game.Systems.QuantumStorage.QuantumMaterialPanelPatch", true);
        var coreMethod = AccessTools.DeclaredMethod(typeof(Game.Systems.UIUX.MatStorageTab), "BuildContentsList", Type.EmptyTypes);
        Check((bool)AccessTools.Method(patch, "Prepare").Invoke(null, null), "optional UI behavior contract enables on installed Core");
        Check((bool)AccessTools.Method(patch, "IsReviewedContract").Invoke(null, new object[] { coreMethod }), "production behavioral guard accepts installed native method and discovered Action callbacks");
        Check(!(bool)AccessTools.Method(patch, "IsReviewedContract").Invoke(null, new object[] { null }), "missing root fails closed");
        Check(!(bool)AccessTools.Method(patch, "IsReviewedContract").Invoke(null, new object[] { AccessTools.Method(typeof(Program), "PrintUiHash") }), "unrelated method cannot satisfy exact root signature");
        Check(ModAssembly.GetType("Game.Systems.QuantumStorage.MaterialPanelContractFingerprint", false) == null, "obsolete whole-body fingerprint gate removed");
        // Actual-binary Action discovery and changed/harmless IL discrimination
        // are exercised in the separate BehavioralContracts mutation harness.
        var source = Enumerable.Range(0, 1000).ToDictionary(i => $"Material {i:D4}", i => i + 1);
        var sorted = source.OrderBy(p => p.Key).ToList();
        var rows = sorted.Select(p => new PanelTestRow { Key = p.Key, Count = p.Value }).ToList();
        var originalRows = rows.ToArray();
        var cache = new PanelRows<string, PanelTestRow>(sorted, rows);
        int textWrites = 0, moves = 0;
        bool Update(IList<KeyValuePair<string,int>> current) => cache.TryUpdate(current, r => r.Valid,
            (r, count) => { textWrites++; r.Count = count; },
            (r, index) => { moves++; rows.Remove(r); rows.Insert(index, r); });
        Check(Update(sorted), "initial identical notification reuses all 1000 rows");
        Check(textWrites == 0 && moves == 0, "identical notification performs no UI writes");

        var rng = new Random(733);
        for (int i = 0; i < 10000; i++)
        {
            int index = rng.Next(sorted.Count);
            var key = sorted[index].Key;
            source[key]++;
            sorted[index] = new KeyValuePair<string, int>(key, source[key]);
            Check(Update(sorted), "quantity-only update is reusable");
        }
        Check(textWrites == 10000 && moves == 0, "10000 quantity updates write only 10000 changed labels, not 10 million rows");
        Check(rows.SequenceEqual(originalRows), "every original row and its native action identity is retained");
        Check(rows.All(r => r.Count == source[r.Key]), "all displayed quantities match the full source after deposits");

        source[rows[0].Key] = 600000;
        source[rows[1].Key] = 0;
        source[rows[2].Key] = int.MaxValue;
        sorted = source.OrderBy(p => p.Key).ToList();
        Check(Update(sorted), "large stacks and zero quantities remain reusable");
        Check(rows[0].Count == 600000 && rows[1].Count == 0 && rows[2].Count == int.MaxValue,
            "large-stack, zero, and maximum integer labels retain exact quantities");
        for (int i = 0; i < 100; i++)
        {
            foreach (var key in source.Keys.Take(20).ToArray()) { source[key] = rng.Next(10); }
            sorted = i % 3 == 0 ? source.OrderBy(p => p.Key).ToList() : i % 3 == 1 ?
                source.OrderByDescending(p => p.Value).ToList() : source.OrderBy(p => p.Value).ToList();
            Check(Update(sorted), "native name/count ordering is accepted without row recreation");
            Check(rows.Select(r => r.Key).SequenceEqual(sorted.Select(p => p.Key)), "all ties and sort positions preserved exactly");
            Check(rows.All(r => r.Count == source[r.Key]), "quantity counts remain current while resorting");
        }
        int beforeWrites = textWrites, beforeMoves = moves;
        Check(!Update(sorted.Take(sorted.Count - 1).ToList()), "removed material requires full native rebuild");
        Check(!Update(sorted.Append(new KeyValuePair<string,int>("new", 1)).ToList()), "new material requires full native rebuild");
        var replaced = sorted.ToList(); replaced[0] = new KeyValuePair<string,int>("replacement", 1);
        Check(!Update(replaced), "same-sized replacement type requires rebuild");
        var duplicate = sorted.ToList(); duplicate[0] = duplicate[1];
        Check(!Update(duplicate), "duplicate identity fails closed to native rebuild");
        rows.Last().Valid = false;
        var changed = sorted.Select(p => new KeyValuePair<string,int>(p.Key, p.Value + 1)).ToList();
        Check(!Update(changed), "disposed row requires rebuild even when other quantities changed");
        Check(textWrites == beforeWrites && moves == beforeMoves, "rejected reuse never partially edits the UI");

        var empty = new PanelRows<string, PanelTestRow>(new List<KeyValuePair<string,int>>(), new List<PanelTestRow>());
        Check(empty.TryUpdate(new List<KeyValuePair<string,int>>(), _ => false, (_,_) => throw new Exception(), (_,_) => throw new Exception()),
            "empty native state is reused without any action changes");
        Check(!empty.TryUpdate(new List<KeyValuePair<string,int>> { new("first", 1) }, _ => true, (_,_) => {}, (_,_) => {}),
            "empty-to-stock transition invokes native full list construction");
        Console.WriteLine($"PASS: {checks-firstCheck} material-panel checks; 1000 rows retained, 10000 quantity notifications -> 10000 label writes / zero row replacements. Unity rendering and click interaction require in-game validation.");
    }

    static void ActualNativeGateMetadataTests()
    {
        var patch = ModAssembly.GetType("Game.Systems.QuantumStorage.QuantumMaterialPanelPatch", true);
        var policy = AccessTools.Method(patch, "RequiresNative");
        if (policy == null) return; // Frozen legacy payload predates this new policy.
        var empty = new List<KeyValuePair<Game.Constants.MatType, int>>();
        Check((bool)policy.Invoke(null, new object[] { null }), "compiled null snapshot stays native");
        Check((bool)policy.Invoke(null, new object[] { empty }), "compiled empty snapshot stays native");
        Check((bool)policy.Invoke(null, new object[] { new List<KeyValuePair<Game.Constants.MatType,int>> { new(null, 1) } }), "compiled unknown material fails closed");
        var tab = (Game.Systems.UIUX.MatStorageTab)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(Game.Systems.UIUX.MatStorageTab));
        var table = patch.GetField("Panels", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
        var panel = Activator.CreateInstance(patch.GetNestedType("Panel", BindingFlags.NonPublic), nonPublic: true);
        table.GetType().GetMethod("Add").Invoke(table, new[] { (object)tab, panel });
        var finalizer = AccessTools.Method(patch, "Finalizer");
        Check(finalizer.ReturnType == typeof(Exception) && finalizer.GetParameters().Select(p => p.ParameterType).SequenceEqual(new[] { typeof(Game.Systems.UIUX.MatStorageTab), typeof(Exception) }), "compiled finalizer preserves Harmony exception contract");
        var failure = new InvalidOperationException("native fixture sentinel");
        Check(ReferenceEquals(finalizer.Invoke(null, new object[] { tab, failure }), failure), "compiled finalizer returns original exception identity");
        object[] lookup = { tab, null };
        Check(!(bool)table.GetType().GetMethod("TryGetValue").Invoke(table, lookup), "compiled native exception invalidates prior cache");
        Check(finalizer.Invoke(null, new object[] { tab, null }) == null, "compiled success finalizer preserves null");
    }
    static IEnumerable<Type> PanelTypes(Type type)
    {
        yield return type;
        foreach (var nested in type.GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic))
            foreach (var child in PanelTypes(nested)) yield return child;
    }
}
