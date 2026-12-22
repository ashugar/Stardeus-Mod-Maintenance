using System;
using System.Collections.Generic;
using Game.Data;
using Game.Tools;
using Game.Utils;
using KL.Utils;

namespace Game.Systems.ConstructionSections
{
  public enum RegistrationCode
  {
    Success, InvalidGameState, InvalidOwner, InvalidSection, InvalidTitle,
    EmptyDefinitions, InvalidDefinition, DefinitionConflict, EnumerationFailed, InvalidTab, DuplicateTabId, DuplicateTitle, MissingTab, InvalidSelector, InvalidSort, CatalogUnavailable, NoMatches
  }

  public sealed class RegistrationResult
  {
    public RegistrationCode Code
    {
      get;
    }
    public bool Success => Code == RegistrationCode.Success;
    public string DefinitionId
    {
      get;
    }
    public string ConflictOwner
    {
      get;
    }
    public string ConflictSection
    {
      get;
    }
    public string Message => Code == RegistrationCode.DefinitionConflict
      ? $"{DefinitionId} already belongs to {ConflictOwner}/{ConflictSection}."
      : Code.ToString();

    internal RegistrationResult(RegistrationCode code, string definition = null,
      string owner = null, string section = null)
    {
      Code = code;
      DefinitionId = definition;
      ConflictOwner = owner;
      ConflictSection = section;
    }
  }

  public enum DefinitionStatus
  {
    SupportedTab, InvalidId, Unavailable, Missing, Alias, UnsupportedTab
  }
  public enum RendererStatus
  {
    Inactive, Ready, RestartRequired, Conflict, MissingHook, Unavailable
  }

  public static partial class SectionApi
  {
    public static int ApiVersion => 4;

    public static RegistrationResult TryRegister(GameState state, string owner, string id,
      int order, string translationKey, string fallback, IEnumerable<string> definitionIds)
    {
      if (state == null)
        return RejectedClaim(null, null, new RegistrationResult(RegistrationCode.InvalidGameState));
      if (string.IsNullOrWhiteSpace(owner))
        return RejectedClaim(null, null, new RegistrationResult(RegistrationCode.InvalidOwner));
      if (string.IsNullOrWhiteSpace(id))
        return RejectedClaim(null, null, new RegistrationResult(RegistrationCode.InvalidSection));
      if (string.IsNullOrWhiteSpace(fallback))
        return RejectedClaim(null, null, new RegistrationResult(RegistrationCode.InvalidTitle));
      if (definitionIds == null)
        return RejectedClaim(null, null, new RegistrationResult(RegistrationCode.EmptyDefinitions));

      // Finish consumer enumeration before reading claims or modifying the registry.
      var ids = new HashSet<string>(StringComparer.Ordinal);
      try
      {
        foreach (var key in definitionIds)
        {
          if (string.IsNullOrWhiteSpace(key))
            return RejectedClaim(null, null, new RegistrationResult(RegistrationCode.InvalidDefinition, key));
          ids.Add(key);
        }
      }
      catch (Exception) { return RejectedClaim(null, null, new RegistrationResult(RegistrationCode.EnumerationFailed)); }
      if (ids.Count == 0)
        return RejectedClaim(null, null, new RegistrationResult(RegistrationCode.EmptyDefinitions));

      var map = worlds.GetOrCreateValue(state);
      if (ReservedParent(NativePeers(state, map, owner), id))
        return RejectedClaim(owner, id, new RegistrationResult(RegistrationCode.InvalidSection));
      foreach (var key in ids)
        if (map.TryGetValue(key, out var other) && (other.Owner != owner || other.Id != id))
          return RejectedClaim(owner, id, new RegistrationResult(RegistrationCode.DefinitionConflict, key, other.Owner, other.Id));

      Remove(map, owner, id);
      var section = new Section { Owner = owner, Id = id, Order = order, Key = translationKey, Fallback = fallback };
      foreach (var key in ids)
        map.Add(key, section);
      return new RegistrationResult(RegistrationCode.Success);
    }

    public static bool UnregisterSection(GameState state, string owner, string id) =>
      state != null && !string.IsNullOrWhiteSpace(owner) && !string.IsNullOrWhiteSpace(id) &&
      worlds.TryGetValue(state, out var map) && Remove(map, owner, id);

    // Opt in after catalog load. Never use current research or visibility as a validity test.
    public static DefinitionStatus ValidateDefinition(string id)
    {
      if (string.IsNullOrWhiteSpace(id))
        return DefinitionStatus.InvalidId;
      try
      {
        var catalog = The.Defs;
        if (catalog == null)
          return DefinitionStatus.Unavailable;
        var def = catalog.TryGet(id);
        if (def == null)
          return DefinitionStatus.Missing;
        if (!string.Equals(def.Id, id, StringComparison.Ordinal))
          return DefinitionStatus.Alias;
        return SourceSections.SupportsTab(ToolPlaceTiles.MenuTabOf(def))
          ? DefinitionStatus.SupportedTab : DefinitionStatus.UnsupportedTab;
      }
      catch (Exception) { return DefinitionStatus.Unavailable; }
    }

    public static RendererStatus GetRendererStatus(GameState state) => BuildMenuSectionsSys.Status(state);
    public static bool IsAvailable(GameState state) => GetRendererStatus(state) == RendererStatus.Ready;
  }
}

