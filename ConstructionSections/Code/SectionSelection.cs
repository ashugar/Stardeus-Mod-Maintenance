using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Systems.ConstructionSections
{
  // The selection belongs to one open panel. Only property overrides are persisted.
  internal sealed class SectionSelection
  {
    private readonly HashSet<string> keys = new(StringComparer.Ordinal);
    internal int Count => keys.Count;
    internal bool Includes(string row) => keys.Contains(row);
    internal void Toggle(string row)
    {
      if (!keys.Add(row))
        keys.Remove(row);
    }
    internal void Clear() => keys.Clear();
    internal void All(IEnumerable<string> rows)
    {
      Clear();
      keys.UnionWith(rows);
    }
    internal static bool Mixed(IEnumerable<string> values) => values.Distinct(StringComparer.Ordinal).Skip(1).Any();
    // Only fill an empty selection. Explicit subsets always take precedence.
    internal void SelectIfMixed(IEnumerable<(string Key, string Color)> visible)
    {
      if (Count != 0) return;
      var values = visible.ToArray();
      if (Mixed(values.Select(item => item.Color)))
        All(values.Select(item => item.Key));
    }

    internal const string Starter = "8055C6FF";

    // Dashes are presentation only. Never parse them as a color or store them.
    internal static string CommonDigits(IEnumerable<string> colors)
    {
      char[] common = null;
      foreach (string value in colors)
      {
        if (value == null) return "————————";
        if (common == null) common = value.ToCharArray();
        for (int i = 0; i < 8; i++)
          if (common[i] != value[i]) common[i] = '—';
      }
      return common == null ? "————————" : new string(common);
    }

    // Start from each effective color to preserve all untouched channels.
    internal void Transform(ColorDraft draft, string field,
      IEnumerable<(string Key, string Color)> visible, Func<string, string> change)
    {
      if (!Palette.Allowed(field, false)) throw new ArgumentException(nameof(field));
      foreach (var item in visible)
        if (Includes(item.Key))
          draft.Put(item.Key + field + ".", change(item.Color ?? Starter));
    }

    internal void Edit(ColorDraft draft, string field, string value)
    {
      if (!Palette.Allowed(field, false))
        throw new ArgumentException(nameof(field));
      foreach (string row in keys)
        draft.Put(row + field + ".", value);
    }
  }
}
