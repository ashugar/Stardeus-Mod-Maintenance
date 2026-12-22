using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Systems.ConstructionSections
{
  // One global preference per tab. Tokens and encoded values cannot contain ; or ~.
  internal sealed class Organization
  {
    internal static string Key(string tab) => "ConstructionSections.UI.Contents.v1." + HeadingState.Encode(tab) + ".";
    internal readonly TabPreferences Sections;
    private readonly Dictionary<string, string> stored = new();
    private readonly Dictionary<string, TabPreferences> models = new();
    private readonly Dictionary<string, string[]> catalog;

    private readonly List<(string section, string id)> sequence = new();
    private static readonly System.Text.UTF8Encoding Utf8 = new(false, true);

    internal Organization(string saved, Dictionary<string, string[]> catalog)
    {
      this.catalog = catalog;
      var parts = (saved ?? "").Split(';');
      Sections = new TabPreferences(parts[0], catalog.Keys, true);
      var seen = new HashSet<(string, string)>();
      foreach (var entry in parts.Skip(1))
      {
        var pair = entry.Split('~');
        // Legacy readers ignore three-part records. Never project a stored key
        // unless the current catalog still contains it AND its pin is enabled.
        if (pair.Length == 3 && pair[0] == "!" && pair[1].Length > 0 && pair[2].Length > 0)
        {
          try
          {
            var token = Convert.FromBase64String(pair[1]);
            if (Convert.ToBase64String(token) != pair[1])
              continue;
            var id = Utf8.GetString(Convert.FromBase64String(pair[2]));
            if (seen.Add((pair[1], id)))
              sequence.Add((pair[1], id));
          }
          catch (FormatException) { }
          catch (System.Text.DecoderFallbackException) { }
          continue;
        }
        if (pair.Length == 2 && pair[0].Length > 0 && pair[1].Length > 0 &&
           (pair[1][0] == 'D' || pair[1][0] == 'M') &&
           entry.All(c => c < 128 && (char.IsLetterOrDigit(c) || "~+/.=,|".IndexOf(c) >= 0)))
          stored[pair[0]] = pair[1];
      }
    }

    internal TabPreferences Items(string section)
    {
      if (!models.TryGetValue(section, out var model))
      {
        stored.TryGetValue(section, out var raw);
        models[section] = model = new TabPreferences(raw, catalog[section], true);
      }
      return model;
    }

    internal IEnumerable<string> Visible(string section)
    {
      if (Sections.Hidden(section))
        return Array.Empty<string>();
      var model = Items(section);
      return model.Order.Where(id => !model.Hidden(id));
    }

    private void SeedPins()
    {
      var seen = new HashSet<(string, string)>(sequence);
      foreach (var section in catalog.Keys)
      {
        var model = Items(section);
        foreach (var id in model.Order)
          if (model.Pinned(id) && seen.Add((section, id)))
            sequence.Add((section, id));
      }
    }

    internal IEnumerable<(string section, string id)> Pins()
    {
      SeedPins();
      var active = new HashSet<(string, string)>();
      foreach (var section in catalog.Keys)
        foreach (var id in Visible(section))
          if (Items(section).Pinned(id))
            active.Add((section, id));
      return sequence.Where(active.Contains).ToArray();
    }

    internal IEnumerable<string> Ordinary(string section) =>
      Visible(section).Where(id => !Items(section).Pinned(id));

    internal bool MoveItem(string section, string id, int delta)
    {
      if (delta != 1 && delta != -1 || !catalog.ContainsKey(section))
        return false;
      var model = Items(section);
      if (!model.Pinned(id))
        return model.Move(id, delta);
      var visible = Pins().ToList();
      int from = visible.IndexOf((section, id)), to = from + delta;
      if (from < 0 || to < 0 || to >= visible.Count)
        return false;
      int a = sequence.IndexOf(visible[from]), b = sequence.IndexOf(visible[to]);
      sequence[a] = visible[to];
      sequence[b] = visible[from];
      return true;
    }

    internal void SortSection(string section, Func<string, string> key)
    {
      SeedPins();
      var model = Items(section);
      model.SortItems(key);
      var sorted = model.Order.Where(model.Pinned).ToList();
      var eligible = new HashSet<string>(sorted);
      int at = 0;
      for (int i = 0; i < sequence.Count; i++)
        if (sequence[i].section == section && eligible.Contains(sequence[i].id))
          sequence[i] = (section, sorted[at++]);
    }

    internal string Summary()
    {
      int hidden = 0, renamed = 0;
      foreach (var section in catalog.Keys)
      {
        if (Sections.Hidden(section))
          hidden++;
        if (Sections.Alias(section) != null)
          renamed++;
        var model = Items(section);
        hidden += model.Order.Count(model.Hidden);
      }
      return $"Sections: {catalog.Count} | Pinned: {Pins().Count()} | Hidden: {hidden} | Renamed: {renamed}";
    }

    internal void Batch(string section, IEnumerable<string> ids, bool pin, bool value)
    {
      var model = Items(section);
      foreach (var id in ids.Distinct().ToArray())
        if (pin)
        {
          if (model.Pinned(id) != value)
            model.TogglePin(id);
        }
        else if (model.Hidden(id) != value)
          model.ToggleHidden(id);
    }

    internal void Reset(string section)
    {
      Sections.Reset(section);
      Items(section).ResetAll();
      sequence.RemoveAll(x => x.section == section);
    }

    internal string Save()
    {
      SeedPins();
      foreach (var pair in models)
      {
        var value = pair.Value.Save();
        if (value == "D")
          stored.Remove(pair.Key);
        else
          stored[pair.Key] = value;
      }
      return Sections.Save() + string.Concat(stored.OrderBy(p => p.Key, StringComparer.Ordinal)
        .Select(p => ";" + p.Key + "~" + p.Value)) +
        string.Concat(sequence.Select(x => ";!~" + x.section + "~" + Convert.ToBase64String(Utf8.GetBytes(x.id))));
    }
  }
}
