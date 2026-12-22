using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Game.Data;
using Section = Game.Systems.ConstructionSections.SectionApi.Section;

namespace Game.Systems.ConstructionSections
{
  public enum ContributionStatus
  {
    Missing, WaitingForHost, HostClosed, Conflict, Accepted
  }

  internal sealed class Contribution
  {
    internal string Host, Tab, Owner;
    internal Section Section;
    internal string[] Ids;
    internal ContributionStatus Status;
    internal (string, string, string, string) Key => (Host, Tab, Owner, Section.Id);
  }

  internal sealed class SharedRegistry
  {
    internal readonly Dictionary<(string, string, string, string), Contribution> Json = new(), Code = new();
    internal bool Dirty = true;
    internal IEnumerable<Contribution> Active => Json.Values.Where(c => !Code.ContainsKey(c.Key)).Concat(Code.Values);
    internal void Compose(IReadOnlyList<ShortcutTab> tabs)
    {
      if (!Dirty)
        return;
      var hosts = tabs.Where(t => !t.Legacy).ToDictionary(t => (t.Owner, t.Id));
      foreach (var tab in tabs)
        tab.Merged = null;
      foreach (var c in Active.OrderBy(x => x.Owner, StringComparer.Ordinal).ThenBy(x => x.Section.Id, StringComparer.Ordinal))
      {
        if (!hosts.TryGetValue((c.Host, c.Tab), out var host))
          c.Status = ContributionStatus.WaitingForHost;
        else if (!host.Shared)
          c.Status = ContributionStatus.HostClosed;
        else if (c.Ids.Any(host.Effective.ContainsKey))
          c.Status = ContributionStatus.Conflict;
        else
        {
          host.Merged ??= new Dictionary<string, Section>(host.Entries, StringComparer.Ordinal);
          foreach (var id in c.Ids)
            host.Merged.Add(id, c.Section);
          c.Status = ContributionStatus.Accepted;
        }
        if (c.Status != ContributionStatus.Accepted)
          ProcessHookLifecycle.SafeInfo($"[ConstructionSections] {c.Owner}/{c.Section.Id} -> {c.Host}/{c.Tab}: {c.Status}");
      }
      Dirty = false;
    }
  }

  public static partial class SectionApi
  {
    internal static readonly ConditionalWeakTable<GameState, SharedRegistry> shared = new();

    public static bool SetTabSharing(GameState state, string owner, string tabId, bool allow)
    {
      if (state == null || !codeTabs.TryGetValue(state, out var tabs) ||
         !tabs.TryGetValue((owner, tabId), out var tab))
        return false;
      if (tab.Shared == allow)
        return true;
      tab.Shared = allow;
      InvalidateTabs(state);
      if (allow)
        BuildMenuSectionsSys.TabDeclared(state);
      return true;
    }

    // Success means staged. A host can register later, or revoke consent.
    public static RegistrationResult TryContributeTabSection(GameState state, string contributor, string host,
      string tabId, string id, int order, string translationKey, string fallback, IEnumerable<string> definitionIds)
    {
      var error = TabInput(state, host, tabId);
      if (error != RegistrationCode.Success)
        return new RegistrationResult(error);
      if (string.IsNullOrWhiteSpace(contributor) || contributor == host)
        return new RegistrationResult(RegistrationCode.InvalidOwner);
      if (string.IsNullOrWhiteSpace(id))
        return new RegistrationResult(RegistrationCode.InvalidSection);
      if (string.IsNullOrWhiteSpace(fallback))
        return new RegistrationResult(RegistrationCode.InvalidTitle);
      if (definitionIds == null)
        return new RegistrationResult(RegistrationCode.EmptyDefinitions);
      var ids = new List<string>();
      var unique = new HashSet<string>(StringComparer.Ordinal);
      try
      {
        foreach (var key in definitionIds)
        {
          if (string.IsNullOrWhiteSpace(key))
            return new RegistrationResult(RegistrationCode.InvalidDefinition, key);
          if (unique.Add(key))
            ids.Add(key);
        }
      }
      catch (Exception) { return new RegistrationResult(RegistrationCode.EnumerationFailed); }
      if (ids.Count == 0)
        return new RegistrationResult(RegistrationCode.EmptyDefinitions);
      var registry = shared.GetOrCreateValue(state);
      if (registry.Active.Any(peer => peer.Owner == contributor && peer.Host == host &&
          peer.Tab == tabId && peer.Section.Display.Parent?.Id == id))
        return new RegistrationResult(RegistrationCode.InvalidSection);
      var c = new Contribution
      {
        Host = host,
        Tab = tabId,
        Owner = contributor,
        Ids = ids.ToArray(),
        Section = new Section { Owner = contributor, Id = id, Order = order, Key = translationKey, Fallback = fallback }
      };
      registry.Code[c.Key] = c;
      InvalidateTabs(state);
      BuildMenuSectionsSys.TabDeclared(state);
      return new RegistrationResult(RegistrationCode.Success);
    }

    public static ContributionStatus GetContributionStatus(GameState state, string contributor, string host, string tabId, string id)
    {
      if (state == null || !shared.TryGetValue(state, out var registry))
        return ContributionStatus.Missing;
      var key = (host, tabId, contributor, id);
      if (!registry.Code.TryGetValue(key, out var c) && !registry.Json.TryGetValue(key, out c))
        return ContributionStatus.Missing;
      Tabs(state);
      if (c.Status == ContributionStatus.WaitingForHost && codeTabs.TryGetValue(state, out var hosts) &&
        hosts.TryGetValue((host, tabId), out var tab) && !tab.Shared)
        return ContributionStatus.HostClosed;
      return c.Status;
    }

    public static bool UnregisterContribution(GameState state, string contributor, string host, string tabId, string id) =>
      state != null && shared.TryGetValue(state, out var registry) &&
      Changed(state, registry.Code.Remove((host, tabId, contributor, id)));

    public static void UnregisterContributions(GameState state, string contributor)
    {
      if (state == null || !shared.TryGetValue(state, out var registry))
        return;
      foreach (var c in registry.Code.Values.Where(x => x.Owner == contributor).ToArray())
        registry.Code.Remove(c.Key);
      InvalidateTabs(state);
    }

    public static bool SetExternalTabPlacement(GameState state, string owner, string tabId,
      string targetOwner, string targetTab, bool before = false, string fallbackNative = null) =>
      state != null && codeTabs.TryGetValue(state, out var tabs) &&
      tabs.TryGetValue((owner, tabId), out var tab) &&
      Changed(state, tab.External(targetOwner, targetTab, before, fallbackNative));
  }
}

