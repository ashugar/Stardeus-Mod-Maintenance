using System;
using System.Collections.Generic;
using System.Linq;
using Game.Data;
using Game.Tools;

namespace Game.Systems.ConstructionSections
{
  // A view over Core's current choices. Never write to the native category lists.
  internal sealed class ShortcutTab
  {
    internal readonly string Id, Owner, Key, Title;
    internal string TranslationKey;
    internal readonly int Order;
    internal readonly bool Legacy;
    internal Dictionary<string, string> Colors;
    internal IconSpec Icon;
    internal bool StackedIcon;
    internal bool Shared;
    internal string AnchorOwner, FallbackNative;
    internal Dictionary<string, SectionApi.Section> Merged;
    internal Dictionary<string, SectionApi.Section> Effective => Merged ?? Entries;
    internal bool External(string owner, string tab, bool before, string fallback)
    {
      if (string.IsNullOrWhiteSpace(owner) || !SectionApi.ValidTabId(tab) ||
        (fallback != null && (!SectionApi.ValidTabId(fallback) || fallback.StartsWith("@", StringComparison.Ordinal))))
        return false;
      AnchorOwner = owner;
      Anchor = tab;
      Before = before;
      FallbackNative = fallback;
      return true;
    }
    internal string Anchor
    {
      get; private set;
    }
    internal bool Before
    {
      get; private set;
    }
    internal bool SetAnchor(string before, string after)
    {
      if (before != null && after != null)
        return false;
      var value = before ?? after;
      if (value != null && !SectionApi.ValidTabId(value.StartsWith("@", StringComparison.Ordinal)
          ? value.Substring(1) : value))
        return false;
      AnchorOwner = FallbackNative = null;
      Anchor = value;
      Before = before != null;
      return true;
    }
    internal readonly Dictionary<string, SectionApi.Section> Entries;

    internal ShortcutTab(string id, Dictionary<string, SectionApi.Section> entries,
      string owner = null, string title = null, int order = 0)
    {
      Id = id;
      Owner = owner;
      Title = title ?? id;
      Legacy = owner == null;
      Key = Legacy ? id : $"cs:{owner.Length}:{owner}:{id}";
      Order = order;
      Entries = entries;
    }

    internal static List<ShortcutTab> Sorted(IEnumerable<ShortcutTab> tabs) =>
      tabs.OrderBy(t => t.Legacy ? 0 : 1).ThenBy(t => t.Order)
        .ThenBy(t => t.Owner, StringComparer.Ordinal)
        .ThenBy(t => t.Legacy ? null : t.Id, StringComparer.Ordinal).ToList();

    internal SectionApi.Section SectionFor(Def def) => Effective[def.Id];

    // Tool parameters can be aliases. Compare resolved objects, never raw paths or names.
    internal static Dictionary<string, Def> Eligible(IEnumerable<string> parameters, Func<string, Def> resolve)
    {
      var result = new Dictionary<string, Def>(StringComparer.Ordinal);
      foreach (var path in parameters)
      {
        if (string.IsNullOrWhiteSpace(path))
          continue;
        var def = resolve(path);
        if (def == null || string.IsNullOrWhiteSpace(def.Id))
          continue;
        if (result.TryGetValue(def.Id, out var prior) && !ReferenceEquals(prior, def))
          throw new InvalidOperationException("ambiguous unlocked definition " + def.Id);
        result[def.Id] = def;
      }
      return result;
    }

    internal List<Def> Visible(Dictionary<string, List<Def>> categories, Func<string, bool> revealed,
      Dictionary<string, Def> unlocked)
    {
      var visible = new Dictionary<string, Def>(StringComparer.Ordinal);
      foreach (var category in categories)
      {
        if (!SourceSections.SupportsTab(category.Key) || !revealed(category.Key))
          continue;
        foreach (var def in category.Value)
          if (def != null && Effective.ContainsKey(def.Id) && ToolPlaceTiles.MenuTabOf(def) == category.Key &&
              unlocked.TryGetValue(def.Id, out var eligible) && ReferenceEquals(eligible, def))
            visible[def.Id] = def;
      }
      return Effective.Keys.Where(visible.ContainsKey).Select(key => visible[key]).ToList();
    }
  }
}

