using System;
using System.Linq;
using System.Reflection;
using Game.Data;
using Game.Research;
using Game.Systems.UIUX;
using Game.Utils;
using HarmonyLib;

namespace Game.Systems.StarWarsOverhaul
{
  internal static class DroidTips
  {
    static object hooks;
    static bool ready, warned;
    const string Prefix = "StarWarsOverhaul.Legacy.";
    const string Root = "Research/Robotics/SWO";

    internal static string MessageKey(string id)
    {
      if (!DroidLegacy.IsRole(id)) return null;
      if (id == Root + "MedicalDroids") return Prefix + "Medical";
      if (id == Root + "SupportDroids") return Prefix + "Support";
      return Prefix + "All";
    }

    internal static bool Contract(MethodInfo method, System.Collections.Generic.IEnumerable<CodeInstruction> instructions)
    {
      if (method == null || method.DeclaringType != typeof(WResearchNode) || method.IsStatic ||
          method.ReturnType != typeof(string) || method.GetParameters().Length != 0) return false;
      var progress = AccessTools.DeclaredField(typeof(WResearchNode), "progress");
      var research = AccessTools.DeclaredField(typeof(WResearchNode), "researchable");
      if (progress?.FieldType != typeof(ResearchProgress) || progress.IsStatic ||
          research?.FieldType != typeof(Researchable) || research.IsStatic) return false;
      var season = AccessTools.DeclaredPropertyGetter(typeof(Def), nameof(Def.IsInSeason));
      var il = instructions;
      if (season == null || il.Count(x => x.Calls(season)) != 1 ||
          !il.Any(x => x.LoadsField(research))) return false;
      if (method.Name == "AllUnlocksTip")
      {
        var icons = AccessTools.DeclaredMethod(typeof(ResearchTree), nameof(ResearchTree.GetUnlockableIconsFor), new[]{typeof(Def)});
        return icons != null && icons.ReturnType == typeof(System.Collections.Generic.List<(Def,IResearchUnlockEffect)>)
            && il.Count(x => x.Calls(icons)) == 1;
      }
      if (method.Name != "UnlockButtonTip") return false;
      var check = AccessTools.DeclaredMethod(typeof(ResearchTree), nameof(ResearchTree.IsTierUnlocked),
        new[]{typeof(int), typeof(int).MakeByRefType()});
      return check != null && check.ReturnType == typeof(bool) && il.Count(x => x.Calls(check)) == 1 &&
        il.Any(x => x.LoadsField(AccessTools.DeclaredField(typeof(Researchable), nameof(Researchable.CanBeResearchedNow))));
    }

    internal static void Register()
    {
      ready = false;
      try {
        var targets = new[]{"AllUnlocksTip","UnlockButtonTip"}.Select(n =>
          AccessTools.DeclaredMethod(typeof(WResearchNode), n, Type.EmptyTypes)).ToArray();
        foreach (var method in targets)
          if (method==null || !Contract(method, PatchProcessor.GetOriginalInstructions(method))) { Warn("unsupported WResearchNode tooltip " + method?.Name); return; }
        var post = AccessTools.DeclaredMethod(typeof(DroidTips), nameof(Append));
        ready = ProcessHookLifecycle.Ensure(ref hooks, "DroidTips", "StarWarsOverhaul.DroidTips",
          targets, new[]{post,post}, new[]{false,false});
      } catch(Exception ex) { Warn(ex.GetBaseException().Message); }
    }

    static void Warn(string detail)
    {
      if (warned) return;
      warned = true;
      ProcessHookLifecycle.SafeWarn("[StarWarsOverhaul] Legacy droid tooltip unavailable: " + detail);
    }

    // Preserve native deficit, tier, prerequisite and Codex text, even when the button has no native tip.
    static void Append(ResearchProgress ___progress, Researchable ___researchable, ref string __result)
    {
      try {
        if (!ready || ProcessHookLifecycle.RestartRequired || ___progress == null ||
            ___progress.InternalUnlocked || ___progress.S == null || ___researchable?.Def == null ||
            !ReferenceEquals(___progress.Researchable, ___researchable) ||
            ___progress.Id != ___researchable.Def.Id) return;
        var key = MessageKey(___progress.Id);
        if (key == null || !___researchable.Def.IsInSeason || !DroidLegacy.Active(___progress.S)) return;
        var text = key.T() + "\n" + (Prefix + "Cost").T();
        __result = string.IsNullOrEmpty(__result) ? text : __result + "\n\n" + text;
      } catch(Exception ex) { Warn(ex.GetBaseException().Message); }
    }
  }
}
