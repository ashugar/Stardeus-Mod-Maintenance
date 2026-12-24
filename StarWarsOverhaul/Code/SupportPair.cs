using System;
using System.Collections.Generic;
using System.Linq;
using Game.Systems.Creatures;
using Game.Systems.UIUX;

namespace Game.Systems.StarWarsOverhaul
{
  // Core drains the nonstandard worker buckets during BuildWorkers. Keep
  // ownership by row identity so scenario-provided FX-7s are never changed.
  internal sealed class SupportPair
  {
    readonly GameSetupData data;
    readonly Action<StartingBeingData> select;
    readonly Action rebuild;
    StartingBeingData medic, technician;
    List<StartingBeingData> createdBucket;

    internal SupportPair(GameSetupData data, Action<StartingBeingData> select, Action rebuild)
    {
      this.data=data;
      this.select=select;
      this.rebuild=rebuild;
    }

    internal Action Snapshot()
    {
      var first=medic;
      var second=technician;
      var list=createdBucket;
      return ()=>{medic=first; technician=second; createdBucket=list;};
    }

    internal void Apply(StartingBeingData row)
    {
      if(row==null)return;
      var role=ReferenceEquals(row,medic) ? "Medical" :
        ReferenceEquals(row,technician) ? "Robotics" : null;
      if(role==null)return;
      var slots=row.Data.Mind.Jobs.JobSlots.Values;
      if(!slots.Any(slot=>!slot.IsInternal && slot.Job.Id==role))
        throw new InvalidOperationException("FX-7 support job unavailable: "+role);
      foreach(var slot in slots)
        if(!slot.IsInternal)slot.Priority=(byte)(slot.Job.Id==role ? 5 : 0);
    }

    StartingBeingData Create(Species species)
    {
      var row=new StartingBeingData {Species=species,OnClick=select,RebuildUI=rebuild};
      row.Randomize(data,false);
      return row;
    }

    internal void Reconcile(bool enabled)
    {
      if(!enabled || data.IsQuickStart)
      {
        var key=medic?.Species ?? technician?.Species;
        if(key!=null && data.StartingBeings.TryGetValue(key,out var old))
        {
          old.RemoveAll(row=>ReferenceEquals(row,medic) || ReferenceEquals(row,technician));
          if(old.Count==0 && ReferenceEquals(old,createdBucket))data.StartingBeings.Remove(key);
        }
        medic=technician=null;
        createdBucket=null;
        return;
      }

      var species=Species.Known.Values.Single(sp=>sp.Id=="MedicalAssistantFX7" && !sp.IsPet && !sp.IsBiological);
      data.StartingBeings.TryGetValue(species,out var list);
      bool keepFirst=medic!=null && list!=null && list.Contains(medic);
      bool keepSecond=technician!=null && list!=null && list.Contains(technician);
      if(keepFirst && keepSecond)return;

      var restore=Snapshot();
      try
      {
        if(!keepFirst){medic=Create(species);Apply(medic);}
        if(!keepSecond){technician=Create(species);Apply(technician);}
      }
      catch {restore();throw;}

      if(list==null)
      {
        list=createdBucket=new List<StartingBeingData>();
        data.StartingBeings.Add(species,list);
      }
      else if(!ReferenceEquals(createdBucket,list))createdBucket=null;
      if(!keepFirst)list.Add(medic);
      if(!keepSecond)list.Add(technician);
    }
  }
}
