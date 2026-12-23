using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Game.Systems.ConstructionSections
{
  internal enum TabIconMode { Automatic, Compact, Stacked }

  internal sealed class TabPreferences
  {
    internal const string LegacyKey = "ConstructionSections.UI.Tabs.v1";
    internal const string Key = "ConstructionSections.UI.Tabs.v2";
    private readonly List<string> pinOrder = new();
    private static readonly UTF8Encoding Codec = new UTF8Encoding(false, true);
    private readonly List<string> defaults;
    private readonly HashSet<string> available;
    private readonly List<string> order = new();
    private readonly HashSet<string> pins = new(StringComparer.Ordinal);
    private readonly HashSet<string> hidden = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> names = new(StringComparer.Ordinal);
    private bool manual;
    internal TabIconMode IconMode { get; private set; }
    internal void CycleIcons() => IconMode = IconMode switch
    {
      TabIconMode.Automatic => TabIconMode.Compact,
      TabIconMode.Compact => TabIconMode.Stacked,
      _ => TabIconMode.Automatic
    };
    // A missing provider may leave only hidden tabs. Reveal one for this view only.
    private string fallback;

    internal IEnumerable<string> Order => pinOrder.Where(id => available.Contains(id) && Pinned(id))
      .Concat(order.Where(id => available.Contains(id) && !Pinned(id)));
    internal bool Hidden(string id) => id != fallback && hidden.Contains(id);
    internal bool Pinned(string id) => pins.Contains(id);
    internal string Alias(string id) => id != null && names.TryGetValue(id, out var text) ? text : null;
    private static string Encode(string text) => Convert.ToBase64String(Codec.GetBytes(text));
    private static string Decode(string text) => Codec.GetString(Convert.FromBase64String(text));

    private readonly bool allowEmpty;
    internal TabPreferences(string saved, IEnumerable<string> available, bool allowEmpty = false)
    {
      this.allowEmpty = allowEmpty;
      defaults = available.Where(x => !string.IsNullOrEmpty(x)).Distinct(StringComparer.Ordinal).ToList();
      this.available = new HashSet<string>(defaults, StringComparer.Ordinal);
      var seen = new HashSet<string>(StringComparer.Ordinal);
      // A legacy value has no separate pinned sequence. Seed from its last observable order.
      var sections = (saved ?? "").Split('|');
      saved = sections[0];
      // D follows native ordering, M remembers user order including absent mods.
      if (!string.IsNullOrEmpty(saved) && (saved[0] == 'M' || saved[0] == 'D'))
      {
        manual = saved[0] == 'M';
        // Older readers use the first character and skip the rest of the
        // order header. Leave their pin sequence and encoded entries intact.
        if (saved.Length == 2 || (saved.Length > 2 && saved[2] == ','))
          IconMode = saved[1] switch
          {
            'C' => TabIconMode.Compact,
            'S' => TabIconMode.Stacked,
            _ => TabIconMode.Automatic
          };
        foreach (var entry in saved.Split(',').Skip(1))
        {
          var parts = entry.Split('.');
          if (parts.Length != 3 || parts[0].Length != 1 || parts[0][0] < '0' || parts[0][0] > '3')
            continue;
          try
          {
            var id = Decode(parts[1]);
            var name = Decode(parts[2]);
            if (id.Length == 0 || !Valid(name) || !seen.Add(id))
              continue;
            if (manual || !this.available.Contains(id))
              order.Add(id);
            int flags = parts[0][0] - '0';
            if ((flags & 1) != 0)
              pins.Add(id);
            if ((flags & 2) != 0)
              hidden.Add(id);
            if (name.Length > 0)
              names[id] = name;
          }
          catch (FormatException) { }
          catch (DecoderFallbackException) { }
        }
      }
      foreach (var id in defaults)
      if (!manual || seen.Add(id))
        order.Add(id);
      var remembered = new HashSet<string>(StringComparer.Ordinal);
      if (sections.Length == 2)
        foreach (var encoded in sections[1].Split(','))
        {
          try
          {
            var id = Decode(encoded);
            if (id.Length > 0 && remembered.Add(id))
              pinOrder.Add(id);
          }
          catch (FormatException) { }
          catch (DecoderFallbackException) { }
        }
      if (pinOrder.Count > 0 || pins.Count > 0)
        foreach (var id in order)
        if (remembered.Add(id))
          pinOrder.Add(id);
      if (!allowEmpty && defaults.Count > 0 && defaults.All(Hidden))
        fallback = Order.First();
    }

    internal string Save()
    {
      var text = new StringBuilder(manual ? "M" : "D");
      if (IconMode != TabIconMode.Automatic)
        text.Append(IconMode == TabIconMode.Stacked ? 'S' : 'C');
      foreach (var id in order)
      {
        int flags = (Pinned(id) ? 1 : 0) + (hidden.Contains(id) ? 2 : 0);
        var alias = Alias(id);
        if (!manual && flags == 0 && alias == null)
          continue;
        text.Append(',').Append(flags).Append('.').Append(Encode(id)).Append('.').Append(Encode(alias ?? ""));
      }
      if (pinOrder.Count > 0)
        text.Append('|').Append(string.Join(",", pinOrder.Select(Encode)));
      return text.ToString();
    }

    private static bool Valid(string name)
    {
      if (name.Length > 48 || name.Any(c => char.IsControl(c) || c == '<' || c == '>' ||
         c == '\u2028' || c == '\u2029' || (c >= '\u202a' && c <= '\u202e') || (c >= '\u2066' && c <= '\u2069')))
        return false;
      try
      {
        Codec.GetByteCount(name);
        return true;
      }
      catch (EncoderFallbackException) { return false; }
    }
    internal bool Rename(string id, string name)
    {
      if (!available.Contains(id) || name == null || !Valid(name))
        return false;
      name = name.Trim();
      if (name.Length == 0)
        return names.Remove(id);
      if (Alias(id) == name)
        return false;
      names[id] = name;
      return true;
    }
    internal bool TogglePin(string id)
    {
      if (!available.Contains(id))
        return false;
      if (pinOrder.Count == 0)
        pinOrder.AddRange(order);
      if (!pins.Add(id))
        pins.Remove(id);
      return true;
    }
    internal void ShowAvailable()
    {
      hidden.ExceptWith(available);
      fallback = null;
    }
    internal bool ToggleHidden(string id)
    {
      if (!available.Contains(id))
        return false;
      if (id == fallback)
        return false;
      if (hidden.Remove(id))
      {
        fallback = null;
        return true;
      }
      return (allowEmpty || defaults.Any(k => k != id && !Hidden(k))) && hidden.Add(id);
    }
    internal bool Move(string id, int delta)
    {
      if (!available.Contains(id) || (delta != 1 && delta != -1))
        return false;
      bool pinned = Pinned(id);
      var sequence = pinned ? pinOrder : order;
      int from = sequence.IndexOf(id);
      for (int to = from + delta; to >= 0 && to < sequence.Count; to += delta)
      {
        var other = sequence[to];
        if (!available.Contains(other) || Pinned(other) != Pinned(id))
          continue;
        sequence[from] = other;
        sequence[to] = id;
        if (!pinned)
          manual = true;
        return true;
      }
      return false;
    }
    // Sort only eligible slots within each lane. Keep missing IDs and the
    // ordinary positions of pinned items for later restoration.
    internal void SortItems(Func<string, string> key)
    {
      void SortLane(List<string> sequence, bool pinned)
      {
        bool Match(string id) => available.Contains(id) && Pinned(id) == pinned;
        var sorted = sequence.Where(Match).OrderBy(key, StringComparer.CurrentCultureIgnoreCase).ToList();
        int at = 0;
        for (int i = 0; i < sequence.Count; i++)
        if (Match(sequence[i]))
          sequence[i] = sorted[at++];
      }
      SortLane(order, false);
      SortLane(pinOrder, true);
      manual = true;
    }

    internal void Reset(string id)
    {
      if (!available.Contains(id))
        return;
      names.Remove(id);
      hidden.Remove(id);
      fallback = null;
      pins.Remove(id);
      ResetPosition(order, id);
      if (pinOrder.Count > 0)
        ResetPosition(pinOrder, id);
      if (order.SequenceEqual(defaults))
        manual = false;
    }
    private void ResetPosition(List<string> sequence, string id)
    {
      int goal = defaults.IndexOf(id);
      var active = sequence.Where(available.Contains).ToList();
      active.Remove(id);
      active.Insert(goal, id);
      int next = 0;
      for (int i = 0; i < sequence.Count; i++)
      if (available.Contains(sequence[i]))
        sequence[i] = active[next++];
    }
    internal void ResetAll()
    {
      IconMode = TabIconMode.Automatic;
      names.Clear();
      pins.Clear();
      pinOrder.Clear();
      hidden.Clear();
      fallback = null;
      order.Clear();
      order.AddRange(defaults);
      manual = false;
    }
  }
}
