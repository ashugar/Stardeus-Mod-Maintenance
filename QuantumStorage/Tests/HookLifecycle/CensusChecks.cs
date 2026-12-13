using System;
using System.Reflection;
using Game.Systems.QuantumStorage;
using HarmonyLib;

static partial class Program
{
    static void OriginalA() { }
    static void OriginalB() { }
    static void OwnPrefix() { }
    static void OptionalIntegration() { }
    static MethodInfo Method(string name) => typeof(Program).GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic);
    static void CensusChecks()
    {
        Harmony.Info.Clear(); Harmony.Targets.Clear();
        var a = Method(nameof(OriginalA)); var b = Method(nameof(OriginalB));
        var infoA = new Patches(); var infoB = new Patches();
        var own = new Patch { owner = "quantum", PatchMethod = Method(nameof(OwnPrefix)), priority = 400, index = 2 };
        infoA.Prefixes.Add(own);
        infoA.Postfixes.Add(new Patch { owner = "foreign", PatchMethod = Method(nameof(OwnPrefix)), priority = 400, index = 1 });
        var optional = new Patch { owner = "quantum", PatchMethod = Method(nameof(OptionalIntegration)), priority = 400, index = 3 };
        infoB.Postfixes.Add(optional);
        Harmony.Info[a] = infoA; Harmony.Info[b] = infoB;
        Harmony.Targets.Add(a); Harmony.Targets.Add(b);
        var census = new ProcessHarmonyCensus("quantum", method => method != Method(nameof(OptionalIntegration)));
        Must(Failure(census.Validate) is InvalidOperationException, "uncaptured metadata cannot pass retained-hook validation");
        census.Capture(); census.Validate();
        Harmony.Targets.Reverse(); census.Validate();
        Must(true, "target enumeration order does not change retained membership identity");
        own.priority++;
        Must(Failure(census.Validate) is InvalidOperationException, "changed own priority is refused");
        own.priority--;
        own.index++;
        Must(Failure(census.Validate) is InvalidOperationException, "removed/reinserted own hook with a different insertion index is refused");
        own.index--;
        own.before = new[] { "foreign" };
        Must(Failure(census.Validate) is InvalidOperationException, "changed before directive is refused");
        own.before = null; own.after = new[] { "foreign" };
        Must(Failure(census.Validate) is InvalidOperationException, "changed after directive is refused");
        own.after = null;
        infoA.Prefixes.Add(own);
        Must(Failure(census.Validate) is InvalidOperationException, "duplicate own hook is refused");
        infoA.Prefixes.RemoveAt(1); infoA.Prefixes.Clear();
        Must(Failure(census.Validate) is InvalidOperationException, "missing own hook is refused");
        infoA.Prefixes.Add(own);
        own.PatchMethod = Method(nameof(OptionalIntegration));
        Must(Failure(census.Validate) is InvalidOperationException, "changed own method is refused even when replacement falls outside selected group");
        own.PatchMethod = Method(nameof(OwnPrefix));
        optional.index++; infoB.Postfixes.Clear(); census.Validate();
        Must(true, "separate optional integration membership is excluded from main-group census");
        infoA.Postfixes.Clear(); census.Validate();
        Must(true, "foreign membership is intentionally outside this own-membership census; separate compatibility checks remain required");
    }
}
