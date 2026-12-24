using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using AutoUtilitiesModFramework;
using Game.Data;
using Game.CodeGen;
using Game.Constants;
using Game.Scenarios;
using Game.Systems.Creatures;
using Game.Systems.UIUX;
using Game.Utils;
using HarmonyLib;
using KL.Randomness;

namespace Game.Systems.StarWarsOverhaul
{
  internal static class PetRolls
  {
    static readonly ConditionalWeakTable<object,PetDistribution> pools=new ConditionalWeakTable<object,PetDistribution>();
    static object hooks;
    internal static bool Ready {get;private set;}
    const string Army="SeparatistDroidArmy";
    static PetDistribution Pool(object context)=>pools.GetValue(context,_=>PetDistribution.Load());
    static string WorldId(GameState state)=>state?.Sys.Get<StartingFactionSys>("StarWarsOverhaulStartingFaction")?.SelectedId??"None";

    [SelfInit(SelfInit.Stage.CoreDefs,13)]
    static void Register()
    {
      var widget=typeof(GameSetupCrewWidget);
      var setup=typeof(GameSetupData);
      var row=typeof(StartingBeingData);
      var stasis=typeof(StasisManifestSetup);
      var awake=AccessTools.DeclaredMethod(widget,"ReconcilePets",new[]{typeof(int)});
      var random=AccessTools.DeclaredMethod(row,"Randomize",new[]{setup,typeof(bool)});
      var targets=new MethodBase[]{
        awake,random,
        AccessTools.DeclaredMethod(stasis,"RollAll",new[]{setup,typeof(Action<StartingBeingData>)}),
        AccessTools.DeclaredMethod(stasis,"Reroll",new[]{setup,row}),
        AccessTools.DeclaredMethod(setup,"CreateNewFor",new[]{typeof(Scenario),typeof(Rng),typeof(string)}),
        awake,awake,random,
        AccessTools.DeclaredMethod(typeof(ManifestSys),"RandomPetSpecies",new[]{typeof(Rng)})};
      var names=new[]{nameof(ReplaceDraw),nameof(ReplaceDraw),nameof(ReplaceDraw),nameof(ReplaceDraw),nameof(ReplaceDraw),
        nameof(Count),nameof(Reconciled),nameof(Randomized),nameof(Manifest)};
      var kinds=new[]{FrameworkHookKind.Transpiler,FrameworkHookKind.Transpiler,FrameworkHookKind.Transpiler,
        FrameworkHookKind.Transpiler,FrameworkHookKind.Transpiler,FrameworkHookKind.Prefix,FrameworkHookKind.Postfix,
        FrameworkHookKind.Postfix,FrameworkHookKind.Prefix};
      if(targets.Any(t=>t==null)||AccessTools.DeclaredField(widget,"data")?.FieldType!=setup)
      {
        ProcessHookLifecycle.SafeWarn("[StarWarsOverhaul] Faction pet setup unavailable. Core signatures changed.");
        return;
      }
      Ready=ProcessHookLifecycle.Ensure(ref hooks,"FactionPets","jleas.stardeus.starwarsoverhaul.factionpets",
        targets,names.Select(n=>AccessTools.DeclaredMethod(typeof(PetRolls),n)).ToArray(),kinds);
    }

    // Give each native draw its own setup object. No global current menu, no
    // changes to Species.Pets, stasis chances, saved arrays or bound records.
    static IEnumerable<CodeInstruction> ReplaceDraw(IEnumerable<CodeInstruction> instructions,MethodBase __originalMethod)
    {
      var type=__originalMethod.DeclaringType;
      bool sleeper=type==typeof(StasisManifestSetup);
      bool quick=type==typeof(GameSetupData);
      var source=sleeper
        ? AccessTools.DeclaredMethod(typeof(ManifestSys),"RandomPetSpecies",new[]{typeof(Rng),typeof(List<Species>)})
        : AccessTools.DeclaredMethod(typeof(Species),"RandomPet",new[]{typeof(Rng)});
      var codes=instructions.Select(i=>new CodeInstruction(i)).ToList();
      int index=codes.Select((op,i)=>(op,i)).Single(x=>x.op.Calls(source)).i;
      var call=codes[index];
      call.operand=AccessTools.DeclaredMethod(typeof(PetRolls),quick?nameof(Quick):sleeper?nameof(Sleeping):nameof(Awake));
      if(!quick)
      {
        var load=new CodeInstruction(type==typeof(StartingBeingData)?OpCodes.Ldarg_1:OpCodes.Ldarg_0);
        load.labels.AddRange(call.labels);call.labels.Clear();
        load.blocks.AddRange(call.blocks);call.blocks.Clear();
        codes.Insert(index,load);
        if(type==typeof(GameSetupCrewWidget))
          codes.Insert(index+1,new CodeInstruction(OpCodes.Ldfld,AccessTools.DeclaredField(type,"data")));
      }
      return codes;
    }

    internal static string Summary(GameSetupData data,string id)
    {
      try{return Pool(data).Summary(id);}
      catch(Exception ex){PopulationIntegrationSys.Warn("pet summary",ex);return "Pet preferences unavailable";}
    }

    static Species SetupPick(Rng rng,GameSetupData data)
    {
      var draft=CrewPreview.Pets(data);
      // Core requires a real temporary slot during a group roll. Rolled
      // removes it from the manifest before the UI or generation can see it.
      string id=draft==null || draft.NoPets?"None":draft.Id;
      try{return (data==null?PetDistribution.Load():Pool(data)).Pick(id,rng);}
      catch(Exception ex){PopulationIntegrationSys.Warn("pet setup",ex);return Species.Get(SpeciesIdH.Cat);}
    }
    static Species Awake(Rng rng,GameSetupData data)=>SetupPick(rng,data);
    static Species Sleeping(Rng rng,List<Species> unused,GameSetupData data)=>SetupPick(rng,data);
    static Species Quick(Rng rng)=>SetupPick(rng,null);
    static void Count(GameSetupData ___data,ref int __0)
    {
      if(CrewPreview.Pets(___data)?.NoPets==true)__0=0;
    }
    static void Reconciled(GameSetupData ___data)=>CrewPreview.Pets(___data)?.Reconcile();
    static void Randomized(StartingBeingData __instance,GameSetupData __0)=>CrewPreview.Pets(__0)?.Apply(__instance);

    static bool Manifest(ManifestSys __instance,Rng __0,ref Species __result)
    {
      if(!Ready || __instance.S==null)return true;
      try
      {
        var id=WorldId(__instance.S);
        __result=id==Army?null:Pool(__instance.S).Pick(id,__0);
        return false;
      }
      catch(Exception ex){PopulationIntegrationSys.Warn("fresh pet manifest",ex);return true;}
    }

    // Only the stock builder reaches this check. Existing listings and sales
    // use separate paths and remain intact.
    internal static bool AllowsNewPet(GameState state,Species species)
    {
      if(!Ready || state==null || species?.IsPet!=true)return true;
      try
      {
        var id=WorldId(state);
        return id!=Army && (species.Id!="K9" || id=="None" || id=="ImperialRemnant");
      }
      catch(Exception ex){PopulationIntegrationSys.Warn("pet stock",ex);return true;}
    }

    internal static Species Capsule(Species original,Rng rng)
    {
      if(!Ready || original?.IsPet!=true || A.S==null)return original;
      try
      {
        var id=WorldId(A.S);
        if(id==Army)return Species.Get(SpeciesIdH.CleaningBot);
        return Pool(A.S).Pick(id,rng);
      }
      catch(Exception ex){PopulationIntegrationSys.Warn("pet capsule",ex);return original;}
    }
  }
}
