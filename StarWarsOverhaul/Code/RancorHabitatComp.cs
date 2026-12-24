using System;
using System.Collections.Generic;
using Game.CodeGen;
using Game.Constants;
using Game.Data;
using Game.Systems.AI;
using Game.Systems.Creatures;
using Game.Systems.StarWarsOverhaul;
using Game.Utils;
using UnityEngine;
using KL.Grid;

namespace Game.Components
{
  // Only native component data persists; rooms, bowls and contact actions are derived.
  public sealed class RancorHabitatComp : BaseComponent<RancorHabitatComp>, ITickListener
  {
    internal uint PolicyTargetDataId;
    private int spawn, lastBed, lastBedId, prey;
    private long contactStart;
    private bool loaded, removed;
    private string lastWarning;
    internal string Reason { get; private set; }
    internal int BowlId { get; private set; }
    [SelfInit] private static void Register() => AddComponentPrototype(new RancorHabitatComp());
    public override void OnReady(bool wasLoaded) { removed=false; loaded=false; prey=0; }
    public override void OnLateReady(bool wasLoaded) { if(spawn==0) spawn=Being.PosIdx; loaded=true; RancorHabitatSys.RequestRestore(S); }
    public override void UpdatePosIdx(int pos,int dx,int dy)
    {
      spawn=RancorHabitatSys.ShiftAnchor(spawn,dx,dy);
      lastBed=RancorHabitatSys.ShiftAnchor(lastBed,dx,dy);
    }
    protected override void OnLoad(ComponentData data)
    { PolicyTargetDataId=(uint)data.GetLong("PolicyTargetDataId",0); spawn=data.GetInt("SpawnAnchor",0); lastBed=data.GetInt("LastValidBed",0); lastBedId=data.GetInt("LastValidBedId",0); }
    public override void OnSave()
    { var d=GetOrCreateData(); d.SetInt("Schema",2); d.SetLong("PolicyTargetDataId",PolicyTargetDataId); d.SetInt("SpawnAnchor",spawn); d.SetInt("LastValidBed",lastBed); d.SetInt("LastValidBedId",lastBedId); }
    public override void OnRemove() { removed=true; loaded=false; prey=0; }
    internal static RancorHabitatComp For(Being b) => b!=null && b.Species?.Id=="Rancor" && b.TryGetComponent<RancorHabitatComp>(out var c) ? c : null;
    internal bool InitialSynchronization(int requested,int effectiveOverride)=>!removed && !loaded && requested==Being.PosIdx && (effectiveOverride==0 || effectiveOverride==Being.PosIdx);
    internal bool External => Being.Carrier!=null || Being.Motion.IsRiding || Being.IsHidden || Being.Data.HasStateFlag(BeingState.InDevice) || Being.Data.HasStateFlag(BeingState.Stored) || Being.Data.HasStateFlag(BeingState.Expedition);
    internal bool Present => !removed && Being?.Species?.Id=="Rancor" && RancorHabitatSys.Physical(Being,S);
    internal bool Current => loaded && Present && RancorHabitatSys.Subject(this);
    internal bool Conscious => Current && !External && Being.Data.Body!=null && !Being.Data.Body.IsIncapacitated && Being.Data.Body.BodySlot?.IsUsableWithParent==true && !RancorHabitatSys.Stunned(Being.AIAgent?.CombatUnit);

