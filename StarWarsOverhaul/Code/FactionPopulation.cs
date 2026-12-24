using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Game.Data;
using Game.Data.Factions;
using Game.Systems.Creatures;
using KL.Randomness;

namespace Game.Systems.StarWarsOverhaul
{
  // Setup presets are already full records. Only fresh civilian rolls enter here.
  internal sealed class FactionPopulation
  {
    sealed class World
    {
      internal string Id;
      internal FactionPopulation Policy;
    }
    static ConditionalWeakTable<StartingFactionSys,World> worlds =
      new ConditionalWeakTable<StartingFactionSys,World>();
    internal static void Clear() => worlds=new ConditionalWeakTable<StartingFactionSys,World>();

    readonly StartingProfile profile;
    readonly Species[] roster;
    readonly Dictionary<string,Species[]> families=new Dictionary<string,Species[]>();
    readonly Dictionary<Species,float> weights=new Dictionary<Species,float>();
    readonly HashSet<string> permitted=new HashSet<string>();
    readonly HashSet<string> organic=new HashSet<string>();

    FactionPopulation(StartingProfile selected,StartingFactionCatalog catalog)
    {
      profile=selected;
      foreach(var variants in catalog.Variants.Values)
        foreach(var id in variants)organic.Add(id);
      if(selected.DroidsOnly)
      {
        roster=SeparatistRoster.Resolve();
        foreach(var droid in roster)weights.Add(droid,1f/roster.Length);
        return;
      }
      foreach(var family in selected.Families)
      {
        var choices=catalog.Variants[family].Select(id=>Species.Known.Values.Single(sp=>
          sp.Id==id && sp.IsBiological && sp.IsHumanoid && !sp.IsPet)).ToArray();
        families.Add(family,choices);
        foreach(var sp in choices)
        {
          weights.Add(sp,(float)(profile.FamilyShare(family)/choices.Length));
          permitted.Add(sp.Id);
        }
      }
    }

    // The game system owns the selection and survives generation retries. Read
    // the restored ID on demand, never snapshot None during system initialization.
    internal static FactionPopulation For(GameState state)
    {
      if(state==null)return null;
      try
      {
        var sys=state.Sys.Get<StartingFactionSys>("StarWarsOverhaulStartingFaction");
        if(sys==null)return null;
        var id=StartingFactionCatalog.ValidId(sys.SelectedId);
        if(id=="None" || (id=="SeparatistDroidArmy" && !sys.DroidStart))return null;
        var world=worlds.GetValue(sys,_=>new World());
        if(world.Id!=id)
        {
          world.Policy=null;
          world.Id=id;
          var catalog=StartingFactionLoader.Load();
          var selected=catalog.Resolve(id);
          if(selected.IsDefault)return null;
          world.Policy=new FactionPopulation(selected,catalog);
          ProcessHookLifecycle.SafeInfo("[StarWarsOverhaul] Civilian population active: "+id);
        }
        return world.Policy;
      }
      catch(Exception e){PopulationIntegrationSys.Warn("civilian profile",e);return null;}
    }

    // Null delegates to the existing SWO/peer selection, including its RNG use.
    internal static Species Select(GameState state,Species original,Rng rng,string source,FactionDef faction=null)
    {
      if(original==null || rng==null || original.IsPet)return null;
      switch(source)
      {
        case "Event": case "Stasis":
          // PAE can already have substituted the source Human slot here.
          if(original.Id!="Human" && original.Id!="Androids")return null;
          break;
        case "Capsule": case "Passenger":
          if(original.Id!="Human")return null;
          break;
        case "Gift":
          if(!original.IsBiological || !original.IsHumanoid)return null;
          break;
        default:return null;
      }
      var policy=For(state);
      if(policy==null)return null;
      // PAE can reserve an Android share in gifts, even for a bot-only donor.
      if(source=="Gift" && (faction==null || faction.AI>=1f ||
         (original.Id!="Androids" && !policy.organic.Contains(original.Id))))return null;
      if((source=="Gift" || source=="Passenger") &&
         (faction==null || state.Sys.Diplomacy.IsHostileTowardsPlayer(faction)))return null;
      if(policy.profile.DroidsOnly)return SeparatistRoster.Choose(policy.roster,-1,rng);
      var choices=policy.families[policy.profile.PickFamily(rng.Range(0,1000000)/1000000d)];
      return choices.Length==1 ? choices[0] : choices[rng.Range(0,choices.Length)];
    }

    internal static bool ApplySurvivors(GameState state,FactionDef faction,Dictionary<Species,float> pool)
    {
      if(pool==null || pool.Count==0 || (faction!=null && faction.AI>=1f))return false;
      var policy=For(state);
      if(policy==null || (faction!=null && A.IsCombatOn && state.Sys.Diplomacy.IsHostileTowardsPlayer(faction)))return false;
      // Combat-enabled hostile camps also call this helper. Synthetic-only
      // survivors may contain an Android share but never a native Human slot.
      if(!pool.Any(p=>p.Key.Id=="Human" && p.Value>0))return false;
      var slots=pool.Keys.Where(sp=>policy.organic.Contains(sp.Id) || sp.Id=="Androids").ToArray();
      float total=slots.Sum(sp=>pool[sp]);
      if(!(total>0) || float.IsInfinity(total))return false;
      foreach(var sp in slots)pool.Remove(sp);
      foreach(var entry in policy.weights)
      {
        pool.TryGetValue(entry.Key,out var existing);
        pool[entry.Key]=existing+total*entry.Value;
      }
      return true;
    }

    // Core also uses CanTrade(false) when selling existing crew. Filter new stock only.
    internal static bool AllowsStock(GameState state,Species species)
    {
      if(species==null || species.IsPet || !species.IsBiological || !species.IsHumanoid)return true;
      var policy=For(state);
      return policy==null || policy.permitted.Contains(species.Id);
    }
  }
}
