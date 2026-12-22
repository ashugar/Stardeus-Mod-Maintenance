using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Game.Data;
using Newtonsoft.Json.Linq;

namespace Game.Systems.ConstructionSections
{
  internal static class Palette
  {
    internal const string Root = "ConstructionSections.UI.Colors.v1.";
    internal const string ModeKey = Root + "Contrast.";
    internal const string Global = Root + "Bar.";
    internal static readonly string[] Tabs = { "Tab", "TabText", "Selected", "SelectedText" };
    internal static readonly string[] Rows = { "Heading", "Text", "Count", "Content", "Pinned" };
    internal static readonly string[] Tiles = { "Button", "Border", "Name" };
    internal static readonly string[] Bar = { "Track", "Handle" };
    internal static readonly string[] Presets = { "687584FF", "238F91FF", "A32939FF", "80B8D5FF", "C69D42FF", "B96332FF", "8055C6FF", "FFFFFFFF" };
    internal static string Tab(string id) => Root + "Tab." + HeadingState.Encode(id) + ".";
    internal static string Row(string tab, string token) => tab + "Row." + token + ".";
    internal static string Item(string row, string id) => row + "Item." + HeadingState.Encode(id) + ".";
    internal static string Identity(string id, string group) => string.IsNullOrEmpty(group) ? "d" + id : "g" + group;
    internal static string Hex(string text)
    {
      if (text == null)
        return null;
      if (text.StartsWith("#", StringComparison.Ordinal))
        text = text.Substring(1);
      if (text.Length != 6 && text.Length != 8)
        return null;
      if (!text.All(c => Uri.IsHexDigit(c)))
        return null;
      return text.ToUpperInvariant() + (text.Length == 6 ? "FF" : "");
    }
    internal static byte Channel(string value, int i) => byte.Parse(value.Substring(i * 2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
    internal static string Step(string value, int i, int delta)
    {
      int next = Math.Max(0, Math.Min(255, Channel(value, i) + delta));
      return value.Substring(0, 2 * i) + next.ToString("X2", CultureInfo.InvariantCulture) + value.Substring(2 * i + 2);
    }
    internal static string Digit(string value, int index, int digit) =>
      value.Substring(0, index) + "0123456789ABCDEF"[digit] + value.Substring(index + 1);
    private static double Linear(double x) => x <= .04045 ? x / 12.92 : Math.Pow((x + .055) / 1.055, 2.4);
    private static double Light(string color) => .2126 * Linear(Channel(color, 0) / 255d) +
      .7152 * Linear(Channel(color, 1) / 255d) + .0722 * Linear(Channel(color, 2) / 255d);
    // Estimate visible contrast after source-over compositing on an opaque UI base.
    internal static string Blend(string front, string back, double cap = 1)
    {
      if (front == null)
        return back;
      double a = Math.Min(cap, Channel(front, 3) / 255d);
      string ByteAt(int i) => ((int)Math.Round(Channel(front, i) * a + Channel(back, i) * (1 - a))).ToString("X2", CultureInfo.InvariantCulture);
      return ByteAt(0) + ByteAt(1) + ByteAt(2) + "FF";
    }
    internal static double Ratio(string ink, string background)
    {
      double a = Light(Blend(ink, background)) + .05, b = Light(background) + .05;
      return Math.Max(a, b) / Math.Min(a, b);
    }
    internal static string Foreground(string requested, string original, string background, string mode)
    {
      if (requested != null && mode != "Automatic")
        return requested;
      if (requested == null && mode == "Unrestricted")
        return original;
      var ink = requested ?? original;
      if (Ratio(ink, background) >= 4.5)
        return ink;
      var b = Light(background) + .05;
      return b / .05 >= 1.05 / b ? "000000FF" : "FFFFFFFF";
    }

    internal static bool Allowed(string field, bool tab) => Rows.Contains(field) || Tiles.Contains(field) || (tab && Tabs.Contains(field));
    internal static Dictionary<string, string> Parse(JToken node, bool tab)
    {
      if (node == null)
        return null;
      if (!(node is JObject obj) || !obj.HasValues)
        throw new System.IO.InvalidDataException("expected nonempty Colors");
      var result = new Dictionary<string, string>(StringComparer.Ordinal);
      foreach (var p in obj.Properties())
      {
        var color = p.Value.Type == JTokenType.String ? Hex((string)p.Value) : null;
        if (!Allowed(p.Name, tab) || color == null)
          throw new System.IO.InvalidDataException("invalid Colors." + p.Name);
        result.Add(p.Name, color);
      }
      return result;
    }
    internal static string Effective(string field, Func<string, string> resolve, Func<string, string> defaults = null)
    {
      var value = resolve(field);
      if (value != null)
        return value;
      var inherited = field switch
      {
        "Selected" => resolve("Tab"),
        "SelectedText" => resolve("TabText"),
        "Pinned" => resolve("Heading"),
        "Count" => resolve("Text"),
        _ => null
      };
      return inherited ?? defaults?.Invoke(field);
    }
    internal static string At(Dictionary<string, string> map, string field) =>
      map != null && map.TryGetValue(field, out var value) ? value : null;
  }

  internal sealed class ColorDraft
  {
    private readonly Dictionary<string, string> pending = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> cache = new(StringComparer.Ordinal);
    private readonly HashSet<string> resets = new(StringComparer.Ordinal);
    private readonly Func<string, string> read;
    internal ColorDraft(Func<string, string> read)
    {
      this.read = read;
    }
    internal string Mode => Get(Palette.ModeKey) ?? "Advisory";
    internal void CycleMode() => pending[Palette.ModeKey] = Mode switch
    {
      "Advisory" => "Automatic",
      "Automatic" => "Unrestricted",
      _ => "Advisory"
    };
    internal string Get(string key)
    {
      if (pending.TryGetValue(key, out var changed))
        return changed;
      foreach (var prefix in resets)
      if (key.StartsWith(prefix, StringComparison.Ordinal))
        return null;
      if (!cache.TryGetValue(key, out var saved))
      {
        var raw = read(key);
        cache[key] = saved = key == Palette.ModeKey ?
          (raw == "Automatic" || raw == "Unrestricted" || raw == "Advisory" ? raw : null) : Palette.Hex(raw);
      }
      return saved;
    }
    internal string Resolve(string field, string tab, string row, string item,
      Dictionary<string, string> authorTab, Dictionary<string, string> authorRow) =>
      (item == null ? null : Get(item + field + ".")) ?? (row == null ? null : Get(row + field + ".")) ??
      Get(tab + field + ".") ?? Palette.At(authorRow, field) ?? Palette.At(authorTab, field);
    internal void Put(string key, string color)
    {
      if (!key.StartsWith(Palette.Root, StringComparison.Ordinal))
        throw new ArgumentException();
      pending[key] = color == null ? null : Palette.Hex(color) ?? throw new ArgumentException();
    }
    internal void Reset(string prefix)
    {
      if (!prefix.StartsWith(Palette.Root, StringComparison.Ordinal))
        throw new ArgumentException();
      foreach (var key in pending.Keys.Where(k => k.StartsWith(prefix, StringComparison.Ordinal)).ToArray())
        pending.Remove(key);
      resets.Add(prefix);
    }
    internal bool Dirty => pending.Count != 0 || resets.Count != 0;
    internal void Cancel()
    {
      pending.Clear();
      resets.Clear();
    }
    internal void Apply(Action<string> clear, Action<string, string> write, Action save)
    {
      if (!Dirty)
        return;
      foreach (var prefix in resets)
        clear(prefix);
      foreach (var p in pending)
        if (p.Value == null)
          clear(p.Key);
        else
          write(p.Key, p.Value);
      save();
      cache.Clear();
      Cancel();
    }
  }

  public static partial class SectionApi
  {
    private static bool SetColor(ref Dictionary<string, string> colors, string field, string value, bool tab)
    {
      if (!Palette.Allowed(field, tab))
        return false;
      if (value == null)
      {
        colors?.Remove(field);
        return true;
      }
      var color = Palette.Hex(value);
      if (color == null)
        return false;
      colors ??= new Dictionary<string, string>(StringComparer.Ordinal);
      colors[field] = color;
      return true;
    }

    public static bool SetTabColor(GameState state, string owner, string tabId, string field, string hex) =>
      state != null && codeTabs.TryGetValue(state, out var table) && table.TryGetValue((owner, tabId), out var tab)
      && SetColor(ref tab.Colors, field, hex, true);

    public static bool SetSectionColor(GameState state, string owner, string id, string field, string hex, string tabId = null)
    {
      if (state == null || string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(owner))
        return false;
      Dictionary<string, Section> entries;
      if (tabId == null)
      {
        if (!worlds.TryGetValue(state, out entries))
          return false;
      }
      else
      {
        if (!codeTabs.TryGetValue(state, out var table) || !table.TryGetValue((owner, tabId), out var tab))
          return false;
        entries = tab.Entries;
      }
      var section = entries.Values.FirstOrDefault(x => x.Owner == owner && x.Id == id);
      return section != null && SetColor(ref section.Display.Colors, field, hex, false);
    }

    public static bool SetContributionColor(GameState state, string contributor, string host, string tabId,
      string id, string field, string hex) => state != null && shared.TryGetValue(state, out var registry) &&
      registry.Code.TryGetValue((host, tabId, contributor, id), out var c) &&
      SetColor(ref c.Section.Display.Colors, field, hex, false);
  }
}


