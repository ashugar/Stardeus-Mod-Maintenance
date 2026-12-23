using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Game.Data;
using Game.Utils;
using KL.Utils;

namespace Game.Systems.ConstructionSections
{
  internal struct HeadingToolbar
  {
    private int visible, toggles, withCounts;
    internal bool Any => visible > 0;
    internal bool Bulk => toggles > 1;
    internal bool Counts => visible > 0 && visible == withCounts;
    internal void Include(bool shown, bool toggle, bool count)
    {
      if (!shown)
        return;
      visible++;
      if (toggle)
        toggles++;
      if (count)
        withCounts++;
    }
  }

  internal sealed class HeadingOptions
  {
    internal Dictionary<string, string> Colors;
    internal IconSpec Icon;
    internal IconSpec Artwork;
    internal ParentHeading Parent;
    // A disputed decoration must never change grouping, fold keys or counts.
    internal HeadingOptions CommonArtwork(HeadingOptions other)
    {
      if (Artwork == null || (Artwork.Owner == other.Artwork?.Owner && Artwork.Path == other.Artwork?.Path))
        return this;
      var plain = (HeadingOptions)MemberwiseClone();
      plain.Artwork = null;
      return plain;
    }
    internal HeadingOptions WithoutParent()
    {
      var copy = (HeadingOptions)MemberwiseClone();
      copy.Parent = null;
      return copy;
    }
    internal bool SingleVisibleExpansion;
    internal readonly bool Collapsible, DefaultCollapsed, ShowCount;
    internal HeadingOptions(bool collapsible = true, bool defaultCollapsed = false, bool showCount = false)
    {
      Collapsible = collapsible;
      DefaultCollapsed = collapsible && defaultCollapsed;
      ShowCount = showCount;
    }
  }

  // Pure view model. Never key preferences by display names, translations or sibling indices.
  internal sealed class HeadingState
  {
    internal const string CountsOverride = "ConstructionSections.UI.IconsOverride";
    internal const string CountsKey = "ConstructionSections.UI.Icons";
    internal const string FoldPrefix = "ConstructionSections.UI.Closed.v2.";
    internal readonly string Key, Token;
    internal string Title;
    internal readonly bool DefaultCount;
    internal bool DefaultClosed { get; private set; }

    internal void ResolveDefault(HeadingOptions options, bool onlyVisible)
    {
      DefaultClosed = options.DefaultCollapsed && !(onlyVisible && options.SingleVisibleExpansion);
    }
    internal int Icons;
    internal readonly bool CanToggle;
    internal bool Closed
    {
      get; private set;
    }
    internal bool Count;
    private static string Segment(string value) =>
      value.Length.ToString(CultureInfo.InvariantCulture) + ":" + value;

    internal static string Encode(string framed)
    {
      var bytes = new byte[framed.Length * 2];
      for (int i = 0; i < framed.Length; i++)
      {
        bytes[2 * i] = (byte)(framed[i] & 255);
        bytes[2 * i + 1] = (byte)(framed[i] >> 8);
      }
      return Convert.ToBase64String(bytes);
    }

    internal static bool BelongsTo(string key, string tab)
    {
      if (!key.StartsWith(FoldPrefix, StringComparison.Ordinal))
        return false;
      try
      {
        var bytes = Convert.FromBase64String(key.Substring(FoldPrefix.Length));
        var prefix = Segment(tab);
        if (bytes.Length % 2 != 0 || bytes.Length <= prefix.Length * 2)
          return false;
        for (int i = 0; i < prefix.Length; i++)
          if ((bytes[i * 2] | (bytes[i * 2 + 1] << 8)) != prefix[i])
            return false;
        int at = prefix.Length * 2;
        long length = 0;
        int start = at;
        for (; at < bytes.Length; at += 2)
        {
          int ch = bytes[at] | (bytes[at + 1] << 8);
          if (ch == 58)
            return at > start && (bytes.Length - at - 2) / 2 == length;
          if (ch < 48 || ch > 57 || length > bytes.Length)
            return false;
          length = length * 10 + ch - 48;
        }
        return false;
      }
      catch (FormatException) { return false; }
    }