    // Housing validity never depends on bowl stock. Native compatibility's sole extra
    // predicate is nonempty stock; animal eligibility is preserved explicitly here.
    internal bool Housing(out HashSet<int> room)
    {
      room=null; BowlId=0;
      if(!Current || !RancorHabitatSys.Ready(S)) { Reason="StarWarsOverhaul.RancorHabitatSuspended"; return false; }
      var areas=S.Sys.Areas;
      var bed=S.Query.FindBed.Ask(Being.Data,false);
      if(bed==null || bed.SlotFor(Being.Data)?.IsTemporary!=false || !areas.TryGetOwnBedRoom(Being.Data,out var id) || id<=0)
      { Reason="StarWarsOverhaul.RancorHabitatInvalid"; return false; }
      var cells=areas.AreaById(id);
      if(cells==null || !RancorHabitatPolicy.LargeEnough(cells.Count)) { Reason="StarWarsOverhaul.RancorHabitatInvalid"; return false; }
      int chosen=int.MaxValue;
      foreach(var pos in cells)
      {
        var tile=EntityUtils.ObjAt(pos);
        if(tile==null || !tile.TryGetComponent<PetFoodSourceComp>(out var bowl)) continue;
        bool usable=UsableBowl(bowl,cells,bed.Tile.PosIdx);
        if(usable && tile.Id<chosen) chosen=tile.Id;
      }
      if(chosen==int.MaxValue) { Reason="StarWarsOverhaul.RancorHabitatInvalid"; return false; }
      BowlId=chosen; lastBed=bed.Tile.PosIdx; lastBedId=bed.EntityId; room=cells; Reason=null; return true;
    }
    private bool UsableBowl(PetFoodSourceComp bowl,HashSet<int> cells,int anchor)
    {
      if(bowl==null || !ReferenceEquals(bowl.S,S) || !bowl.Tile.IsActive || !cells.Contains(bowl.Tile.PosIdx) || !bowl.IsAvailable || bowl.Storage==null || bowl.Slots==null || !Being.Species.IsAnimal) return false;
      foreach(var slot in bowl.Slots)
      {
        if(slot.Sides==null) { if(cells.Contains(slot.SlotPosIdx) && S.Sys.Path.IsNavigable(slot.SlotPosIdx,true) && S.Sys.Areas.CanReachGrounded(anchor,slot.SlotPosIdx)) return true; }
        else foreach(var side in slot.Sides) if(cells.Contains(side) && S.Sys.Path.IsNavigable(side,true) && S.Sys.Areas.CanReachGrounded(anchor,side)) return true;
      }
      return false;
    }
    // The room is assigned, not an individual bowl. Every current compatible native
    // bowl in that enclosure qualifies, with exact PetFoodSource/storage identity.
    // No readiness or reachability here: reject only a proven unrelated permanent
    // bed room. Unknown assignment proceeds conservatively to full BowlAllowed.
    internal bool RelatedBowl(RefillableStorageComp storage)
    {
      if(!Present || storage?.Tile==null || !ReferenceEquals(storage.S,S)) return false;
      var bed=S.Query.FindBed.Ask(Being.Data,false);
      if(bed==null || bed.SlotFor(Being.Data)?.IsTemporary!=false || !S.Sys.Areas.TryGetOwnBedRoom(Being.Data,out var id) || id<=0) return true;
      var room=S.Sys.Areas.AreaById(id); return room==null || room.Contains(storage.Tile.PosIdx);
    }
    internal bool BowlAllowed(RefillableStorageComp storage)
    {
      return storage!=null && ReferenceEquals(storage.S,S) && Housing(out var room) && storage.Tile!=null &&
        storage.Tile.TryGetComponent<PetFoodSourceComp>(out var bowl) && ReferenceEquals(bowl.Storage,storage) && UsableBowl(bowl,room,lastBed);
    }
    internal bool Allowed(int pos)
    {
      if(!Current || External || !RancorHabitatSys.Ready(S)) return false;
      if(Housing(out var room)) return room.Contains(Being.PosIdx) && room.Contains(pos);
      var anchor=lastBed!=0?lastBed:spawn;
      var a=S.Sys.Areas.AreaAt(anchor);
      if(a==null || !a.Contains(Being.PosIdx) || !a.Contains(pos)) return false;
      var p=Pos.ToVector(pos); var q=Pos.ToVector(anchor); var cur=Pos.ToVector(Being.PosIdx);
      return RancorHabitatPolicy.Local((int)p.x,(int)p.y,(int)cur.x,(int)cur.y,(int)q.x,(int)q.y,true);
    }
    internal bool TargetAllowed(Being victim)
    {
      return Conscious && victim!=null && !ReferenceEquals(victim,Being) && victim.IsActive && victim.IsAlive && !victim.IsHidden && victim.Carrier==null && !victim.Motion.IsRiding
        && RancorHabitatSys.Physical(victim,S) && RancorGuestPeer.Allows(S,Being.AIAgent?.CombatUnit,victim.AIAgent?.CombatUnit) && Housing(out var room) && room.Contains(Being.PosIdx) && room.Contains(victim.PosIdx) && !RancorHabitatSys.Delivering(this,victim);
    }
    internal bool ContactAllowed(Being target)=>Being.Data.HasAbility(AbilityIdH.Chew) && Being.Data.HasAbility(AbilityIdH.AnimalEat) && TargetAllowed(target) && target.Species.IsPet &&
      (target.Position-Being.Position).sqrMagnitude<=2.89f && S.Sys.Areas.IsSameAreaIndoors(Being.PosIdx,target.PosIdx) && S.Sys.Path.IsNavigable(target.PosIdx,true)
      && RancorHabitatSys.Contact(Being.AIAgent?.CombatUnit,Being.PosIdx,target.PosIdx);
    public void Tick(long ticks)
    {
      if(!Current) return;
      Housing(out var room);
      var warning=(External || (room!=null && !room.Contains(Being.PosIdx)))?"StarWarsOverhaul.RancorHabitatSuspended":Reason;
      if(warning!=lastWarning) { lastWarning=warning; if(warning==null) HideInfoIcon(); else ShowInfoIcon(IconId.CWarning,warning.T()); }
      if(!Conscious || room==null || !room.Contains(Being.PosIdx)) { prey=0; return; }
      var unit=Being.AIAgent?.CombatUnit;
      Being target=null,contact=null;
      foreach(var candidate in S.Beings.Alive)
      {
        if(candidate==null || !room.Contains(candidate.PosIdx) || !TargetAllowed(candidate)) continue;
        if(ContactAllowed(candidate) && (contact==null || candidate.Id<contact.Id)) contact=candidate;
        if(candidate.AIAgent?.CombatUnit==null || candidate.AIAgent.CombatUnit.IsDown) continue;
        if(target==null || (candidate.Position-Being.Position).sqrMagnitude<(target.Position-Being.Position).sqrMagnitude || ((candidate.Position-Being.Position).sqrMagnitude==(target.Position-Being.Position).sqrMagnitude && candidate.Id<target.Id)) target=candidate;
      }
      if(unit!=null && target!=null) RancorHabitatSys.Encounters(S)?.Predator(this,target);
      target=contact;
      if(target==null || !ContactAllowed(target)) { prey=0; return; }
      if(prey!=target.Id) { prey=target.Id; contactStart=ticks; return; }
      if(ticks-contactStart<Consts.TicksPerSecond) return;
      prey=0;
      if(ContactAllowed(target)) RancorHabitatSys.Consume(this,target,ticks);
    }
  }
}


