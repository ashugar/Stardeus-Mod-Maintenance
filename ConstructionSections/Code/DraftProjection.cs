using System;
using System.Collections.Generic;
using System.Linq;
using Game.Data;

namespace Game.Systems.ConstructionSections
{
  // A disposable view of the draft, never the registered or saved layout.
  internal static class DraftProjection
  {
    internal sealed class Row
    {
      internal string Token, Title, GroupId;
      internal bool PinnedHeading, Closed, Count, Hidden;
      internal int Unavailable, Assigned;
      internal List<Item> Items = new();
    }
    internal sealed class Item
    {
      internal Def Def;
      internal int Variants;
      internal string Id, GroupId;
    }
    internal static float Follow(float current, float limit, float height, float top, float span)
    {
      float target = top < current || span >= height ? top : Math.Max(current, top + span - height);
      return Math.Max(0, Math.Min(limit, target));
    }

    internal static bool Same(Row a, Row b)
    {
      if (a.Token != b.Token || a.Title != b.Title || a.GroupId != b.GroupId || a.PinnedHeading != b.PinnedHeading ||
        a.Closed != b.Closed || a.Count != b.Count || a.Hidden != b.Hidden || a.Unavailable != b.Unavailable ||
        a.Assigned != b.Assigned || a.Items.Count != b.Items.Count)
        return false;
      for (int i = 0; i < a.Items.Count; i++)
      {
        var x = a.Items[i];
        var y = b.Items[i];
        if (!ReferenceEquals(x.Def, y.Def) || x.Id != y.Id || x.Variants != y.Variants || x.GroupId != y.GroupId)
          return false;
      }
      return true;
    }

    internal static string Key(PersonalLayouts.Page page) => page == null ? null :
      new ShortcutTab(page.Id, null, PersonalLayouts.Owner, page.Name).Key;

    internal static List<Row> Build(PersonalLayouts.Page page, List<Def> eligible,
      Func<string, string> read, Func<string, bool, bool> readBool)
    {
      if (page == null || page.Groups.Count == 0)
        return new List<Row>();
      var tab = Key(page);
      var defs = eligible.Where(d => d != null && !string.IsNullOrEmpty(d.Id))
        .GroupBy(d => d.Id, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
      var sources = new Dictionary<string, Row>(StringComparer.Ordinal);
      var catalog = new Dictionary<string, string[]>(StringComparer.Ordinal);
      var tiles = new Dictionary<(string, string), Item>();
      var tokens = new List<string>();
      Row Create(string identity, string title, string group)
      {
        var state = new HeadingState(tab, identity, title, 0, new HeadingOptions(), readBool);
        return new Row { Token = state.Token, Title = title, GroupId = group, Closed = state.Closed, Count = state.Count };
      }
      foreach (var group in page.Groups)
      {
        var section = new SectionApi.Section { Owner = PersonalLayouts.Owner, Id = group.Id, Fallback = group.Name };
        SectionApi.SetSort(section, IconSort.DefinitionOrder, group.Ids);
        var available = group.Ids.Where(defs.ContainsKey).Select(id => defs[id]).ToList();
        var row = Create(HeadingState.Identity(null, section), group.Name, group.Id);
        row.Assigned = group.Ids.Count;
        row.Unavailable = row.Assigned - available.Count;
        var ids = new List<string>();
        foreach (var entry in SectionApi.Ordered(section, available, true))
        {
          var id = Palette.Identity(entry.Def?.Id, entry.Group ?? entry.Def?.BuildGroup);
          ids.Add(id);
          tiles.Add((row.Token, id), new Item
          {
            Id = id,
            GroupId = group.Id,
            Def = entry.Def ?? entry.Members[0],
            Variants = entry.Members?.Count ?? 1
          });
        }
        tokens.Add(row.Token);
        catalog.Add(row.Token, ids.ToArray());
        sources.Add(row.Token, row);
      }
      var contents = new Organization(read(Organization.Key(tab)), catalog);
      var layout = new PlayerLayout(read(PlayerLayout.Key(tab)), tokens);
      foreach (var token in tokens)
      {
        var row = sources[token];
        row.Hidden = contents.Sections.Hidden(token);
        row.PinnedHeading = layout.Pinned(token);
        var alias = contents.Sections.Alias(token);
        if (alias != null && alias != row.Title)
          row.Title = alias + " · " + row.Title;
        foreach (var id in contents.Ordinary(token))
          row.Items.Add(tiles[(token, id)]);
      }
      var pins = Create("internal:ConstructionSections.Pinned.v1", PanelText.Get("pinHeading", "Pinned"), null);
      foreach (var pin in contents.Pins())
      {
        var item = tiles[pin];
        item.Id = pin.section + ":" + pin.id;
        pins.Items.Add(item);
      }
      var present = new HashSet<string>(tokens, StringComparer.Ordinal);
      var result = layout.Visible(present).Select(token => sources[token]).ToList();
      if (pins.Items.Count > 0)
      {
        // Place relative to visible rows only, so draft placeholders cannot
        // change the saved heading slot when Apply removes those placeholders.
        present.RemoveWhere(token => sources[token].Items.Count == 0);
        present.Add(pins.Token);
        var rank = layout.Display(present, pins.Token).IndexOf(pins.Token);
        int slot = 0;
        while (slot < result.Count && rank > 0)
          if (result[slot++].Items.Count > 0)
            rank--;
        result.Insert(slot, pins);
      }
      return result;
    }
  }
}
