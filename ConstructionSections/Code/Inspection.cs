using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Game.Data;
using Game.Tools;
using Game.Utils;
using KL.Utils;

namespace Game.Systems.ConstructionSections
{
  public enum TabStatus
  {
    Missing, EmptyDeclaration, NotObserved, NameConflict, NoEligibleChoices, ButtonAdded
  }
  public enum SectionStatus
  {
    Missing, Registered, NoEligibleChoices, HasEligibleChoices
  }
  public enum Eligibility
  {
    NotRegistered, NotObserved, Eligible, Missing, Alias, UnsupportedTab,
    NotUnlocked, IdentityMismatch, MissingCategory, HiddenCategory, NotInCategory, Unavailable
  }

  public sealed class TabInfo
  {
    public string Owner
    {
      get;
    }
    public string Id
    {
      get;
    }
    public string Title
    {
      get;
    }
    public int Order
    {
      get;
    }
    public int Configured
    {
      get;
    }
    public int? Eligible
    {
      get;
    }
    public TabStatus Status
    {
      get;
    }
    public bool Legacy
    {
      get;
    }
    internal TabInfo(ShortcutTab tab, TabObservation seen)
    {
      Owner = tab.Owner;
      Id = tab.Id;
      Title = tab.Title;
      Order = tab.Order;
      Legacy = tab.Legacy;
      Configured = tab.Effective.Count;
      Eligible = seen?.Result == TabStatus.NameConflict ? (int?)null : seen?.Reasons.Values.Count(v => v == Eligibility.Eligible);
      Status = seen?.Result ?? (Configured == 0 ? TabStatus.EmptyDeclaration : TabStatus.NotObserved);
    }
  }

  public sealed class SectionInfo
  {
    public string Owner
    {
      get;
    }
    public string Id
    {
      get;
    }
    public string TabId
    {
      get;
    }
    public string Contributor
    {
      get;
    }
    public string Fallback
    {
      get;
    }
    public int Order
    {
      get;
    }
    public IReadOnlyList<string> DefinitionIds
    {
      get;
    }
    public int? Eligible
    {
      get;
    }
    public SectionStatus Status => !Eligible.HasValue ? SectionStatus.Registered :
      Eligible.Value == 0 ? SectionStatus.NoEligibleChoices : SectionStatus.HasEligibleChoices;
    internal SectionInfo(SectionApi.Section section, ShortcutTab tab, IEnumerable<string> ids, TabObservation seen)
    {
      Owner = tab == null ? section.Owner : tab.Owner;
      TabId = tab?.Id;
      Id = section.Id;
      Contributor = section.ManifestOwner ?? section.Owner;
      Fallback = section.Fallback;
      Order = section.Order;
      DefinitionIds = Array.AsReadOnly(ids.OrderBy(x => x, StringComparer.Ordinal).ToArray());
      if (seen != null && seen.Result != TabStatus.NameConflict)
        Eligible = DefinitionIds.Count(id => seen.Reasons.TryGetValue(id, out var r) && r == Eligibility.Eligible);
    }
  }

  internal sealed class TabObservation
  {
    internal TabStatus Result;
    internal readonly Dictionary<string, Eligibility> Reasons = new(StringComparer.Ordinal);

    internal static Eligibility Explain(Def def, string id, Dictionary<string, List<Def>> categories,
      HashSet<string> native, Dictionary<string, Def> unlocked)
    {
      if (def == null)
        return Eligibility.Missing;
      if (def.Id != id)
        return Eligibility.Alias;
      var category = ToolPlaceTiles.MenuTabOf(def);
      if (!SourceSections.SupportsTab(category))
        return Eligibility.UnsupportedTab;
      if (!unlocked.TryGetValue(id, out var item))
        return Eligibility.NotUnlocked;
      if (!ReferenceEquals(def, item))
        return Eligibility.IdentityMismatch;
      if (!categories.TryGetValue(category, out var items))
        return Eligibility.MissingCategory;
      if (!native.Contains(category))
        return Eligibility.HiddenCategory;
      return items.Any(x => ReferenceEquals(x, def)) ? Eligibility.Eligible : Eligibility.NotInCategory;
    }
  }

