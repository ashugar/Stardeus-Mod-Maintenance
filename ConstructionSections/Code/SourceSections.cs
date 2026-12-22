using System;
using System.Collections.Generic;
using System.Linq;
using Game.Data;
using Game.Systems.UIUX;
using Game.Tools;
using Game.Utils;
using KL.Utils;

namespace Game.Systems.ConstructionSections
{
  internal static class SourceSections
  {
    // Native IDs, independent of translation or which items are researched.
    static readonly HashSet<string> tabs = new HashSet<string>(StringComparer.Ordinal) {
      "Floors","Walls","Doors","Lights","Energy","Production","Computing","Facilities",
      "Food","Furniture","Entertainment","SpaceTravel","Security","Atmosphere","Decorations","Special","Structure"
    };

    internal static bool ReservedTitle(string title) => tabs.Contains(title, StringComparer.OrdinalIgnoreCase);
    internal static bool SupportsTab(string tab) => tabs.Contains(tab);
    internal static bool Native(string tab, IReadOnlyList<Def> defs) =>
      SupportsTab(tab) && defs.Count > 0 && defs.All(d => d != null && ToolPlaceTiles.MenuTabOf(d) == tab);

    static string Owner(Def d)
    {
      if (d.IsCoreMod)
        return "Core";
      if (!string.IsNullOrWhiteSpace(d.ModId) && The.ModLoader.ModInfos.TryGetValue(d.ModId, out var info)
          && !string.IsNullOrWhiteSpace(info?.Name))
        return info.Name.Replace("<", "‹").Replace(">", "›").Replace('\n', ' ').Replace('\r', ' ').Trim();
      return null;
    }

    private static int SourceRank(string source)
    {
      // Core comes first, followed by named mods and finally mixed or unknown groups.
      if (source == null)
        return 2;
      return source.Length == 0 ? 0 : 1;
    }

    static string Source(BuildMenuGroups.Entry entry)
    {
      var first = entry.Group == null ? entry.Def : entry.Members[0];
      if (entry.Group != null && entry.Members.Any(d => d.ModId != first.ModId || d.IsCoreMod != first.IsCoreMod))
        return null;
      if (first.IsCoreMod)
        return string.Empty;
      return Owner(first) == null ? null : first.ModId;
    }

    internal static IEnumerable<(string Title, List<BuildMenuGroups.Entry> Items, string Identity, HeadingOptions Display)> Sections(GameState state, List<Def> defs, ShortcutTab shortcut = null)
    {
      // Resolve explicit claims before Core collapses variants. Otherwise a
      // shared icon could pull a claimed item into an unrelated section.
      var buckets = defs.ToLookup(shortcut == null ? SectionApi.Resolver(state) : shortcut.SectionFor);
      var regular = BuildMenuGroups.Collapse(buckets[null].ToList());
      foreach (var group in regular.GroupBy(Source).OrderBy(g => SourceRank(g.Key))
                                  .ThenBy(g => g.Key, StringComparer.OrdinalIgnoreCase))
      {
        var first = group.First();
        yield return (group.Key == null ? "group.other".TOrNull() ?? "Other" :
          Owner(first.Group == null ? first.Def : first.Members[0]), group.ToList(),
          HeadingState.Identity(group.Key, null), new HeadingOptions());
      }
      // Shared tabs interleave contributors by section order. Manifest owner
      // and stable section ID break ties independently of localization.
      var registered = buckets
        .Where(g => g.Key != null)
        .OrderBy(g => shortcut?.Shared == true ? string.Empty : g.Key.Owner, StringComparer.Ordinal)
        .ThenBy(g => g.Key.Order)
        .ThenBy(g => g.Key.ManifestOwner ?? g.Key.Owner, StringComparer.Ordinal)
        .ThenBy(g => g.Key.Id, StringComparer.Ordinal);

      // Mixed author sources may arrive in either order. Never let an ambiguous
      // parent suppress a valid leaf or borrow another declaration's defaults.
      HashSet<string> conflicts = null;
      if (buckets.Any(g => g.Key?.Display.Parent != null))
        conflicts = ParentConflicts(buckets.Where(g => g.Key != null).Select(g => g.Key));

      foreach (var group in registered)
      {
        var display = group.Key.Display;
        if (display.Parent != null && conflicts.Contains(display.Parent.Identity))
          display = display.WithoutParent();
        yield return (group.Key.Title, SectionApi.Ordered(group.Key, group.ToList(), shortcut != null),
          HeadingState.Identity(null, group.Key), display);
      }
    }

    internal static HashSet<string> ParentConflicts(IEnumerable<SectionApi.Section> sections)
    {
      var leaves = new HashSet<string>(StringComparer.Ordinal);
      var parents = new Dictionary<string, ParentHeading>(StringComparer.Ordinal);
      var conflicts = new HashSet<string>(StringComparer.Ordinal);
      foreach (var section in sections)
      {
        leaves.Add("parent" + HeadingState.Identity(null, section));
        var group = section.Display.Parent;
        if (group == null)
          continue;
        if (parents.TryGetValue(group.Identity, out var prior) && !prior.Matches(group))
          conflicts.Add(group.Identity);
        parents[group.Identity] = group;
      }
      conflicts.UnionWith(parents.Keys.Where(leaves.Contains));
      return conflicts;
    }
  }
}

