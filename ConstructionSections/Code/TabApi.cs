using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Game.Data;

namespace Game.Systems.ConstructionSections
{
  // Main-thread declarations. The provider can initialize before or after a consumer.
  public static partial class SectionApi
  {
    private static readonly ConditionalWeakTable<GameState,
      Dictionary<(string Owner, string Id), ShortcutTab>> codeTabs = new();

    internal static bool ValidTabId(string id) =>
      !string.IsNullOrWhiteSpace(id) && id.Length <= 80 && id.Trim() == id &&
      !id.Any(char.IsControl);

    internal static bool ValidTitle(string title) =>
      !string.IsNullOrWhiteSpace(title) && title.Length <= 48 && title.Trim() == title && !SourceSections.ReservedTitle(title) &&
      !title.Any(c => char.IsControl(c) || c == '<' || c == '>');

    public static bool RegisterTab(GameState state, string owner, string tabId, string title, int order = 0) =>
      TryRegisterTab(state, owner, tabId, title, order).Success;

    private static RegistrationCode TabInput(GameState state, string owner, string tabId) =>
      state == null ? RegistrationCode.InvalidGameState :
      string.IsNullOrWhiteSpace(owner) ? RegistrationCode.InvalidOwner :
      !ValidTabId(tabId) ? RegistrationCode.InvalidTab : RegistrationCode.Success;

    public static RegistrationResult TryRegisterTab(GameState state, string owner, string tabId, string title, int order = 0)
    {
      var error = TabInput(state, owner, tabId);
      if (error != RegistrationCode.Success)
        return new RegistrationResult(error);
      if (!ValidTitle(title))
        return new RegistrationResult(RegistrationCode.InvalidTitle);
      var tabs = codeTabs.GetOrCreateValue(state);
      var key = (owner, tabId);
      foreach (var t in tabs.Values)
      {
        if (t.Owner != owner || t.Id == tabId)
          continue;
        if (StringComparer.OrdinalIgnoreCase.Equals(t.Id, tabId))
          return RejectedClaim(owner, tabId, new RegistrationResult(RegistrationCode.DuplicateTabId));
        if (StringComparer.OrdinalIgnoreCase.Equals(t.Title, title))
          return RejectedClaim(owner, tabId, new RegistrationResult(RegistrationCode.DuplicateTitle));
      }
      if (tabs.TryGetValue(key, out var previous) && previous.Title == title && previous.Order == order)
        return new RegistrationResult(RegistrationCode.Success);
      var next = new ShortcutTab(tabId, previous?.Entries ?? new Dictionary<string, Section>(StringComparer.Ordinal),
        owner, title, order)
      {
        TranslationKey = previous?.TranslationKey
      };
      next.Icon = previous?.Icon;
      next.StackedIcon = previous?.StackedIcon ?? false;
      next.Colors = previous?.Colors;
      next.Shared = previous?.Shared ?? false;
      if (previous?.AnchorOwner != null)
        next.External(previous.AnchorOwner, previous.Anchor, previous.Before, previous.FallbackNative);
      else if (previous?.Anchor != null)
        next.SetAnchor(previous.Before ? previous.Anchor : null, previous.Before ? null : previous.Anchor);
      tabs[key] = next;
      InvalidateTabs(state);
      return new RegistrationResult(RegistrationCode.Success);
    }

    public static bool RegisterTabSection(GameState state, string owner, string tabId, string id, int order,
      string translationKey, string fallback, IEnumerable<string> definitionIds) =>
      TryRegisterTabSection(state, owner, tabId, id, order, translationKey, fallback, definitionIds).Success;

