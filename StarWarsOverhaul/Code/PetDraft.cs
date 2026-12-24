using System;
using System.Collections.Generic;
using System.Linq;
using Game.Systems.UIUX;
using Game.Systems.Creatures;

namespace Game.Systems.StarWarsOverhaul
{
  // Only live while editing a new setup. No saved roster or creature is touched.
  internal sealed class PetDraft
  {
    readonly GameSetupData data;
    readonly SupportPair supports;
    readonly Action<StartingBeingData> select;
    readonly Action rebuild;
    Action restoreWorkers;
    readonly List<Action> restoreSlots=new List<Action>();
    internal string Id {get; private set;}="None";
    internal bool NoPets=>Id=="SeparatistDroidArmy";

    internal PetDraft(GameSetupData data,Action<StartingBeingData> select,Action refresh)
    {
      this.data=data;
      this.select=select;
      rebuild=refresh;
      supports=new SupportPair(data,select,refresh);
    }

    internal void Apply(StartingBeingData row)=>supports.Apply(row);
    internal void Reconcile()
    {
      supports.Reconcile(NoPets);
      if(!NoPets || data.IsQuickStart)return;
      var crew=data.StartingBeings;
      foreach(var key in new[]{"Robot","Drone","Carrier"})
      {
        var species=SeparatistRoster.Droid(key);
        if(key=="Carrier"){crew.Remove(species);continue;}
        if(!crew.TryGetValue(species,out var list))crew.Add(species,list=new List<StartingBeingData>());
        if(list.Count>1)list.RemoveRange(1,list.Count-1);
        if(list.Count!=0)continue;
        var row=new StartingBeingData{Species=species,OnClick=select,RebuildUI=rebuild};
        row.Randomize(data,false);
        list.Add(row);
        StartingCrewJobs.RerollWhileHoldingBack(data,row);
      }
    }

    // Keep the user's original worker records when switching away. Randomize All
    // clears StartingBeings first and invalidates that snapshot.
    void SaveWorkers()
    {
      var crew=data.StartingBeings;
      var keys=new[]{"Robot","Drone","Carrier"}.Select(SeparatistRoster.Droid).ToArray();
      var saved=keys.Where(crew.ContainsKey).ToDictionary(k=>k,k=>crew[k].ToArray());
      // Core replaces Data on a job reroll. Give the preview its own rows
      // without rolling a new identity unless Core actually requires one.
      foreach(var entry in saved)
      {
        if(entry.Key.Id=="Carrier" || entry.Value.Length==0)continue;
        var original=entry.Value[0];
        crew[entry.Key]=new List<StartingBeingData>{
          new StartingBeingData{
            Species=original.Species, Data=original.Data, IsSleeper=original.IsSleeper,
            OnClick=original.OnClick, RebuildUI=original.RebuildUI
          }
        };
      }
      restoreWorkers=()=>{
        foreach(var key in keys)crew.Remove(key);
        foreach(var entry in saved)crew.Add(entry.Key,entry.Value.ToList());
      };
    }

    internal Action CaptureSleepers()
    {
      var arrays=data.StasisSleepers.ToArray();
      var removed=restoreSlots.ToArray();
      return ()=>{
        data.StasisSleepers.Clear();
        foreach(var item in arrays)data.StasisSleepers.Add(item.Key,item.Value);
        restoreSlots.Clear();
        restoreSlots.AddRange(removed);
      };
    }

    // Each scenario manifest can have a different random pet count. Keep
    // the removed slots outside the setup until another faction needs them.
    internal void Rolled()
    {
      restoreSlots.Clear();
      if(!NoPets)return;
      if(data.StartingBeings.Count==0)restoreWorkers=null;
      foreach(var list in data.StasisSleepers.Values)
      {
        var slots=list.Where(row=>row.Species.IsPet).ToArray();
        if(slots.Length==0)continue;
        list.RemoveAll(row=>row.Species.IsPet);
        restoreSlots.Add(()=>list.AddRange(slots));
      }
    }

    internal void Change(string id,List<Action> undo)
    {
      if(id==Id)return;
      var old=Id;
      var oldWorkers=restoreWorkers;
      var previous=restoreSlots.ToArray();
      var restorePair=supports.Snapshot();
      var buckets=data.StartingBeings.ToArray();
      var lists=buckets.Select(kv=>kv.Value).Concat(data.StasisSleepers.Values).ToArray();
      var contents=lists.Select(list=>list.ToArray()).ToArray();
      undo.Add(()=>{
        Id=old; restoreWorkers=oldWorkers;
        restorePair();
        restoreSlots.Clear();
        restoreSlots.AddRange(previous);
        data.StartingBeings.Clear();
        foreach(var kv in buckets)data.StartingBeings.Add(kv.Key,kv.Value);
        for(int i=0;i<lists.Length;i++){lists[i].Clear();lists[i].AddRange(contents[i]);}
      });
      if(NoPets)
      {
        if(restoreWorkers!=null)restoreWorkers();
        else foreach(var key in new[]{"Robot","Drone","Carrier"})data.StartingBeings.Remove(SeparatistRoster.Droid(key));
        restoreWorkers=null;
      }
      Id=id;
      if(NoPets)SaveWorkers();
      foreach(var restore in previous)restore();
      restoreSlots.Clear();
      // Core's RebuildUI reconciles awake pets to the current modifier count.
      foreach(var kv in buckets)if(kv.Key.IsPet)kv.Value.Clear();
      if(NoPets)Rolled();
      else foreach(var list in data.StasisSleepers.Values)
        foreach(var row in list.Where(r=>r.Species.IsPet))
        {
          var species=row.Species;
          var record=row.Data;
          undo.Add(()=>{row.Species=species;row.Data=record;});
          StasisManifestSetup.Reroll(data,row);
        }
      Reconcile();
    }
  }
}