  // One replaceable, world-local menu observation. No retained widgets or definitions.
  internal sealed class MenuObservation
  {
    internal int GameId;
    internal bool Complete;
    internal readonly Dictionary<ShortcutTab, TabObservation> Tabs = new();
    internal void Record(ShortcutTab tab, TabStatus result, Dictionary<string, List<Def>> categories,
      HashSet<string> native, Dictionary<string, Def> unlocked, List<Def> visible)
    {
      var seen = new TabObservation { Result = result };
      var included = new HashSet<string>(visible.Select(x => x.Id), StringComparer.Ordinal);
      foreach (var id in tab.Effective.Keys)
      {
        if (included.Contains(id))
        {
          seen.Reasons[id] = Eligibility.Eligible;
          continue;
        }
        try
        {
          var reason = TabObservation.Explain(The.Defs.TryGet(id), id, categories, native, unlocked);
          seen.Reasons[id] = reason == Eligibility.Eligible ? Eligibility.Unavailable : reason;
        }
        catch (Exception) { seen.Reasons[id] = Eligibility.Unavailable; }
      }
      Tabs[tab] = seen;
    }
  }

  public static partial class SectionApi
  {
    private static readonly ConditionalWeakTable<GameState, MenuObservation> observations = new();
    internal static void ForgetObservation(GameState state) => observations.Remove(state);
    internal static void InvalidateTabs(GameState state)
    {
      if (state == null)
        return;
      observations.Remove(state);
      if (shared.TryGetValue(state, out var registry))
        registry.Dirty = true;
    }
    internal static MenuObservation BeginMenu(GameState state)
    {
      observations.Remove(state);
      var next = new MenuObservation { GameId = state.GameId };
      observations.Add(state, next);
      return next;
    }
    private static TabObservation Seen(GameState state, ShortcutTab tab) =>
      state != null && observations.TryGetValue(state, out var menu) && menu.Complete &&
      menu.GameId == state.GameId && menu.Tabs.TryGetValue(tab, out var seen) ? seen : null;

    public static bool Supports(string feature) => feature switch
    {
      "CustomTabs" or "SectionSelectors" or "TabPlacement" or "CollapsibleSections" or
      "StructuredTabRegistration" or "RegistryInspection" or "DefinitionEligibility" or
      "ShortcutRendererStatus" or "DiagnosticLogging" or "JsonSchema2" or "VisualCustomization" or "AuthorColors" or "SelectedTabText" or "PlayerLayouts" or "LocalizedControls" or "JsonSchema3" or "JsonSchema4" or "JsonSchema5" or "JsonSchema6" or "JsonSchema7" or "JsonSchema8" or "StackedTabIcons" or "HeaderArtwork" or "NestedSections" or "SectionIcons" or "TabIcons" or "SingleVisibleExpansion" or "SharedTabs" or "ConditionalRegistration" or "ExternalTabPlacement" => true,
      _ => false
    };

    public static RendererStatus GetShortcutRendererStatus(GameState state) =>
      BuildMenuSectionsSys.ShortcutStatus(state);

    private static IEnumerable<ShortcutTab> InspectTabs(GameState state)
    {
      if (state == null)
        yield break;
      var effective = Tabs(state);
      foreach (var tab in effective)
        yield return tab;
      if (codeTabs.TryGetValue(state, out var declared))
        foreach (var tab in ShortcutTab.Sorted(declared.Values))
          if (tab.Effective.Count == 0 && !effective.Any(t => t.Id == tab.Id && t.Owner == tab.Owner))
            yield return tab;
    }

    public static IReadOnlyList<TabInfo> GetRegisteredTabs(GameState state) =>
      Array.AsReadOnly(InspectTabs(state).Select(t => new TabInfo(t, Seen(state, t))).ToArray());

    public static TabStatus GetTabStatus(GameState state, string owner, string tabId) =>
      GetRegisteredTabs(state).FirstOrDefault(t => t.Owner == owner && t.Id == tabId)?.Status ?? TabStatus.Missing;

