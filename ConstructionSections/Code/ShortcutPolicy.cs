using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

namespace Game.Systems.ConstructionSections
{
  // Only the shortcut surface uses this policy. No direct reference to guest code.
  internal static class ShortcutPolicy
  {
    internal const string Owner = "jleas.stardeus.constructionsections.shortcuts";
    internal const string GuestOwner = "GuestDeckLocal.GuestResearchBuildMenu";

    internal static RendererStatus Readiness(Patches build, Patches load, MethodInfo append, bool armed)
    {
      if (Conflict(build, load, append, false, out _) != null)
        return RendererStatus.Conflict;
      if (Conflict(build, load, append, true, out _) != null)
        return RendererStatus.MissingHook;
      return armed ? RendererStatus.Ready : RendererStatus.Unavailable;
    }

    private static bool IsGuestTabs(MethodInfo method)
    {
      var type = method?.DeclaringType;
      if (type == null || type.FullName != "GuestDeck.GuestResearchBuildMenu" ||
          type.Assembly.GetName().Name != "GuestDeck.Local" || method.Name != "Tabs" ||
          !method.IsStatic || method.IsGenericMethod)
        return false;
      var stream = typeof(IEnumerable<CodeInstruction>);
      var args = method.GetParameters();
      return method.ReturnType == stream && args.Length == 1 && args[0].ParameterType == stream;
    }

    // Trust no preview-specific IL behavior. Only read the completed menu, then
    // independently intersect its entries with the tool's original unlock list.
    internal static string Conflict(Patches build, Patches load, MethodInfo append,
      bool installed, out bool guest)
    {
      guest = false;
      bool own = false;
      foreach (var entry in Members("BuildTabs", build))
      {
        var method = entry.patch.PatchMethod;
        if (!own && entry.kind == "postfix" && entry.patch.owner == Owner &&
            append != null && method == append)
        {
          own = true;
          continue;
        }
        if (!guest && entry.kind == "transpiler" && entry.patch.owner == GuestOwner &&
            IsGuestTabs(method))
        {
          guest = true;
          continue;
        }
        return Describe(entry);
      }
      foreach (var entry in Members("LoadTab", load))
        return Describe(entry);
      return installed && !own ? "BuildTabs missing Construction Sections AppendTabs postfix" : null;
    }

    private static IEnumerable<(string target, string kind, Patch patch)> Members(string target, Patches info)
    {
      if (info == null)
        yield break;
      foreach (var p in info.Prefixes)
        yield return (target, "prefix", p);
      foreach (var p in info.Postfixes)
        yield return (target, "postfix", p);
      foreach (var p in info.Transpilers)
        yield return (target, "transpiler", p);
      foreach (var p in info.Finalizers)
        yield return (target, "finalizer", p);
    }

    private static string Describe((string target, string kind, Patch patch) entry)
    {
      var m = entry.patch.PatchMethod;
      return $"unexpected or duplicate {entry.target} {entry.kind}, owner={entry.patch.owner}, " +
        $"method={m?.DeclaringType?.FullName}.{m?.Name}";
    }
  }
}