    internal HeadingState(string tab, string identity, string title, int icons, HeadingOptions options,
      Func<string, bool, bool> read)
    {
      // Core splits settings at the first two colons. Encode the complete
      // framed pair, including separators inside consumer-supplied IDs.
      Key = FoldPrefix + Encode(Segment(tab) + Segment(identity));
      Token = Encode(identity);
      DefaultClosed = options.DefaultCollapsed;
      DefaultCount = options.ShowCount;
      Title = title;
      Icons = icons;
      CanToggle = options.Collapsible;
      Closed = CanToggle && read(Key, options.DefaultCollapsed);
      Count = read(CountsOverride, false) ? read(CountsKey, false) : options.ShowCount;
    }

    internal bool SetClosed(bool value)
    {
      if (!CanToggle || Closed == value)
        return false;
      Closed = value;
      return true;
    }

    internal string Label => (CanToggle ? Closed ? "[+] " : "[-] " : "") + Title +
      (Count ? " (" + Icons.ToString(CultureInfo.InvariantCulture) + ")" : "");

    internal static string Identity(string source, SectionApi.Section section)
    {
      if (section == null)
        return source == null ? "unknown" : "source" + Segment(source);
      return "section" + Segment(section.ManifestOwner ?? section.Owner) + Segment(section.Id);
    }
  }

  internal static class SectionInsertion
  {
    internal static int After(int anchor, int tile) => tile < anchor ? anchor : anchor + 1;
  }

  // Positions are in canvas units. Only wheel input snaps to a tab boundary.
  internal sealed class TabStrip
  {
    internal readonly float[] Starts, Widths;
    internal readonly float View, Content, Limit;
    internal float Thumb => Content <= View ? 1 : View / Content;

    internal TabStrip(float[] widths, float view, float gap)
    {
      View = Math.Max(1, view);
      Starts = new float[widths.Length];
      Widths = new float[widths.Length];
      for (int i = 0; i < widths.Length; i++)
      {
        if (i != 0)
          Content += Math.Max(0, gap);
        Starts[i] = Content;
        Widths[i] = Math.Max(1, widths[i]);
        Content += Widths[i];
      }
      Limit = Math.Max(0, Content - View);
    }

    internal float Clamp(float x) => Math.Max(0, Math.Min(Limit, x));
    internal float Drag(float value) => Clamp(value * Limit);
    internal float Fraction(float x) => Limit == 0 ? 0 : Clamp(x) / Limit;

    internal float Wheel(float x, float y)
    {
      x = Clamp(x);
      if (y < 0)
      {
        foreach (var start in Starts)
        if (start > x + .001f)
          return Clamp(start);
        return Limit;
      }
      if (y > 0)
      {
        for (int i = Starts.Length - 1; i >= 0; i--)
        if (Starts[i] < x - .001f)
          return Starts[i];
        return 0;
      }
      return x;
    }

    internal float Reveal(float x, int index)
    {
      x = Clamp(x);
      if (index < 0 || index >= Starts.Length)
        return x;
      float left = Starts[index], right = left + Widths[index];
      if (left < x || Widths[index] >= View)
        return Clamp(left);
      return right > x + View ? Clamp(right - View) : x;
    }
  }

  public static partial class SectionApi
  {
    public static bool SetSectionDisplay(GameState state, string owner, string id,
      bool collapsible = true, bool defaultCollapsed = false, bool showCount = false, string tabId = null)
    {
      var section = DisplaySection(state, owner, id, tabId);
      if (section == null || (!collapsible && defaultCollapsed))
        return false;
      section.Display = new HeadingOptions(collapsible, defaultCollapsed, showCount)
      {
        Colors = section.Display.Colors,
        Parent = section.Display.Parent,
        Artwork = section.Display.Artwork,
        Icon = section.Display.Icon,
        SingleVisibleExpansion = section.Display.SingleVisibleExpansion
      };
      return true;
    }

    public static bool SetSectionArtwork(GameState state, string owner, string id, string path,
      string tabId = null, bool parent = false)
    {
      var section = DisplaySection(state, owner, id, tabId);
      return section != null && SetArtwork(section, path, parent);
    }

    public static bool SetContributionArtwork(GameState state, string contributor, string host, string tabId,
      string id, string path, bool parent = false)
    {
      if (state == null || !shared.TryGetValue(state, out var registry) ||
          !registry.Code.TryGetValue((host, tabId, contributor, id), out var contribution) ||
          !SetArtwork(contribution.Section, path, parent))
        return false;
      InvalidateTabs(state);
      return true;
    }

