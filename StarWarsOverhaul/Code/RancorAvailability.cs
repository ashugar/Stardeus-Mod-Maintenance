using System;
using System.Linq;
using System.Reflection;
using Game.Data;
using Game.Data.Economy;
using Game.Systems.Crafting;
using Game.Systems.Creatures;
using Game.Systems.Trade;
using HarmonyLib;

namespace Game.Systems.StarWarsOverhaul
{
  // Install the introduction gates before attempting the more demanding safety group.
  // Selling an existing animal stays native; blocked cloning retains its order/materials.
  internal static class RancorAvailability
  {
    const string Owner="jleas.stardeus.starwarsoverhaul.rancoravailability";
    static MethodBase[] targets;
    static MethodInfo[] callbacks;
    static readonly ReviewedPatchCompatibility.Policy[] policies={ReviewedPatchCompatibility.Policy.Stock,ReviewedPatchCompatibility.Policy.Trade,ReviewedPatchCompatibility.Policy.Craft,ReviewedPatchCompatibility.Policy.CanCraft};
    internal static MethodBase[] Targets=>targets ?? new MethodBase[0];
    internal static bool Membership()
    { if(targets==null || callbacks==null) return false; for(int i=0;i<targets.Length;i++) if(!ReviewedPatchCompatibility.Check(targets[i],callbacks[i],Owner,policies[i])) return false; return true; }
    static bool Ready(GameState s)=>Membership() && RancorHabitatSys.Ready(s);
    internal static void Ensure(ref object declaration)
    {
      var stock=AccessTools.DeclaredMethod(typeof(BeingTrade),"CanStock",new[]{typeof(GameState),typeof(Trader),typeof(Species)});
      var trade=AccessTools.DeclaredMethod(typeof(BeingTrade),"CanTrade",new[]{typeof(GameState),typeof(Trader),typeof(Species),typeof(bool)});
      var craft=AccessTools.DeclaredMethod(typeof(CraftingOrder),"ShouldStopProducing",new[]{typeof(GameState)});
      var canCraft=AccessTools.DeclaredMethod(typeof(MultiCrafterComp),"CanCraft",new[]{typeof(Craftable)});
      targets=new MethodBase[]{stock,trade,craft,canCraft};
      callbacks=new[]{"Stock","Trade","Craft","CanCraft"}.Select(n=>AccessTools.DeclaredMethod(typeof(RancorAvailability),n)).ToArray();
      for(int i=0;i<targets.Length;i++) if(!ReviewedPatchCompatibility.Prepare(targets[i],callbacks[i],Owner,policies[i])) throw new InvalidOperationException("Rancor introduction gate unavailable: "+targets[i]+"; owners="+string.Join(",",Harmony.GetPatchInfo(targets[i])?.Owners.ToArray() ?? new string[0]));
      if(!ProcessHookLifecycle.Ensure(ref declaration,"RancorAvailability",Owner,targets,callbacks,new[]{true,true,true,true})) throw new InvalidOperationException("Rancor introduction gate installation failed");
      if(!Membership()) throw new InvalidOperationException("Rancor introduction installed membership unavailable");
    }
    static bool Stock(GameState s,Species species,ref bool __result)
    {
      if(!FactionPopulation.AllowsStock(s,species) || !PetRolls.AllowsNewPet(s,species)){__result=false;return false;}
      if(species?.Id!="Rancor" || Ready(s)) return true;
      __result=false; return false;
    }
    static bool Trade(GameState s,Species species,bool selling,ref bool __result)
    { if(selling || species?.Id!="Rancor" || Ready(s)) return true; __result=false; return false; }
    static bool Craft(CraftingOrder __instance,GameState s,ref bool __result)
    { if(__instance.Demand?.Craftable?.ProductDef?.Id!="Beings/Rancor01" || Ready(s)) return true; __result=true; return false; }
    static bool CanCraft(MultiCrafterComp __instance,Craftable craftable,ref bool __result)
    { if(craftable?.ProductDef?.Id!="Beings/Rancor01" || Ready(__instance.S)) return true; __result=false; return false; }
  }
}

