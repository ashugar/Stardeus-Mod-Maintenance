using System;
using System.Collections.Generic;
using System.Linq;
using Game.Systems.Creatures;
using KL.Randomness;

namespace Game.Systems.StarWarsOverhaul
{
  public sealed class FactionPetFile
  {
    public string Id;
    public int SchemaVersion, PreferredPercent, OtherPercent, CorePercent;
    public FactionPetRow[] Profiles;
  }

  public sealed class FactionPetRow
  {
    public string Faction;
    public string[] Preferred;
  }

  // One instance per setup or world. Never change global pet lists, weights or bound records.
  internal sealed class PetDistribution
  {
    static readonly string[] CoreIds = { "Cat", "Dog", "Pig" };
    // Explicit opt-in keeps Rancor and future gated pets out of all random rolls.
    static readonly string[] ModIds = {
      "Bantha", "Blurrg", "Charhound", "Convor", "Eopie", "Falumpaset", "K9", "Kaadu",
      "KowakianMonkeyLizard", "Massiff", "Nexu", "Porg", "PufferPig", "Tauntaun",
      "TookaLothCat", "Varactyl", "Voorpak", "Vulptex"
    };
    static readonly string[] WeightedIds = {
      "RebelAlliance", "TradeFederation", "GalacticRepublic", "HuttCartel", "SalvagersGuild", "ImperialRemnant"
    };

    readonly Dictionary<string, Species[]> preferred = new Dictionary<string, Species[]>();
    readonly Dictionary<string, Species[]> other = new Dictionary<string, Species[]>();
    readonly Species[] core, unrestricted;
    readonly int first, second;

    internal static PetDistribution Load()
    {
      var files = The.ModLoader.LoadObjects<FactionPetFile>("Config/StarWarsOverhaul/FactionPets");
      if (files.Count != 1) throw new InvalidOperationException("Expected one SWO pet distribution");
      return new PetDistribution(files[0]);
    }

    PetDistribution(FactionPetFile file)
    {
      if (file?.Id != "SWOFactionPets" || file.SchemaVersion != 1 ||
          file.Profiles?.Length != WeightedIds.Length || file.PreferredPercent <= 0 ||
          file.OtherPercent <= 0 || file.CorePercent <= 0 ||
          (long)file.PreferredPercent + file.OtherPercent + file.CorePercent != 100)
        throw new InvalidOperationException("Invalid SWO pet distribution");
      first = file.PreferredPercent;
      second = first + file.OtherPercent;
      var byId = new Dictionary<string, Species>();
      foreach (var id in CoreIds.Concat(ModIds))
      {
        var species = Species.Known.Values.SingleOrDefault(s => s.Id == id);
        if (species == null || !species.IsPet) throw new InvalidOperationException("Missing pet species " + id);
        byId.Add(id, species);
      }
      core = CoreIds.Select(id => byId[id]).ToArray();
      unrestricted = CoreIds.Concat(ModIds).Select(id => byId[id]).ToArray();
      foreach (var row in file.Profiles)
      {
        if (row == null || !WeightedIds.Contains(row.Faction) || preferred.ContainsKey(row.Faction) ||
            row.Preferred == null || row.Preferred.Length == 0 ||
            row.Preferred.Distinct().Count() != row.Preferred.Length)
          throw new InvalidOperationException("Invalid SWO pet profile " + row?.Faction);
        var allowed = ModIds.Where(id => id != "K9" || row.Faction == "ImperialRemnant").ToArray();
        var rest = allowed.Except(row.Preferred).ToArray();
        if (rest.Length == 0 || row.Preferred.Except(allowed).Any())
          throw new InvalidOperationException("Ineligible SWO pet selection for " + row.Faction);
        preferred.Add(row.Faction, row.Preferred.Select(id => byId[id]).ToArray());
        other.Add(row.Faction, rest.Select(id => byId[id]).ToArray());
      }
    }

    internal string Summary(string id)
    {
      if(id=="SeparatistDroidArmy")return "No pets. Two support FX-7s.";
      if(!preferred.TryGetValue(id,out var group))return "Equal chance for each of 21 eligible pets";
      return first+"% " + string.Join(", ",group.Select(sp=>sp.Id=="K9"?"K-9":
        sp.Id=="KowakianMonkeyLizard"?"Kowakian Monkey-Lizard":sp.Id=="TookaLothCat"?"Tooka/Loth-cat":
        sp.Id=="PufferPig"?"Puffer Pig":sp.Id));
    }

    internal Species Pick(string factionId, Rng rng)
    {
      if (factionId == "SeparatistDroidArmy") return null;
      var pool = unrestricted;
      if (factionId != null && preferred.TryGetValue(factionId, out var favorites))
      {
        int roll = rng.Range(0, 100);
        pool = roll < first ? favorites : roll < second ? other[factionId] : core;
      }
      return pool[rng.Range(0, pool.Length)];
    }
  }
}