    private static bool SetArtwork(Section section, string path, bool parent)
    {
      if (!IconSpec.TryCreate(section.Owner, path, out var art))
        return false;
      if (parent)
      {
        var group = section.Display.Parent;
        if (group == null || !group.OwnedBy(section.Owner))
          return false;
        // A code child can join a JSON heading without mutating its fallback declaration.
        if (group.Declared)
          return group.Display.Artwork?.Path == path;
        group.Display.Artwork = art;
      }
      else
        section.Display.Artwork = art;
      return true;
    }

    public static bool SetSectionIcon(GameState state, string owner, string id, string path, string tabId = null)
    {
      var section = DisplaySection(state, owner, id, tabId);
      if (section == null || !IconSpec.TryCreate(owner, path, out var icon))
        return false;
      section.Display.Icon = icon;
      return true;
    }

    public static bool SetTabIcon(GameState state, string owner, string tabId, string path)
    {
      if (state == null || !codeTabs.TryGetValue(state, out var tabs) ||
          !tabs.TryGetValue((owner, tabId), out var tab) || !IconSpec.TryCreate(owner, path, out var icon))
        return false;
      tab.Icon = icon;
      InvalidateTabs(state);
      return true;
    }

    internal static bool ValidTabIconLayout(string layout) => layout is "Compact" or "Stacked";

    public static bool SetTabIconLayout(GameState state, string owner, string tabId, string layout)
    {
      if (state == null || !ValidTabIconLayout(layout) || !codeTabs.TryGetValue(state, out var tabs) ||
          !tabs.TryGetValue((owner, tabId), out var tab))
        return false;
      tab.StackedIcon = layout == "Stacked";
      InvalidateTabs(state);
      return true;
    }

    public static bool SetContributionIcon(GameState state, string contributor, string host, string tabId, string id, string path)
    {
      if (state == null || !shared.TryGetValue(state, out var registry) ||
          !registry.Code.TryGetValue((host, tabId, contributor, id), out var contribution) ||
          !IconSpec.TryCreate(contributor, path, out var icon))
        return false;
      contribution.Section.Display.Icon = icon;
      InvalidateTabs(state);
      return true;
    }

    public static bool SetSingleVisibleExpansion(GameState state, string owner, string id, bool enabled, string tabId = null)
    {
      var section = DisplaySection(state, owner, id, tabId);
      if (section == null)
        return false;
      section.Display.SingleVisibleExpansion = enabled;
      return true;
    }

    public static bool SetContributionExpansion(GameState state, string contributor, string host, string tabId,
      string id, bool enabled, bool defaultCollapsed)
    {
      if (state == null || !shared.TryGetValue(state, out var registry) ||
          !registry.Code.TryGetValue((host, tabId, contributor, id), out var contribution))
        return false;
      var display = contribution.Section.Display;
      contribution.Section.Display = new HeadingOptions(true, defaultCollapsed, display.ShowCount)
      {
        Colors = display.Colors,
        Parent = display.Parent,
        Artwork = display.Artwork,
        Icon = display.Icon,
        SingleVisibleExpansion = enabled
      };
      InvalidateTabs(state);
      return true;
    }

    private static Section DisplaySection(GameState state, string owner, string id, string tabId) =>
      DisplaySection(state, owner, id, tabId, out _);

    private static Section DisplaySection(GameState state, string owner, string id, string tabId,
      out Dictionary<string, Section> entries)
    {
      entries = null;
      if (state == null || string.IsNullOrWhiteSpace(owner) || string.IsNullOrWhiteSpace(id))
        return null;

      if (tabId == null)
      {
        if (!worlds.TryGetValue(state, out entries))
          return null;
      }
      else
      {
        if (!codeTabs.TryGetValue(state, out var tabs) || !tabs.TryGetValue((owner, tabId), out var tab))
          return null;
        entries = tab.Entries;
      }
      return entries.Values.FirstOrDefault(x => x.Owner == owner && x.Id == id);
    }

    public static bool SetTabTranslation(GameState state, string owner, string tabId, string translationKey)
    {
      if (state == null || (translationKey != null && string.IsNullOrWhiteSpace(translationKey)) ||
          !codeTabs.TryGetValue(state, out var tabs) || !tabs.TryGetValue((owner, tabId), out var tab))
        return false;
      InvalidateTabs(state);
      tab.TranslationKey = translationKey;
      return true;
    }

    internal static string TabLabel(ShortcutTab tab)
    {
      var translated = string.IsNullOrEmpty(tab.TranslationKey) ? null : tab.TranslationKey.TOrNull();
      return string.IsNullOrWhiteSpace(translated) ? tab.Title : Clean(translated);
    }
  }
}








