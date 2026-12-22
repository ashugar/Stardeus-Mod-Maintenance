using System;
using System.Collections.Generic;
using System.Linq;
using Game.Data;
using Game.Systems.UIUX;
using Game.Tools;
using Game.Utils;

namespace Game.Systems.ConstructionSections
{
  // Per-query snapshots only. Filter occurrences before deduplicating across tabs.
  internal static class SearchCatalog
  {
    private static string Item(BuildMenuGroups.Entry entry) =>
      Palette.Identity(entry.Def?.Id, entry.Group ?? entry.Def?.BuildGroup);

    internal static List<Def> Find(SearchQuery query, GameState state,
      Dictionary<string, List<Def>> categories, Dictionary<string, Def> unlocked,
      Dictionary<string, string> titles, IEnumerable<ShortcutTab> shortcuts, Func<string, string> read,
      Func<Def, bool> nameMatches, Func<Def, IEnumerable<string>> materials)
    {
      var candidates = new List<Def>();
      var seen = new HashSet<string>(StringComparer.Ordinal);
      var native = new Dictionary<string, List<Def>>(StringComparer.Ordinal);
      foreach (var pair in categories)
      {
        if (string.IsNullOrWhiteSpace(pair.Key) || pair.Value == null || !titles.ContainsKey(pair.Key))
          continue;
        var accepted = new List<Def>();
        foreach (var def in pair.Value)
        {
          if (def == null || string.IsNullOrEmpty(def.Id) || ToolPlaceTiles.MenuTabOf(def) != pair.Key ||
            !unlocked.TryGetValue(def.Id, out var actual) || !ReferenceEquals(def, actual) || !seen.Add(def.Id))
            continue;
          accepted.Add(def);
          if (!nameMatches(def))
            continue;
          string owner = def.IsCoreMod ? "Core" : def.ModId;
          string label = null;
          if (!string.IsNullOrEmpty(owner) && The.ModLoader?.ModInfos != null &&
             The.ModLoader.ModInfos.TryGetValue(owner, out var info))
            label = info?.Name;
          if (query.MatchDefinition(def.Id, owner, label, query.NeedsMaterial ? materials(def) : null))
            candidates.Add(def);
        }
        if (accepted.Count > 0)
          native.Add(pair.Key, accepted);
      }
      if (!query.NeedsContext || candidates.Count == 0)
        return candidates;

      var prefs = new TabPreferences(read(TabPreferences.Key) ?? read(TabPreferences.LegacyKey), titles.Keys);
      var matched = new HashSet<string>(StringComparer.Ordinal);
      void Inspect(string key, List<Def> choices, ShortcutTab shortcut)
      {
        if (choices.Count == 0)
          return;
        string publicId = shortcut == null ? key : shortcut.Owner == PersonalLayouts.Owner ? null : shortcut.Id;
        var labels = new[]{publicId,shortcut!=null && titles[key]==key ? null : titles[key],
          prefs.Alias(key),shortcut?.Title,shortcut==null ? null : SectionApi.TabLabel(shortcut)};
        if (!query.MatchTab(labels))
          return;
        // An external native category can be searchable without CS controlling its layout.
        if (shortcut == null && !SourceSections.SupportsTab(key))
        {
          if (query.MatchContext(labels, Array.Empty<string>(), false, prefs.Hidden(key)))
            foreach (var def in choices)
              matched.Add(def.Id);
          return;
        }
        var groups = SourceSections.Sections(state, choices, shortcut).ToList();
        var catalog = new Dictionary<string, string[]>(StringComparer.Ordinal);
        foreach (var group in groups)
          catalog.Add(HeadingState.Encode(group.Identity), group.Items.Select(Item).ToArray());
        var layout = new Organization(read(Organization.Key(key)), catalog);
        foreach (var group in groups)
        {
          var token = HeadingState.Encode(group.Identity);
          var items = layout.Items(token);
          bool hidden = prefs.Hidden(key) || layout.Sections.Hidden(token);
          var headings = new[] { group.Title, layout.Sections.Alias(token), null, null, group.Display.Parent?.Title };
          foreach (var entry in group.Items)
          {
            string id = Item(entry);
            bool pin = items.Pinned(id);
            headings[2] = pin ? "Pinned" : null;
            headings[3] = pin ? PanelText.Get("pinHeading", "Pinned") : null;
            if (!query.MatchContext(labels, headings, pin, hidden || items.Hidden(id)))
              continue;
            if (entry.Group == null)
              matched.Add(entry.Def.Id);
            else
            foreach (var member in entry.Members)
              matched.Add(member.Id);
          }
        }
      }
      foreach (var pair in native)
        Inspect(pair.Key, pair.Value, null);
      foreach (var tab in shortcuts)
        if (titles.ContainsKey(tab.Key) && !native.ContainsKey(tab.Key))
          Inspect(tab.Key, tab.Visible(native, native.ContainsKey, unlocked), tab);
      return candidates.Where(d => matched.Contains(d.Id)).ToList();
    }
  }
}
