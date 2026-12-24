using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Systems.StarWarsOverhaul
{
  public sealed class StartingFactionFile
  {
    public string Id, DefaultId;
    public int SchemaVersion;
    public StartingFactionRow[] Profiles;
  }

  public sealed class StartingFactionRow
  {
    public string Id, Name, CoreId, Equipment, Population, Stasis;
    public bool? PetsAllowed;
    public string[] StructureSets, PrimaryFamilies;
    public StartingFamilyWeight[] Weights;
    public double OtherFamilyPercent;
  }

  public sealed class StartingFamilyWeight
  {
    public string Family;
    public double Weight;
  }

  // A catalogue contains no current player, game objects or mutable RNG state.
  internal sealed class StartingFactionCatalog
  {
    private static readonly Dictionary<string,string> counterparts = new Dictionary<string,string>
    {
      { "None", null }, { "RebelAlliance", "Adventurer" }, { "TradeFederation", "Capitalist" },
      { "GalacticRepublic", "OldEarth" }, { "HuttCartel", "Pirate" },
      { "SalvagersGuild", "Scavenger" }, { "ImperialRemnant", "Sentinel" },
      { "SeparatistDroidArmy", "Virus" }
    };
    internal static string ValidId(string id) => id != null && counterparts.ContainsKey(id) ? id : "None";
    private readonly Dictionary<string,StartingProfile> byId = new Dictionary<string,StartingProfile>();
    internal readonly Dictionary<string,string[]> Variants = new Dictionary<string,string[]> { {"Human", new[]{"Human"}} };
    internal IReadOnlyList<StartingProfile> Options { get; }
    internal StartingProfile Resolve(string id) =>
      id != null && byId.TryGetValue(id, out var value) ? value : byId["None"];

    internal StartingFactionCatalog(StartingFactionFile file, PopulationFamily[] families)
    {
      if (file?.Id != "SWOStartingFactions" || file.SchemaVersion != 1 || file.DefaultId != "None"
          || file.Profiles?.Length != counterparts.Count || file.Profiles[0]?.Id != "None")
        throw new InvalidOperationException("Invalid SWO starting faction header");
      var ids = new List<string> { "Human" };
      var species = new HashSet<string> { "Human" };
      foreach (var family in families ?? throw new ArgumentNullException(nameof(families)))
      {
        if (string.IsNullOrWhiteSpace(family?.Id) || ids.Contains(family.Id)
            || family.Species == null || family.Species.Length == 0
            || family.Species.Any(x => string.IsNullOrWhiteSpace(x) || !species.Add(x)))
          throw new InvalidOperationException("Invalid SWO population family");
        ids.Add(family.Id);
        Variants.Add(family.Id, family.Species.ToArray());
      }
      var menu = new List<StartingProfile>();
      foreach (var row in file.Profiles)
      {
        if (row?.Id == null || !counterparts.TryGetValue(row.Id, out var core)
            || core != row.CoreId || string.IsNullOrWhiteSpace(row.Name) || byId.ContainsKey(row.Id))
          throw new InvalidOperationException("Invalid SWO faction mapping: " + row?.Id);
        var profile = new StartingProfile(row, ids);
        byId.Add(row.Id, profile);
        menu.Add(profile);
      }
      Options = menu.AsReadOnly();
    }
  }

  internal sealed class StartingProfile
  {
    // Numeric order follows FactionIdentity.Section. Zero means unclassified.
    private static readonly string[] sections = { "", "Imperial", "Gungan", "SithOrder", "Kaminoan", "Naboo", "Genosian" };
    private readonly HashSet<int> structures = new HashSet<int> { 0 };
    private readonly HashSet<string> equipmentFamilies = new HashSet<string> { "Human" };
    private readonly Dictionary<string,double> shares = new Dictionary<string,double>();
    private readonly string[] familyIds;
    internal IReadOnlyList<string> Families => Array.AsReadOnly(familyIds);
    internal IEnumerable<string> EquipmentFamilies => equipmentFamilies.OrderBy(s => s == "Human" ? "" : s, StringComparer.Ordinal);
    private readonly double[] cumulative;
    internal string Id { get; }
    internal string CoreId { get; }
    internal string Name { get; }
    internal bool IsDefault => Id == "None";
    internal bool DroidsOnly => Id == "SeparatistDroidArmy";
    internal bool PetsAllowed => !DroidsOnly;
    internal bool DormantDroids => DroidsOnly;
    internal bool AllowsSection(int section) => IsDefault || structures.Contains(section);
    internal bool AllowsEquipment(bool weapon, string racialFamily) =>
      IsDefault || (DroidsOnly ? weapon : racialFamily == null || equipmentFamilies.Contains(racialFamily));
    internal double FamilyShare(string family) => shares.TryGetValue(family, out var v) ? v : 0;

    // Caller retains native population handling for None and the droid path for Virus.
    internal string PickFamily(double unit)
    {
      if (!(unit >= 0 && unit < 1)) throw new ArgumentOutOfRangeException(nameof(unit));
      for (int i = 0; i < cumulative.Length; i++)
        if (unit < cumulative[i]) return familyIds[i];
      throw new InvalidOperationException("No organic selection for " + Id);
    }

    internal StartingProfile(StartingFactionRow row, List<string> families)
    {
      Id = row.Id; CoreId = row.CoreId; Name = row.Name;
      void Require(bool ok) { if (!ok) throw new InvalidOperationException("Invalid SWO profile: " + Id); }
      Require(row.PetsAllowed == PetsAllowed && row.StructureSets != null && row.StructureSets.Length > 0
        && row.PrimaryFamilies != null && row.Weights != null
        && row.Population == (IsDefault ? "Default" : DroidsOnly ? "DroidsOnly" : "Weighted")
        && row.Stasis == (IsDefault ? "Default" : DroidsOnly ? "DormantDroids" : "Weighted")
        && row.Equipment == (IsDefault ? "All" : DroidsOnly ? "WeaponsOnly" : "HumanAndPrimary"));
      foreach (var key in row.StructureSets)
      {
        int section = Array.IndexOf(sections, key);
        Require(section > 0 && structures.Add(section));
      }
      Require(!IsDefault || structures.Count == sections.Length);
      var pool = new List<string>();
      double total = 0;
      foreach (var entry in row.Weights)
      {
        Require(entry != null && families.Contains(entry.Family) && !shares.ContainsKey(entry.Family)
          && entry.Weight > 0 && entry.Weight <= 100);
        pool.Add(entry.Family);
        shares.Add(entry.Family, entry.Weight);
        total += entry.Weight;
      }
      foreach (var primary in row.PrimaryFamilies)
        Require(shares.ContainsKey(primary) && equipmentFamilies.Add(primary));
      double other = row.OtherFamilyPercent;
      Require(other >= 0 && other < 100 && (Id == "SalvagersGuild" || other == 0));
      if (IsDefault || DroidsOnly) Require(pool.Count == 0);
      else Require(shares.ContainsKey("Human") && row.PrimaryFamilies.Length > 0);
      foreach (var key in pool) shares[key] = shares[key] / total * (1 - other / 100);
      if (other > 0)
      {
        var remaining = families.Where(x => !shares.ContainsKey(x)).ToArray();
        Require(remaining.Length > 0);
        foreach (var key in remaining)
        {
          shares.Add(key, other / 100 / remaining.Length);
          pool.Add(key);
        }
      }
      familyIds = pool.ToArray();
      cumulative = new double[pool.Count];
      double sum = 0;
      for (int i = 0; i < pool.Count; i++) cumulative[i] = sum += shares[pool[i]];
      if (pool.Count > 0) cumulative[pool.Count - 1] = 1;
    }
  }
}


