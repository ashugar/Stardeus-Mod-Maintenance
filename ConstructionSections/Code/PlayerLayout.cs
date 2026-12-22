using System;
using System.Collections.Generic;
using System.Linq;
using Game.Utils;
using KL.Utils;

namespace Game.Systems.ConstructionSections
{
  // Only stable, encoded identities are persisted. Absent entries retain their slots.
  internal sealed class PlayerLayout
  {
    internal const string Prefix = "ConstructionSections.UI.Layout.v1.";
    internal static string Key(string tab) => Prefix + HeadingState.Encode(tab) + ".";
    private readonly List<string> order = new();
    private readonly HashSet<string> pins = new(StringComparer.Ordinal);
    private int pinnedPosition;
    internal bool Pinned(string token) => pins.Contains(token);

    internal PlayerLayout(string saved, IEnumerable<string> defaults)
    {
      var seen = new HashSet<string>(StringComparer.Ordinal);
      if (!string.IsNullOrEmpty(saved))
      {
        foreach (var entry in saved.Split(','))
        {
          if (entry.StartsWith("@", StringComparison.Ordinal) &&
             int.TryParse(entry.Substring(1), System.Globalization.NumberStyles.None,
               System.Globalization.CultureInfo.InvariantCulture, out var index))
          {
            pinnedPosition = index;
            continue;
          }
          if (entry.Length < 2 || (entry[0] != '0' && entry[0] != '1'))
            continue;
          var token = entry.Substring(1);
          try
          {
            var bytes = Convert.FromBase64String(token);
            if (bytes.Length % 2 != 0 || Convert.ToBase64String(bytes) != token || !seen.Add(token))
              continue;
          }
          catch (FormatException) { continue; }
          order.Add(token);
          if (entry[0] == '1')
            pins.Add(token);
        }
      }
      foreach (var token in defaults)
      if (seen.Add(token))
        order.Add(token);
    }

    // Old readers ignore the optional position record. Preserve the requested
    // slot while sections are unavailable and clamp only for presentation.
    internal string Save() => (pinnedPosition == 0 ? "" :
      "@" + pinnedPosition.ToString(System.Globalization.CultureInfo.InvariantCulture) + ",") +
      string.Join(",", order.Select(k => (Pinned(k) ? "1" : "0") + k));

    internal List<string> Display(ISet<string> visible, string synthetic)
    {
      var result = Visible(visible).Where(id => id != synthetic).ToList();
      if (visible.Contains(synthetic))
        result.Insert(Math.Min(result.Count, pinnedPosition), synthetic);
      return result;
    }

    internal bool CanMove(string token, int delta, ISet<string> visible, string synthetic) =>
      TryMove(token, delta, visible, synthetic, false);

    internal bool MoveRow(string token, int delta, ISet<string> visible, string synthetic) =>
      TryMove(token, delta, visible, synthetic, true);

    private bool TryMove(string token, int delta, ISet<string> visible, string synthetic, bool apply)
    {
      if (delta < -1 || delta > 1 || !visible.Contains(token))
        return false;
      if (delta == 0)
        return token != synthetic && order.Contains(token) && (!apply || Edit(token, 0, visible));
      var view = Display(visible, synthetic);
      int from = view.IndexOf(token), to = from + delta;
      if (from < 0 || to < 0 || to >= view.Count)
        return false;
      var other = view[to];
      if (token == synthetic || other == synthetic)
      {
        if (apply)
          pinnedPosition = token == synthetic ? to : from;
        return true;
      }
      return Pinned(token) == Pinned(other) && (!apply || Edit(token, delta, visible));
    }
    internal IEnumerable<string> Visible(ISet<string> present) =>
      order.Where(present.Contains).OrderByDescending(Pinned);

    internal bool Edit(string token, int delta, ISet<string> present)
    {
      int from = order.IndexOf(token);
      if (from < 0 || !present.Contains(token))
        return false;
      if (delta == 0)
      {
        if (!pins.Add(token))
          pins.Remove(token);
        return true;
      }
      if (delta != 1 && delta != -1)
        return false;
      for (int to = from + delta; to >= 0 && to < order.Count; to += delta)
      {
        var other = order[to];
        if (!present.Contains(other) || Pinned(other) != Pinned(token))
          continue;
        order[from] = other;
        order[to] = token;
        return true;
      }
      return false;
    }
  }

  internal static class LayoutActions
  {
    internal static void ResetLayout(string tab, bool all, IEnumerable<string> keys,
      Action<string> clearPrefix, Action<string> unset)
    {
      if (all)
      {
        clearPrefix(PlayerLayout.Prefix);
        clearPrefix(HeadingState.FoldPrefix);
        return;
      }
      clearPrefix(PlayerLayout.Key(tab));
      if (keys != null)
        foreach (var key in keys.Where(k => HeadingState.BelongsTo(k, tab)).ToArray())
          unset(key);
    }

    internal static void ResetCounts(Action<string> unset)
    {
      unset(HeadingState.CountsOverride);
      unset(HeadingState.CountsKey);
    }

    internal static void Arrange<T>(List<T> items, List<(int rank, int start, int length)> blocks, List<T> buffer)
    {
      if (blocks.Count < 2)
        return;
      int first = blocks[0].start;
      int next = first;
      foreach (var block in blocks)
      {
        if (block.start != next || block.length < 1 || next + block.length > items.Count)
          return;
        next += block.length;
      }
      blocks.Sort((a, b) => a.rank.CompareTo(b.rank));
      buffer.Clear();
      foreach (var block in blocks)
        for (int i = 0; i < block.length; i++)
          buffer.Add(items[block.start + i]);
      for (int i = 0; i < buffer.Count; i++)
        items[first + i] = buffer[i];
      buffer.Clear();
    }
  }

  internal static class PanelText
  {
    internal static string Get(string name, string fallback)
    {
      string key = "constructionsections.ui." + name;
      var text = key.TOrNull();
      return string.IsNullOrWhiteSpace(text) || text == key ? fallback : text.Trim();
    }

    internal static string Unique(string title, string owner, string id, ISet<string> used)
    {
      if (!used.Contains(title))
        return title;
      string Clean(string s) => s.Replace('<', '‹').Replace('>', '›').Replace('\n', ' ').Replace('\r', ' ').Trim();
      string basis = title + " (" + Clean(owner ?? id) + ")";
      string result = basis;
      for (int i = 2; used.Contains(result); i++)
        result = basis + " " + i.ToString(System.Globalization.CultureInfo.InvariantCulture);
      return result;
    }
  }
}