    public static IReadOnlyList<SectionInfo> GetRegisteredSections(GameState state)
    {
      var result = new List<SectionInfo>();
      if (state == null)
        return result.AsReadOnly();
      void Collect(IEnumerable<KeyValuePair<string, Section>> map, ShortcutTab tab)
      {
        var seen = tab == null ? null : Seen(state, tab);
        foreach (var g in map.GroupBy(p => p.Value))
          result.Add(new SectionInfo(g.Key, tab, g.Select(p => p.Key), seen));
      }
      worlds.TryGetValue(state, out var code);
      Collect(JsonSections.NativeClaims(state, code), null);
      if (code != null)
        Collect(code, null);
      foreach (var tab in InspectTabs(state))
        Collect(tab.Effective, tab);
      return result.AsReadOnly();
    }

    public static SectionStatus GetSectionStatus(GameState state, string owner, string id, string tabId = null) =>
      GetRegisteredSections(state).FirstOrDefault(s => s.Owner == owner && s.Id == id && s.TabId == tabId && (tabId == null || owner == null || s.Contributor == owner))?.Status
        ?? SectionStatus.Missing;

    public static Eligibility GetDefinitionEligibility(GameState state, string owner, string tabId, string definitionId)
    {
      var tab = InspectTabs(state).FirstOrDefault(t => t.Owner == owner && t.Id == tabId);
      if (tab == null || definitionId == null || !tab.Effective.ContainsKey(definitionId))
        return Eligibility.NotRegistered;
      var seen = Seen(state, tab);
      return seen != null && seen.Reasons.TryGetValue(definitionId, out var reason) ? reason : Eligibility.NotObserved;
    }

    // Only contributor identities and stable registration IDs, never player titles or searches.
    private static string AuditId(string id)
    {
      if (string.IsNullOrEmpty(id))
        return "?";
      if (id.Contains(":") || id.Contains("\\") || id.StartsWith("/", StringComparison.Ordinal))
        return "[redacted]";
      return Clean(id.Substring(0, Math.Min(id.Length, 96)));
    }

    internal static RegistrationResult RejectedClaim(string owner, string id, RegistrationResult result)
    {
      try
      {
        if (owner == null && id == null)
        {
          ProcessHookLifecycle.SafeWarn($"[ConstructionSections] Registration rejected: {result.Code}");
          return result;
        }
        var detail = result.Code == RegistrationCode.DefinitionConflict ?
          $" definition={AuditId(result.DefinitionId)} retained={AuditId(result.ConflictOwner)}/{AuditId(result.ConflictSection)}" : "";
        ProcessHookLifecycle.SafeWarn($"[ConstructionSections] Registration rejected {AuditId(owner)}/{AuditId(id)}: {result.Code}{detail}");
      }
      catch (Exception) { }
      return result;
    }

    private sealed class RegistrationTotals
    {
      internal int Tabs, Sections, Assignments, Contributions, Accepted;
      internal readonly Dictionary<DefinitionStatus, int> Counts = new();
      internal readonly List<string> Samples = new();
      internal int TranslationMisses;
      internal void Sample(string value)
      {
        if (Samples.Count < 3)
          Samples.Add(value);
      }
      internal void Translation(string key)
      {
        if (string.IsNullOrWhiteSpace(key))
          return;
        string value = key.TOrNull();
        if (!string.IsNullOrWhiteSpace(value) && value != key)
          return;
        TranslationMisses++;
        Sample("translation=" + AuditId(key));
      }
    }

