using System;
using System.Collections.Generic;
using System.Linq;
using Game.Data;

namespace Game.Systems.ConstructionSections
{
  internal sealed class ParentHeading
  {
    private readonly SectionApi.Section label;
    internal bool Declared;
    internal bool OwnedBy(string owner) => label.Owner == owner;
    internal readonly string Identity;
    internal string Id => label.Id;
    internal string Title => label.Title;
    internal HeadingOptions Display => label.Display;

    internal ParentHeading(string owner, string id, string key, string fallback, bool collapsed, bool count)
    {
      label = new SectionApi.Section
      {
        Owner = owner, Id = id, Key = key, Fallback = fallback,
        Display = new HeadingOptions(true, collapsed, count)
      };
      Identity = "parent" + HeadingState.Identity(null, label);
    }

    internal bool Matches(ParentHeading other) => other != null &&
      Matches(other.label.Key, other.label.Fallback, other.Display.DefaultCollapsed, other.Display.ShowCount);

    internal bool Matches(string key, string fallback, bool collapsed, bool count) =>
      label.Key == key && label.Fallback == fallback && Display.DefaultCollapsed == collapsed && Display.ShowCount == count;
  }

  public static partial class SectionApi
  {
    public static bool SetSectionParent(GameState state, string owner, string id, string parentId,
      string translationKey, string fallback, string tabId = null, bool defaultCollapsed = false, bool showCount = false)
    {
      var section = DisplaySection(state, owner, id, tabId, out var entries);
      if (section == null)
        return false;
      var peers = tabId == null ? NativePeers(state, entries, owner) : entries.Values;
      return AssignParent(section, peers, parentId,
        translationKey, fallback, defaultCollapsed, showCount);
    }

    public static bool SetContributionParent(GameState state, string contributor, string host, string tabId,
      string id, string parentId, string translationKey, string fallback, bool defaultCollapsed = false, bool showCount = false)
    {
      if (state == null || !shared.TryGetValue(state, out var registry) ||
          !registry.Code.TryGetValue((host, tabId, contributor, id), out var contribution))
        return false;
      var peers = registry.Active.Where(c => c.Owner == contributor && c.Host == host && c.Tab == tabId);
      return AssignParent(contribution.Section, peers.Select(c => c.Section), parentId,
        translationKey, fallback, defaultCollapsed, showCount);
    }

    // A populated code tab replaces its JSON tab. Native registrations instead
    // coexist with active defaults, including Workshop-qualified owner names.
    private static IEnumerable<Section> NativePeers(GameState state, Dictionary<string, Section> entries, string owner)
    {
      foreach (var section in entries.Values)
        if (section.Owner == owner)
          yield return section;
      foreach (var pair in JsonSections.NativeClaims(state, entries))
        if (pair.Value.Owner == owner || pair.Value.ManifestOwner == owner)
          yield return pair.Value;
    }

    private static bool ReservedParent(IEnumerable<Section> peers, string id) =>
      peers.Any(peer => peer.Display.Parent?.Id == id);

    private static bool AssignParent(Section child, IEnumerable<Section> peers, string id,
      string key, string fallback, bool collapsed, bool count)
    {
      if (id == null)
      {
        child.Display.Parent = null;
        return true;
      }
      if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(fallback) ||
          (key != null && string.IsNullOrWhiteSpace(key)))
        return false;
      ParentHeading parent = null;
      foreach (var peer in peers)
      {
        if (peer.Id == id || peer.Display.Parent?.Id == child.Id)
          return false;
        if (peer != child && peer.Display.Parent?.Id == id)
        {
          if (parent != null && !parent.Matches(peer.Display.Parent))
            return false;
          parent = peer.Display.Parent;
          if (!parent.Matches(key, fallback, collapsed, count))
            return false;
        }
      }
      if (parent == null)
      {
        parent = new ParentHeading(child.Owner, id, key, fallback, collapsed, count);
        var prior = child.Display.Parent;
        if (prior?.Id == id && prior.OwnedBy(child.Owner))
          parent.Display.Artwork = prior.Display.Artwork;
      }
      child.Display.Parent = parent;
      return true;
    }
  }
}
