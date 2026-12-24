using System;
using System.Collections.Generic;
using System.Linq;
using Game.Data;
using Game.Data.Factions;
using Game.Systems.Creatures;
using Game.Systems.Naming;
using KL.Randomness;

namespace Game.Systems.StarWarsOverhaul
{
  // IDs and weights only: Species instances are resolved afresh after native reloads.
  public sealed class PopulationFamily
  {
    public string Id;
    public string[] Species;
  }

  public sealed class PopulationFactionRule
  {
    public string Faction;
    public string[] Sources;
    public string[] Families;
    public bool? AllowProtocol;
  }

  public sealed class PopulationRules
  {
    public string Id;
    public float OrganicHumanShare = 0.25f;
    public float ProtocolFractionOfSWOShare = 0.08f;
    public string[] ProtocolSources;
    public string[] RaidFactions;
    public PopulationFamily[] Families;
    public PopulationFactionRule[] FactionRules;
  }

  public static class PopulationPolicy
  {
    public static PopulationRules Rules { get; private set; }

    public static void Configure(PopulationRules rules)
    {
      if (rules == null || rules.Families == null || rules.Families.Length == 0
          || !ValidShare(rules.OrganicHumanShare) || !ValidShare(rules.ProtocolFractionOfSWOShare))
        throw new InvalidOperationException("invalid population policy");
      var ids = new HashSet<string>(StringComparer.Ordinal);
      var species = new HashSet<string>(StringComparer.Ordinal);
      foreach (var family in rules.Families)
      {
        if (family == null || string.IsNullOrEmpty(family.Id) || !ids.Add(family.Id)
            || family.Species == null || family.Species.Length == 0)
          throw new InvalidOperationException("invalid population family");
        foreach (var id in family.Species)
          if (string.IsNullOrEmpty(id) || id == "Human" || id == "ProtocolDroid" || !species.Add(id))
            throw new InvalidOperationException("invalid or repeated population species");
      }
      var knownSources = new[] { "Stasis", "Raider", "Survivor", "Event", "Capsule", "Passenger" };
      var ruleKeys = new HashSet<string>(StringComparer.Ordinal);
      if ((rules.ProtocolSources ?? Array.Empty<string>()).Any(source =>
          source != "Capsule" && source != "Passenger" && source != "Survivor"))
        throw new InvalidOperationException("unsafe Protocol source");
      foreach (var rule in rules.FactionRules ?? Array.Empty<PopulationFactionRule>())
      {
        if (rule == null || string.IsNullOrEmpty(rule.Faction) || rule.Sources == null
            || rule.Families == null || rule.Families.Any(id => !ids.Contains(id))
            || rule.Sources.Any(source => !knownSources.Contains(source)
              || !ruleKeys.Add(rule.Faction + ":" + source)))
          throw new InvalidOperationException("invalid population faction rule");
      }
      Rules = rules;
    }

    private static bool ValidShare(float value) => !float.IsNaN(value) && value >= 0f && value <= 1f;
    public static void Clear() { Rules = null; FactionPopulation.Clear(); }

    public static List<List<Species>> Eligible(string source, FactionDef faction)
    {
      var result = new List<List<Species>>();
      var rules = Rules;
      if (rules == null) return result;
      if (source == "Raider" && (faction == null || rules.RaidFactions == null
          || !rules.RaidFactions.Contains(faction.Id))) return result;
      PopulationFactionRule selected = null;
      foreach (var rule in rules.FactionRules ?? Array.Empty<PopulationFactionRule>())
        if (rule.Faction == faction?.Id && rule.Sources.Contains(source)) selected = rule;
      foreach (var family in rules.Families)
      {
        if (selected != null && !selected.Families.Contains(family.Id)) continue;
        var variants = new List<Species>();
        foreach (var id in family.Species)
          if (Find(id) is Species sp && sp.IsBiological && sp.IsHumanoid)
            variants.Add(sp);
        if (variants.Count > 0) result.Add(variants);
      }
      return result;
    }

    public static Species Choose(Species original, Rng rng, string source, FactionDef faction = null) =>
      ChooseFor(A.S, original, rng, source, faction);

    internal static Species ChooseFor(GameState state, Species original, Rng rng, string source, FactionDef faction = null)
    {
      if (Rules == null || rng == null) return original;
      var selected = FactionPopulation.Select(state, original, rng, source, faction);
      if (selected != null) return selected;
      if (original?.Id != "Human") return original;
      var families = Eligible(source, faction);
      if (families.Count == 0 || !rng.Chance(Rules.OrganicHumanShare)) return original;
      if (AllowsProtocol(source, faction) && Find("ProtocolDroid") is Species protocol
          && rng.Chance(Rules.ProtocolFractionOfSWOShare)) return protocol;
      var variants = families[rng.Range(0, families.Count)];
      return variants[rng.Range(0, variants.Count)];
    }

    public static void Redistribute(Dictionary<Species, float> pool, string source, FactionDef faction)
    {
      if (pool == null || Rules == null || !(Find("Human") is Species human)
          || !pool.TryGetValue(human, out var weight) || weight <= 0f) return;
      var families = Eligible(source, faction);
      if (families.Count == 0) return;
      var moved = weight * Rules.OrganicHumanShare;
      pool[human] = weight - moved;
      var organic = moved;
      if (AllowsProtocol(source, faction) && Find("ProtocolDroid") is Species protocol)
      {
        var robotic = moved * Rules.ProtocolFractionOfSWOShare;
        pool.TryGetValue(protocol, out var existing);
        pool[protocol] = existing + robotic;
        organic -= robotic;
      }
      foreach (var variants in families)
        foreach (var sp in variants)
        {
          pool.TryGetValue(sp, out var existing);
          pool[sp] = existing + organic / families.Count / variants.Count;
        }
    }

    public static GenBeingVars OrganicVars(Species original, BeingType type, Rng rng) =>
      new GenBeingVars(Choose(original, rng, "Event"), type);

    public static GenBeingVars CapsuleVars(Species original, BeingType type, Rng rng)
    {
      return new GenBeingVars(original?.IsPet==true ? PetRolls.Capsule(original,rng) : Choose(original, rng, "Capsule"), type);
    }

    private static bool AllowsProtocol(string source, FactionDef faction)
    {
      if (Rules.ProtocolSources == null || !Rules.ProtocolSources.Contains(source)) return false;
      foreach (var rule in Rules.FactionRules ?? Array.Empty<PopulationFactionRule>())
        if (rule.Faction == faction?.Id && rule.Sources.Contains(source) && rule.AllowProtocol == false) return false;
      return true;
    }

    private static Species Find(string id) => Species.Known.Values.FirstOrDefault(sp => sp.Id == id);
  }
}
