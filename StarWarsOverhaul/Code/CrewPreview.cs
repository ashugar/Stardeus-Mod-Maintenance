using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Game.Systems.Creatures;
using Game.Systems.Quests;
using Game.Data;
using Game.Systems.UIUX;
using Game.Utils;
using HarmonyLib;
using KL.Randomness;

namespace Game.Systems.StarWarsOverhaul
{
  // Keep scenario counts keyed by the original species. Core reconciles and
  // consumes those slots by key, but renders and copies each individual record.
  internal sealed class CrewPreview
  {
    static readonly ConditionalWeakTable<GameSetupData,CrewPreview> sessions =
      new ConditionalWeakTable<GameSetupData,CrewPreview>();
    static object hooks;
    static bool ready;
    readonly GameSetupData data;
    readonly Action refresh;
    readonly Action clearSelection;
    readonly StartingFactionCatalog catalog;
    readonly Dictionary<string,Species[]> pool = new Dictionary<string,Species[]>();
    readonly HashSet<StartingBeingData> assigned = new HashSet<StartingBeingData>();
    StartingProfile active;
    PetDraft pets;
    internal static PetDraft Pets(GameSetupData data) =>
      data!=null && sessions.TryGetValue(data,out var s) ? s.pets : null;
    internal string PetSummary=>pets==null?null:PetRolls.Summary(data,pets.Id);
    internal void BindPets(Action<StartingBeingData> select)
    {
      if(PetRolls.Ready && select!=null)pets=new PetDraft(data,select,refresh);
    }
    bool changing;
    Species[] roster;
    Action restoreSleepers;
    static object workerHooks;
    static bool workersReady;
    static void Workers(GameSetupData ___config,ref int ___numRobots,ref int ___numDrones,ref int ___numCarriers)
    {
      if(!StartingFactionSys.IsSeparatistStart(___config))return;
      ___numRobots=1;
      ___numDrones=1;
      ___numCarriers=0;
    }

    // Let Core's own SkipForScenario path advance the two colonist lessons.
    // Never override a blocked offer, completion, repair station or main quest.
    static void Lessons(GameState __0,QuestDef __2,ref QuestOfferVerdict __result)
    {
      if(__result==QuestOfferVerdict.Give && (__2?.Id=="Tutorial/ProvideBeds" ||
          __2?.Id=="Tutorial/EstablishFoodProduction") && StartingFactionSys.DroidWorld(__0))
        __result=QuestOfferVerdict.SkipForScenario;
    }

    [SelfInit(SelfInit.Stage.CoreDefs,12)]
    static void Register()
    {
      var setup=typeof(GameSetupData);
      var stage=typeof(Game.Procgen.StartingAreaGenStage);
      var spawn=AccessTools.DeclaredMethod(stage,"BuildWorkers",new[]{typeof(int)});
      var judge=AccessTools.DeclaredMethod(typeof(QuestActivator),"Judge",new[]{typeof(GameState),typeof(QuestBools),typeof(QuestDef)});
      workersReady=judge?.ReturnType==typeof(QuestOfferVerdict) && judge.IsStatic && spawn?.ReturnType==typeof(void) && !spawn.IsStatic &&
        AccessTools.DeclaredField(stage,"config")?.FieldType==setup &&
        new[]{"numRobots","numDrones","numCarriers"}.All(n=>AccessTools.DeclaredField(stage,n)?.FieldType==typeof(int)) &&
        SeparatistContracts.Check(spawn,judge) && ProcessHookLifecycle.Ensure(ref workerHooks,"SeparatistWorkers","jleas.stardeus.starwarsoverhaul.separatistworkers",
          new MethodBase[]{spawn,judge},new[]{AccessTools.DeclaredMethod(typeof(CrewPreview),nameof(Workers)),AccessTools.DeclaredMethod(typeof(CrewPreview),nameof(Lessons))},new[]{true,false});
      if(!workersReady)ProcessHookLifecycle.SafeWarn("[StarWarsOverhaul] Separatist start unavailable. Worker or lesson contract changed.");
      var row=typeof(StartingBeingData);
      var methods=new MethodBase[]{
        AccessTools.Method(row,"Randomize",new[]{setup,typeof(bool)}),
        AccessTools.Method(typeof(StasisManifestSetup),"Reroll",new[]{setup,row}),
        AccessTools.Method(typeof(StasisManifestSetup),"RollAll",new[]{setup,typeof(Action<StartingBeingData>)})
      };
      if(methods.Any(m=>m==null))
      {
        ready=false;
        ProcessHookLifecycle.SafeWarn("[StarWarsOverhaul] Crew preview unavailable. Core setup methods missing.");
        return;
      }
      ready=ProcessHookLifecycle.Ensure(ref hooks,"StartingFactionCrew",
        "jleas.stardeus.starwarsoverhaul.startingfactioncrew",methods,
        new[]{nameof(Crew),nameof(Sleeper),nameof(Rolled)}.Select(n=>AccessTools.Method(typeof(CrewPreview),n)).ToArray(),
        new[]{true,true,false});
    }