    public static RegistrationResult TryRegisterTabSection(GameState state, string owner, string tabId, string id, int order,
      string translationKey, string fallback, IEnumerable<string> definitionIds)
    {
      var error = TabInput(state, owner, tabId);
      if (error != RegistrationCode.Success)
        return new RegistrationResult(error);
      if (string.IsNullOrWhiteSpace(id))
        return new RegistrationResult(RegistrationCode.InvalidSection);
      if (string.IsNullOrWhiteSpace(fallback))
        return new RegistrationResult(RegistrationCode.InvalidTitle);
      if (definitionIds == null)
        return new RegistrationResult(RegistrationCode.EmptyDefinitions);
      var ids = new HashSet<string>(StringComparer.Ordinal);
      try
      {
        foreach (var def in definitionIds)
        {
          if (string.IsNullOrWhiteSpace(def))
            return new RegistrationResult(RegistrationCode.InvalidDefinition, def);
          ids.Add(def);
        }
      }
      catch (Exception) { return new RegistrationResult(RegistrationCode.EnumerationFailed); }
      if (ids.Count == 0)
        return new RegistrationResult(RegistrationCode.EmptyDefinitions);
      // Consumer iterators can re-enter the registry. Resolve the destination last.
      if (!codeTabs.TryGetValue(state, out var tabs) || !tabs.TryGetValue((owner, tabId), out var tab))
        return new RegistrationResult(RegistrationCode.MissingTab);
      if (ReservedParent(tab.Entries.Values, id))
        return new RegistrationResult(RegistrationCode.InvalidSection);
      foreach (var def in ids)
        if (tab.Entries.TryGetValue(def, out var other) && other.Id != id)
          return RejectedClaim(owner, id, new RegistrationResult(RegistrationCode.DefinitionConflict, def, other.Owner, other.Id));
      Remove(tab.Entries, owner, id);
      var section = new Section { Owner = owner, Id = id, Order = order, Key = translationKey, Fallback = fallback };
      foreach (var def in ids)
        tab.Entries.Add(def, section);
      InvalidateTabs(state);
      BuildMenuSectionsSys.TabDeclared(state);
      return new RegistrationResult(RegistrationCode.Success);
    }

    private static bool Changed(GameState state, bool changed)
    {
      if (changed)
        InvalidateTabs(state);
      return changed;
    }

    public static bool UnregisterTabSection(GameState state, string owner, string tabId, string id) =>
      state != null && !string.IsNullOrWhiteSpace(id) && codeTabs.TryGetValue(state, out var tabs) &&
      tabs.TryGetValue((owner, tabId), out var tab) && Changed(state, Remove(tab.Entries, owner, id));

    public static bool UnregisterTab(GameState state, string owner, string tabId) =>
      state != null && codeTabs.TryGetValue(state, out var tabs) && Changed(state, tabs.Remove((owner, tabId)));

    public static void UnregisterTabs(GameState state, string owner)
    {
      if (state == null || string.IsNullOrWhiteSpace(owner) || !codeTabs.TryGetValue(state, out var tabs))
        return;
      foreach (var key in tabs.Keys.Where(k => k.Owner == owner).ToList())
        Changed(state, tabs.Remove(key));
    }

    // Empty declarations never hide a JSON default. V1 keeps its original raw button key.
    internal static IReadOnlyList<ShortcutTab> Tabs(GameState state)
    {
      if (state == null)
        return Array.Empty<ShortcutTab>();
      var result = BaseTabs(state);
      if (shared.TryGetValue(state, out var registry))
        registry.Compose(result);
      return result;
    }

    private static IReadOnlyList<ShortcutTab> BaseTabs(GameState state)
    {
      var defaults = JsonSections.Tabs(state);
      if (!codeTabs.TryGetValue(state, out var tabs) || tabs.Count == 0)
        return defaults;
      var result = new List<ShortcutTab>();
      foreach (var tab in defaults)
        if (tab.Legacy || !tabs.TryGetValue((tab.Owner, tab.Id), out var replacement) ||
            (replacement.Entries.Count == 0 && !replacement.Shared))
          result.Add(tab);
      result.AddRange(tabs.Values.Where(t => t.Entries.Count > 0 || t.Shared));
      return ShortcutTab.Sorted(result);
    }
  }
}



