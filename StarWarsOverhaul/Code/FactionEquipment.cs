using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using Game.Constants;
using Game.Data;
using Game.Systems.AI;
using Game.Systems.Creatures;
using Game.Systems.Items;
using Game.Systems.UIUX;
using HarmonyLib;
using Kind=AutoUtilitiesModFramework.FrameworkHookKind;

namespace Game.Systems.StarWarsOverhaul
{
  internal static class FactionEquipment
  {
    static object hooks;
    static bool ready;
    static readonly ConditionalWeakTable<GameState,HashSet<string>> denied=new ConditionalWeakTable<GameState,HashSet<string>>();
    [ThreadStatic] static StartingProfile preview;
    internal static void Register()
    {
      try
      {
        var item=typeof(InventoryItemDef);
        var roll=AccessTools.DeclaredMethod(typeof(StartingBeingData),"Randomize",new[]{typeof(GameSetupData),typeof(bool)});
        var methods=new MethodBase[]{
          AccessTools.DeclaredMethod(item,"IsCompatibleWith",new[]{typeof(BeingData)}),
          AccessTools.DeclaredMethod(item,"IncompatibilityReason",new[]{typeof(BeingData)}),
          AccessTools.DeclaredMethod(typeof(EquipmentPolicyPickers),"IsVisible",new[]{typeof(PolicyTabContext),item}),
          AccessTools.DeclaredMethod(typeof(AIActionEquipItem),"Execute",new[]{typeof(GameState),typeof(AIAgentComp),typeof(AIGoal),typeof(long)}),
          roll,roll};
        Type[] returns={typeof(bool),typeof(string),typeof(bool),typeof(AIActionResult),typeof(void),typeof(void)};
        for(int i=0;i<methods.Length;i++)
          if(!(methods[i] is MethodInfo m) || m.ReturnType!=returns[i] || m.IsStatic!=(i==2))
            throw new MissingMethodException("Equipment target "+i);
        MethodInfo Patch(string name)=>AccessTools.DeclaredMethod(typeof(FactionEquipment),name);
        ready=ProcessHookLifecycle.Ensure(ref hooks,"FactionEquipment","jleas.stardeus.starwarsoverhaul.factionequipment",methods,
          new[]{Patch(nameof(Candidate)),Patch(nameof(Reason)),Patch(nameof(Visible)),Patch(nameof(BeforePickup)),Patch(nameof(Begin)),Patch(nameof(End))},
          new[]{Kind.Postfix,Kind.Postfix,Kind.Postfix,Kind.Prefix,Kind.Prefix,Kind.Finalizer});
        if(!ready)return;
        FactionResearch.Register();
        FactionAcquisition.Register();
        FactionCrafting.Register();
      }
      catch(Exception ex){ ProcessHookLifecycle.SafeWarn("[StarWarsOverhaul] Equipment integration incomplete "+ex.Message); }
    }
    internal static void Clear(GameState state){if(state!=null)denied.Remove(state);}
    internal static void Bind(GameState state,string id)
    {
      Clear(state);
      if(!ready || state==null || id=="None")return;
      try
      {
        var profile=FactionConstruction.For(state) ?? StartingFactionLoader.Load().Resolve(id);
        var blocked=new HashSet<string>(StringComparer.Ordinal);
        foreach(var item in InventoryItemDef.All.Values)
          if(!GearFamilies.Allows(profile,item.DefId,item.SlotId))blocked.Add(item.DefId);
        denied.Add(state,blocked);
        ProcessHookLifecycle.SafeInfo("[StarWarsOverhaul] Equipment profile "+profile.Id+" restricted definitions "+blocked.Count);
      }
      catch(Exception ex){ ProcessHookLifecycle.SafeWarn("[StarWarsOverhaul] Equipment profile unavailable "+ex.Message); }
    }
    internal static bool Active(GameState state) =>
      state!=null && !ProcessHookLifecycle.RestartRequired && denied.TryGetValue(state,out _);
    internal static bool Allows(GameState state,string id) =>
      state==null || id==null || ProcessHookLifecycle.RestartRequired || !denied.TryGetValue(state,out var set) || !set.Contains(id);

    // Restore the enclosing selection even on a failed or nested crew reroll.
    static void Begin(GameSetupData __0,out StartingProfile __state)
    {
      __state=preview;
      preview=CrewPreview.GearProfile(__0);
    }
    static void End(StartingProfile __state) { preview=__state; }
    static bool Restricted(BeingData owner,InventoryItemDef item,GameState state)
    {
      if(owner?.Mind==null || item==null || owner.IsGuest || ProcessHookLifecycle.RestartRequired)return false;
      bool allowed=preview!=null && owner.Being==null
        ? GearFamilies.Allows(preview,item.DefId,item.SlotId)
        : Allows(state,item.DefId);
      return !allowed && owner.IsPlayer;
    }
    static void Candidate(InventoryItemDef __instance,BeingData __0,ref bool __result)
    {
      if(__result && Restricted(__0,__instance,__0?.Being?.S ?? A.S))__result=false;
    }
    static void Reason(InventoryItemDef __instance,BeingData __0,ref string __result)
    {
      if(__result==null && Restricted(__0,__instance,__0?.Being?.S ?? A.S))__result=T.AdjIncompatible;
    }
    static void Visible(PolicyTabContext __0,InventoryItemDef __1,ref bool __result)
    {
      if(__result && !Allows(__0?.S,__1?.DefId))__result=false;
    }
    // Refuse stale orders before Core removes an object from storage.
    static bool BeforePickup(GameState __0,AIAgentComp __1,ref AIActionResult __result)
    {
      if(!Restricted(__1?.BeingData,__1?.BB.TargetObjData?.Item,__0))return true;
      __result=AIActionResult.Create(AIActionState.Failed,T.AdjIncompatible);
      return false;
    }
  }
}