    CrewPreview(GameSetupData setup,Action rebuild,StartingFactionCatalog options,Action clear)
    {
      data=setup; refresh=rebuild; catalog=options; clearSelection=clear;
    }

    internal static CrewPreview Attach(GameSetupData data,Action refresh,StartingFactionCatalog catalog,Action clear=null)
    {
      if(data==null || data.IsQuickStart || !ready || refresh==null)return null;
      var session=new CrewPreview(data,refresh,catalog,clear);
      sessions.Remove(data);
      sessions.Add(data,session);
      return session;
    }
    internal static void Detach(GameSetupData data)=>sessions.Remove(data);
    internal static StartingProfile GearProfile(GameSetupData data) =>
      data!=null && !data.IsQuickStart && sessions.TryGetValue(data,out var session) ? session.active : null;
    static CrewPreview Find(GameSetupData data) =>
      data!=null && !data.IsQuickStart && sessions.TryGetValue(data,out var s) &&
      !s.changing && s.active!=null ? s : null;

    void Prepare(StartingProfile next)
    {
      if(next.DroidsOnly)
      {
        if(!workersReady || pets==null || !PetRolls.Ready)throw new InvalidOperationException("Droid setup unavailable");
        roster=SeparatistRoster.Resolve();
      }
      foreach(var id in next.Families.Concat(new[]{"Human"}))
      {
        if(pool.ContainsKey(id))continue;
        var variants=catalog.Variants[id].Select(key=>Species.Known.Values.Single(s=>
          s.Id==key && s.IsBiological && s.IsHumanoid && !s.IsPet)).ToArray();
        pool.Add(id,variants);
      }
    }
    Species Pick(StartingBeingData row)
    {
      if(active==null)return pool["Human"][0];
      var rng=Rng.Unseeded;
      if(active.DroidsOnly)
      {
        int index=-1;
        if(row.IsSleeper)
        {
          foreach(var list in data.StasisSleepers.Values)
            if((index=list.IndexOf(row))>=0)break;
        }
        else if(data.StartingBeings.TryGetValue(pool["Human"][0],out var awake))index=awake.IndexOf(row);
        return SeparatistRoster.Choose(roster,index,rng);
      }
      var options=pool[active.PickFamily(rng.Range(0,1000000)/1000000d)];
      return options.Length==1?options[0]:options[rng.Range(0,options.Length)];
    }

