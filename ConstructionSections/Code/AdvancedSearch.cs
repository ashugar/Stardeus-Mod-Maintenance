using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Game.Data;
using Game.Systems.UIUX;
using Game.Tools;
using Game.Utils;
using HarmonyLib;
using KL.Utils;

namespace Game.Systems.ConstructionSections
{
  public sealed partial class BuildMenuSectionsSys
  {
    private const string SearchOwner = HarmonyId + ".search";
    private static object searchDeclaration;
    private static MethodInfo filteredTarget, submitTarget, submitPrefix;
    private static FieldInfo searchCategories, searchButtons;

    private static void EnableSearch(BuildBinding owner)
    {
      try
      {
        var type = typeof(BuildMenuWidget);
        if (!SearchGuard.Check(type, typeof(Def)))
          throw new InvalidOperationException("Core filter, submit or grouping contract changed");
        filteredTarget = AccessTools.DeclaredMethod(type, "LoadFiltered", Type.EmptyTypes);
        submitTarget = RequireMethod(type, "SubmitFilter", typeof(string));
        submitPrefix = AccessTools.DeclaredMethod(typeof(BuildMenuSectionsSys), nameof(SubmitSearch));
        searchCategories = RequireField(type, "cats", typeof(Dictionary<string, List<Def>>));
        searchButtons = RequireField(type, "spawnedTabs", typeof(Dictionary<string, WTabButton>));
        if (!SearchHooks(false))
          throw new InvalidOperationException("another patch changes filtering or submit");
        owner.AdvancedSearch = ProcessHookLifecycle.Ensure(ref searchDeclaration, "AdvancedSearch", SearchOwner,
          new MethodBase[] { submitTarget }, new[] { submitPrefix }, new[] { true }) && SearchHooks(true);
        if (!owner.AdvancedSearch)
          Report("Advanced search unavailable: submit hook not verified.", true);
      }
      catch (Exception ex) { ReportFailure("Advanced search unavailable", ex); }
    }

    private static bool SearchHooks(bool required)
    {
      var filtered = Harmony.GetPatchInfo(filteredTarget);
      if (filtered != null && filtered.Owners.Any())
        return false;
      var patches = Harmony.GetPatchInfo(submitTarget);
      if (patches == null)
        return !required;
      if (patches.Postfixes.Any() || patches.Transpilers.Any() || patches.Finalizers.Any())
        return false;
      return patches.Prefixes.Count == 0 ? !required : patches.Prefixes.Count == 1 &&
        patches.Prefixes[0].owner == SearchOwner && patches.Prefixes[0].PatchMethod == submitPrefix;
    }

    private static bool SearchReady(BuildBinding owner, GameState state)
    {
      if (!owner.AdvancedSearch || !owner.World.Matches(state))
        return false;
      if (SearchHooks(true) && Status(state) == RendererStatus.Ready)
        return true;
      Report("Search hook ownership changed. Using native search.", true);
      return false;
    }

    // Core independently selects the first name match on submit. Never let that
    // selection substitute an unrelated group member for an advanced result.
    private static bool SubmitSearch(BuildMenuWidget __instance, string __0)
    {
      try
      {
        if (SearchQuery.Parse(__0) == null)
          return true;
        var tool = buildToolField.GetValue(__instance) as ToolPlaceTiles;
        var state = tool == null ? null : toolStateField.GetValue(tool) as GameState;
        return state == null || !bindings.TryGetValue(state, out var owner) || !SearchReady(owner, state);
      }
      catch (Exception error) { ReportFailure("Search submit fallback", error); return true; }
    }

    private static IEnumerable<string> SearchMaterials(Def def)
    {
      var cost = def.ConstructedMats;
      if (cost == null)
        yield break;
      foreach (var mat in cost)
      {
        yield return mat.TypeId;
        if (mat.Type == null)
          continue;
        yield return mat.Type.Id;
        yield return mat.Type.Def?.Id;
        yield return mat.Type.Def?.NameT;
      }
    }

    private static void FilterSearch(BuildMenuWidget menu, BuildBinding owner, GameState state,
      string raw, ref IReadOnlyList<Def> result)
    {
      try
      {
        var query = SearchQuery.Parse(raw);
        if (query == null || !SearchReady(owner, state))
          return;
        var tool = (ToolPlaceTiles)buildToolField.GetValue(menu);
        var categories = (Dictionary<string, List<Def>>)searchCategories.GetValue(menu);
        var buttons = (Dictionary<string, WTabButton>)searchButtons.GetValue(menu);
        var unlocked = ShortcutTab.Eligible(tool.UnlockedParams, The.Defs.TryGet);
        var titles = new Dictionary<string, string>(StringComparer.Ordinal);
        TabPager pager = null;
        owner.Pager?.TryGetTarget(out pager);
        foreach (var pair in buttons)
          if (pair.Value != null)
            titles[pair.Key] = pager != null ? pager.OriginalTitle(pair.Key) : pair.Value.Text?.text ?? pair.Key;
        var text = query.Text.Length == 0 ? "" : Strings.ToSearchString(query.Text);
        var tabs = query.NeedsContext ? SectionApi.Tabs(state).Concat(owner.PersonalTabs) : Enumerable.Empty<ShortcutTab>();
        var matches = SearchCatalog.Find(query, state, categories, unlocked, titles, tabs,
          key => The.Prefs.GetStringAutoHash(key, null),
          def => text.Length == 0 || (def.SearchNameT?.Contains(text) ?? false), SearchMaterials);
        // Only the current invocation gets this list. Core still owns grouping,
        // pooled callbacks, developer tools, selection, scroll and sizing.
        result = matches;
        Report("Advanced search supplied a filtered list to Core. Select a result to build.");
      }
      catch (Exception error) { ReportFailure("Advanced search fallback", error); }
    }
  }
}
