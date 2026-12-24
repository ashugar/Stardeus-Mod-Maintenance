using System.Collections.Generic;
using System.Reflection;
using Game.Data;
using Game.Research;
using HarmonyLib;

namespace Game.Systems.StarWarsOverhaul
{
  internal static class FactionResearch
  {
    static object hooks;
    static bool ready;

    internal static bool Register()
    {
      var tree = typeof(ResearchTree);
      var patches = typeof(FactionResearch);
      ready = ProcessHookLifecycle.Ensure(ref hooks, "FactionResearch", "StarWarsOverhaul.FactionResearch",
        new MethodBase[] {
          AccessTools.Method(tree, nameof(ResearchTree.IsDefUnlocked), new[] { typeof(Def), typeof(bool) }),
          AccessTools.Method(tree, nameof(ResearchTree.GetUnlockableIconsFor), new[] { typeof(Def) })
        },
        new[] { AccessTools.Method(patches, nameof(Eligibility)), AccessTools.Method(patches, nameof(Icons)) },
        new[] { false, false });
      return ready;
    }

    static bool Active(ResearchTree tree) => ready && !ProcessHookLifecycle.RestartRequired
      && tree?.S != null && GameState.IsCurrent(tree.S) && ReferenceEquals(tree.S.Research, tree);

    // Only narrow the effective definition check. Shared prerequisites and progress stay native.
    static void Eligibility(ResearchTree __instance, Def __0, ref bool __result)
    {
      if (__result && __0 != null && Active(__instance))
        __result = FactionEquipment.Allows(__instance.S, __0.Id);
    }

    // Both WResearchNode and Scrollable Research Cards query this list. Preserve effect-only
    // entries and order, copying only on first exclusion in case another mod shares its list.
    static void Icons(ResearchTree __instance, ref List<(Def def, IResearchUnlockEffect effect)> __result)
    {
      if (__result == null || !Active(__instance)) return;
      var profile = FactionConstruction.For(__instance.S);
      List<(Def, IResearchUnlockEffect)> filtered = null;
      for (int i = 0; i < __result.Count; ++i)
      {
        var entry = __result[i];
        if (entry.def != null && (!FactionEquipment.Allows(__instance.S, entry.def.Id)
            || !ConstructionPolicy.Allows(profile, entry.def.Id) || !BiologicalManufacturing.Allows(profile, entry.def.Id)))
        {
          if (filtered == null) filtered = __result.GetRange(0, i);
        }
        else filtered?.Add(entry);
      }
      if (filtered != null) __result = filtered;
    }
  }
}