    // Core retries jobs with false and existing Data. Keep the chosen species.
    static void Crew(StartingBeingData __instance,GameSetupData __0,bool __1)
    {
      var s=Find(__0);
      if(s==null || (__instance.Data!=null && !__1) || __instance.IsSleeper ||
         !__0.StartingBeings.TryGetValue(s.pool["Human"][0],out var slots) || !slots.Contains(__instance))return;
      __instance.Species=s.Pick(__instance);
    }
    static void Sleeper(GameSetupData __0,StartingBeingData __1)
    {
      var s=Find(__0);
      if(s==null || !__1.IsSleeper || (__1.Species.Id!="Human" && !s.assigned.Contains(__1)))return;
      __1.Species=s.Pick(__1);
      s.assigned.Add(__1);
    }
    static void Rolled(GameSetupData __0)
    {
      Pets(__0)?.Rolled();
      var s=Find(__0);
      if(s==null)return;
      s.assigned.Clear();
      // Preserve the complete native roll if any additional generation fails.
      var rows=__0.StasisSleepers.Values.SelectMany(list=>list).Where(r=>r.Species.Id=="Human")
        .Select(r=>new { Row=r, r.Species, r.Data }).ToArray();
      try
      {
        foreach(var saved in rows)StasisManifestSetup.Reroll(__0,saved.Row);
        if(s.active.DroidsOnly)s.restoreSleepers=s.pets.CaptureSleepers();
      }
      catch(Exception error)
      {
        if(s.active.DroidsOnly && s.restoreSleepers!=null)
        {
          s.restoreSleepers();
          s.assigned.Clear();
          foreach(var row in __0.StasisSleepers.Values.SelectMany(x=>x))s.assigned.Add(row);
          ProcessHookLifecycle.SafeWarn("[StarWarsOverhaul] Retained prior droid manifest. "+error.GetBaseException().Message);
          return;
        }
        foreach(var saved in rows){saved.Row.Species=saved.Species;saved.Row.Data=saved.Data;}
        s.assigned.Clear();
        ProcessHookLifecycle.SafeWarn("[StarWarsOverhaul] Retained native stasis roll. "+error.GetBaseException().Message);
      }
    }

    // Core hides the details panel on close but RebuildUI reselects the old row.
    // Keep the original refresh callback for individual support-droid updates.
    void RefreshFaction()
    {
      clearSelection?.Invoke();
      refresh();
    }

    internal bool Change(StartingProfile next)
    {
      if(changing)return false;
      var desired=next.IsDefault ? null : next;
      if(active==desired && (pets==null || pets.Id==next.Id))return true;
      var previous=active;
      var prior=assigned.ToArray();
      var undo=new List<Action>();
      changing=true;
      try
      {
        if(desired!=null)Prepare(desired);
        pets?.Change(next.Id,undo);
        if(active==desired){RefreshFaction();return true;}
        var awake=data.StartingBeings.Where(p=>p.Key.Id=="Human").SelectMany(p=>p.Value).ToArray();
        var asleep=data.StasisSleepers.Values.SelectMany(list=>list)
          .Where(row=>row.Species.Id=="Human" || assigned.Contains(row)).ToArray();
        active=desired;
        assigned.Clear();
        foreach(var row in awake.Concat(asleep))
        {
          var oldSpecies=row.Species;
          var oldData=row.Data;
          undo.Add(()=>{row.Species=oldSpecies;row.Data=oldData;});
          row.Species=Pick(row);
          if(row.IsSleeper)
          {
            if(active!=null)assigned.Add(row);
            StasisManifestSetup.Reroll(data,row);
          }
          else row.Randomize(data,false);
        }
        foreach(var row in awake)StartingCrewJobs.RerollWhileHoldingBack(data,row);
        if(next.DroidsOnly)
        {
          var missing=new List<MissingCrewJob>();
          StartingCrewJobs.FindMissing(data,missing);
          if(missing.Count>0)
          {
            foreach(var item in data.StartingBeings.Where(x=>x.Key.Id=="Robot" || x.Key.Id=="Drone").SelectMany(x=>x.Value))
            {
              var old=item.Data;
              undo.Add(()=>item.Data=old);
              StartingCrewJobs.RerollWhileHoldingBack(data,item);
            }
            StartingCrewJobs.FindMissing(data,missing);
            if(missing.Count>0)throw new InvalidOperationException("Core essential jobs missing");
          }
        }
        RefreshFaction();
        restoreSleepers=next.DroidsOnly ? pets.CaptureSleepers() : null;
        return true;
      }
      catch(Exception error)
      {
        foreach(var restore in undo)restore();
        active=previous;
        assigned.Clear();
        foreach(var row in prior)assigned.Add(row);
        if(undo.Count!=0)try{RefreshFaction();}catch{}
        ProcessHookLifecycle.SafeWarn("[StarWarsOverhaul] Crew preview reverted. "+error.GetBaseException().Message);
        return false;
      }
      finally { changing=false; }
    }
  }
}