    internal static void AuditRegistrations(GameState state, Action<string, bool> emit)
    {
      if (state == null || emit == null)
        return;
      try
      {
        var summaries = new SortedDictionary<string, RegistrationTotals>(StringComparer.Ordinal);
        RegistrationTotals Entry(string owner)
        {
          if (!summaries.TryGetValue(owner, out var totals))
            summaries[owner] = totals = new RegistrationTotals();
          return totals;
        }
        void Collect(IEnumerable<KeyValuePair<string, Section>> entries)
        {
          foreach (var group in entries.GroupBy(e => e.Value))
          {
            var section = group.Key;
            var totals = Entry(section.ManifestOwner ?? section.Owner);
            totals.Sections++;
            totals.Translation(section.Key);
            foreach (var pair in group)
            {
              totals.Assignments++;
              var status = ValidateDefinition(pair.Key);
              if (status == DefinitionStatus.SupportedTab)
                continue;
              totals.Counts.TryGetValue(status, out int count);
              totals.Counts[status] = count + 1;
              totals.Sample(status + "=" + AuditId(pair.Key));
            }
          }
        }
        worlds.TryGetValue(state, out var native);
        if (native != null)
          Collect(native);
        Collect(JsonSections.NativeClaims(state, native));
        var tabs = InspectTabs(state).ToList();
        foreach (var tab in tabs)
        {
          var source = tab.Entries.Values.FirstOrDefault();
          var totals = Entry(tab.Owner ?? source?.ManifestOwner ?? source?.Owner ?? "legacy");
          totals.Tabs++;
          totals.Translation(tab.TranslationKey);
          Collect(tab.Effective);
        }
        if (shared.TryGetValue(state, out var registry))
          foreach (var contribution in registry.Active)
          {
            var totals = Entry(contribution.Owner);
            totals.Contributions++;
            var status = GetContributionStatus(state, contribution.Owner, contribution.Host, contribution.Tab, contribution.Section.Id);
            if (status == ContributionStatus.Accepted)
            {
              totals.Accepted++;
              continue;
            }
            string reason = "";
            if (status == ContributionStatus.Conflict)
            {
              var host = tabs.FirstOrDefault(t => t.Owner == contribution.Host && t.Id == contribution.Tab);
              var id = contribution.Ids.FirstOrDefault(k => host != null && host.Effective.ContainsKey(k));
              if (id != null)
                reason = $" definition={AuditId(id)} retained={AuditId(host.Effective[id].Owner)}/{AuditId(host.Effective[id].Id)}";
            }
            emit($"Contribution {AuditId(contribution.Owner)}/{AuditId(contribution.Section.Id)} -> {AuditId(contribution.Host)}/{AuditId(contribution.Tab)}: {status}{reason}", status == ContributionStatus.Conflict);
          }
        foreach (var pair in summaries)
        {
          var t = pair.Value;
          string owner = AuditId(pair.Key);
          emit($"Registrations {owner}: tabs={t.Tabs} sections={t.Sections} assignments={t.Assignments} sharedAccepted={t.Accepted}/{t.Contributions}", false);
          if (t.Samples.Count > 0)
            emit($"Registry issues {owner}: missingTranslations={t.TranslationMisses} " +
              string.Join(" ", t.Counts.Select(k => k.Key + "=" + k.Value)) + " samples: " + string.Join(", ", t.Samples), true);
        }
      }
      catch (Exception error)
      {
        try
        {
          emit("Registration inspection unavailable: " + error.GetType().Name, true);
        }
        catch (Exception) { }
      }
    }

    // Explicit one-shot output, separate from the normal startup diagnostic budget.
    public static bool LogTabDiagnostics(GameState state, string owner, string tabId)
    {
      var tab = InspectTabs(state).FirstOrDefault(t => t.Owner == owner && t.Id == tabId);
      if (tab == null)
        return false;
      var seen = Seen(state, tab);
      var info = new TabInfo(tab, seen);
      void Write(string value)
      {
        var text = Clean(value);
        ProcessHookLifecycle.SafeInfo("[ConstructionSections] " + text.Substring(0, Math.Min(360, text.Length)));
      }
      Write($"{owner}/{tabId} last build={info.Status} configured={info.Configured} eligible={info.Eligible?.ToString() ?? "unknown"}");
      if (seen != null)
        foreach (var item in seen.Reasons.Where(p => p.Value != Eligibility.Eligible).Take(20))
          Write($"{item.Value} {item.Key}");
      return true;
    }
  }
}




