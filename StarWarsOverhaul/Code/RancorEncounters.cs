using System;
using System.Collections.Generic;
using System.Linq;
using Game.Components;
using Game.Constants;
using Game.Data;
using Game.Systems.AI;
using Game.Systems.AI.Combat;
using Game.Utils;
using Game.Systems.Creatures;
using UnityEngine;

namespace Game.Systems.StarWarsOverhaul
{
  // Current-world IDs and intent only. Core owns registered armies, scheduling and saves.
  internal sealed class RancorEncounters
  {
    internal sealed class Pair
    {
      internal Being RancorBeing,OtherBeing; internal int Rancor,Other; internal bool RancorOrder,OtherOrder; internal bool Predator,Manual,Provoked,OwnTarget;
      internal long Progress,Generation,Recovery; internal int LastStun; internal float Distance=float.MaxValue;
    }
    readonly GameState state;
    readonly Dictionary<long,Pair> pairs=new Dictionary<long,Pair>();
    readonly Dictionary<int,int> participants=new Dictionary<int,int>();
    readonly object map,components,beings;
    bool restorePending=true;
    // One cue across all Rancors in this world. New world bindings start fresh.
    internal readonly RancorAlertClock AlertClock = new RancorAlertClock();
    internal bool OnlyRancorContact(CombatSys sys,int pos)
    {
      if(!SameMap || !ReferenceEquals(state.Sys.Combat,sys) || pos<=0 || !HasPairs) return false;
      bool contact=false;
      foreach(var army in sys.Armies)
      {
        if(army.IsDefeated || army.IsDisbanded || army.Faction.IsPlayer) continue;
        foreach(var unit in army.Units)
        {
          var being=unit?.Agent?.Being;
          if(being==null || !HasParticipant(being.Id)) return false;
          bool member=false;
          foreach(var pair in pairs.Values)
          {
            if(!ReferenceEquals(being,pair.RancorBeing) && !ReferenceEquals(being,pair.OtherBeing)) continue;
            if(!Identity(pair.RancorBeing,pair.OtherBeing)) continue;
            member=true;
            if(unit.PosIdx==pos) contact=true;
            break;
          }
          if(!member) return false;
        }
      }
      return contact;
    }
    readonly Dictionary<int,uint> observedOrders=new Dictionary<int,uint>();
    readonly Dictionary<long,long> retry=new Dictionary<long,long>();
    readonly long generation;
    [ThreadStatic] internal static List<Request> requests;
    internal sealed class Request { internal RancorEncounters Owner; internal CombatSys Sys; internal CombatUnit Attacker,Target; internal Pair Pair; internal bool Manual; }
    internal RancorEncounters(GameState s,long epoch) { state=s; generation=epoch; map=s.Map; components=s.Map.Components; beings=s.Map.Beings; }
    static long Key(int r,int o)=>((long)r<<32)|(uint)o;
    bool SameMap=>ReferenceEquals(map,state.Map) && ReferenceEquals(components,state.Map?.Components) && ReferenceEquals(beings,state.Map?.Beings) && GameState.IsCurrent(state);
    Being Find(int id)=>SameMap && state.Map.TryEntityById(id,out var entity) && entity is Being b && RancorHabitatSys.Physical(b,state)?b:null;
    internal bool HasParticipant(int id)=>participants.ContainsKey(id);
    internal bool HasPair(int actor,int target)=>pairs.ContainsKey(Key(actor,target)) || pairs.ContainsKey(Key(target,actor));
    internal void RequestRestore()=>restorePending=true;
    internal bool HasPairs=>pairs.Count!=0;
    internal bool PendingWork=>restorePending || HasPairs;
    void Participant(int id,int change) { participants.TryGetValue(id,out var n); n+=change; if(n<=0) participants.Remove(id); else participants[id]=n; }
    static bool Available(Being b)=>b!=null && b.IsActive && b.IsAlive && !b.IsHidden && b.Carrier==null && b.Motion!=null && !b.Motion.IsRiding && !b.Data.HasStateFlag(BeingState.Stored) && !b.Data.HasStateFlag(BeingState.InDevice) && b.AIAgent?.CombatUnit!=null && b.CanFight && !b.AIAgent.CombatUnit.IsDown;
    bool Identity(Being a,Being b)=>Available(a) && Available(b) && ReferenceEquals(a.S,state) && ReferenceEquals(b.S,state) && SameMap && RancorHabitatSys.Physical(a,state) && RancorHabitatSys.Physical(b,state);
    Pair Add(Being r,Being other,bool predator,bool manual,bool provoked)
    {
      if(!Identity(r,other) || RancorHabitatComp.For(r)==null) return null;
      long key=Key(r.Id,other.Id),now=state.Clock.Ticks;
      if(!manual && retry.TryGetValue(key,out var until) && now<until) return null;
      if(!pairs.TryGetValue(key,out var p)) { pairs[key]=p=new Pair {RancorBeing=r,OtherBeing=other,Rancor=r.Id,Other=other.Id,Generation=generation,Progress=now}; Participant(r.Id,1); Participant(other.Id,1); }
      bool newManual=manual && !p.Manual; p.Predator|=predator; p.Manual|=manual; p.Provoked|=provoked;
      if(newManual) { retry.Remove(key); p.Progress=now; }
      return p;
    }
    bool Registered(CombatUnit unit)=>unit?.Army!=null && !unit.Army.IsDefeated && !unit.Army.IsDisbanded && state.Sys.Combat.Armies.Contains(unit.Army);
    bool Valid(Pair p,bool execution=false)
    {
      if(p==null || p.Generation!=generation || !pairs.TryGetValue(Key(p.Rancor,p.Other),out var active) || !ReferenceEquals(active,p) || !ReferenceEquals(Find(p.Rancor),p.RancorBeing) || !ReferenceEquals(Find(p.Other),p.OtherBeing) || !Identity(p.RancorBeing,p.OtherBeing)) return false;
      var r=Find(p.Rancor); var other=Find(p.Other);
      if(!Registered(r.AIAgent.CombatUnit) || !Registered(other.AIAgent.CombatUnit)) return false;
      var own=RancorHabitatComp.For(r);
      if(own==null || !RancorHabitatSys.Ready(state)) return false;
      if(p.OtherOrder && ManualCurrent(p,p.Other)) return RancorGuestPeer.Allows(state,other.AIAgent.CombatUnit,r.AIAgent.CombatUnit);
      if(!RancorGuestPeer.Allows(state,r.AIAgent.CombatUnit,other.AIAgent.CombatUnit)) return false;
      if(p.RancorOrder && ManualCurrent(p,p.Rancor))
      {
        if(!own.Housing(out var manualRoom) || !manualRoom.Contains(r.PosIdx) || !manualRoom.Contains(other.PosIdx) || RancorHabitatSys.Delivering(own,other)) return false;
        return true;
      }
      if(!own.Housing(out var room) || !room.Contains(r.PosIdx) || !room.Contains(other.PosIdx) || RancorHabitatSys.Delivering(own,other)) return false;
      return (p.Predator || p.Provoked) && RancorHabitatSys.UsableAttack(r.AIAgent.CombatUnit) && (!execution || own.Conscious);
    }
    bool ManualCurrent(Pair p,int actorId)
    {
      if(actorId==p.Rancor?!p.RancorOrder:!p.OtherOrder) return false;
      var actor=Find(actorId)?.AIAgent?.CombatUnit;
      var target=Find(actorId==p.Rancor?p.Other:p.Rancor)?.AIAgent?.CombatUnit;
      return actor!=null && target!=null && !actor.IsRetaliating &&
        ((actor.IsAttackTargetForced && ReferenceEquals(actor.AttackTarget,target)) || actor.PendingForcedTargetId==target.Data.Id ||
         requests?.Any(r=>r.Manual && ReferenceEquals(r.Pair,p) && ReferenceEquals(r.Attacker,actor) && ReferenceEquals(r.Target,target))==true);
    }
    internal void Reconcile()
    {
      long now=state.Clock.Ticks;
      // Native persisted forced target IDs are actual orders; retaliation serializes no ID.
      if(restorePending)
      {
      restorePending=false;
      foreach(var b in state.Beings.Alive)
      {
        var u=b.AIAgent?.CombatUnit; if(u==null) continue;
        if(u.IsRetaliating || u.PendingForcedTargetId==0) continue;
        var target=u.AttackTarget?.Agent?.Being;
        if(target==null && u.PendingForcedTargetId!=0) target=state.Query.FindBeingData.Ask(u.PendingForcedTargetId)?.Being;
        if(target==null || (!u.IsAttackTargetForced && u.PendingForcedTargetId==0)) { observedOrders.Remove(b.Id); continue; }
        var own=RancorHabitatComp.For(b);
        if(own==null && RancorHabitatComp.For(target)==null) continue;
        if(!Identity(b,target)) continue;
        if(observedOrders.TryGetValue(b.Id,out var previous) && previous==target.Data.Id) continue;
        if(!RancorGuestPeer.Allows(state,u,target.AIAgent?.CombatUnit)) continue;
        observedOrders[b.Id]=target.Data.Id;
        if(own!=null && own.PolicyTargetDataId==target.Data.Id)
        { var restored=Add(b,target,true,false,false); if(restored!=null) restored.OwnTarget=true; }
        else if(own!=null) { var restored=Add(b,target,false,true,false); if(restored!=null) restored.RancorOrder=true; }
        else if(RancorHabitatComp.For(target)!=null) { var restored=Add(target,b,false,true,false); if(restored!=null) restored.OtherOrder=true; }
      }
      }
      foreach(var entry in pairs.ToArray())
      {
        var p=entry.Value;
        if(!Valid(p)) { var rLive=Find(p.Rancor); var oLive=Find(p.Other);
          bool nativeEnded=Identity(rLive,oLive) && (!Registered(rLive.AIAgent.CombatUnit) || !Registered(oLive.AIAgent.CombatUnit));
          End(entry.Key,p,nativeEnded); continue; }
        var r=Find(p.Rancor); var o=Find(p.Other); var ru=r.AIAgent.CombatUnit; var ou=o.AIAgent.CombatUnit;
        float distance=(r.Position-o.Position).sqrMagnitude;
        if(distance+.01f<p.Distance) { p.Distance=distance; p.Progress=now; }
        // Native stun/charge/cooldown need their ordinary recovery ticks, bounded by the
        // same 30-second window since the last genuine distance/hit progress.
        int stun=RancorHabitatSys.StunRemaining(ru);
        if(p.LastStun>stun && stun>=0) p.Recovery=now;
        p.LastStun=stun;
        if(now-Math.Max(p.Progress,p.Recovery)>=30L*Consts.TicksPerSecond) End(entry.Key,p,true);
      }
    }
    void End(long key,Pair p,bool stalled)
    {
      // Reentrant native target cleanup must see eligibility revoked immediately.
      if(pairs.Remove(key)) { Participant(p.Rancor,-1); Participant(p.Other,-1); }
      var r=Find(p.Rancor); if(!ReferenceEquals(r,p.RancorBeing)) r=null; var own=RancorHabitatComp.For(r); var u=r?.AIAgent?.CombatUnit;
      if(p.OwnTarget && ReferenceEquals(u?.AttackTarget?.Agent?.Being,p.OtherBeing)) { u.SetAttackTarget(null,true); if(own!=null) own.PolicyTargetDataId=0; }
      // Admitted conversion suppression belongs to its native frame until finalization.
      if(stalled) retry[key]=state.Clock.Ticks+(long)(10*Consts.TicksPerSecond);
    }
    internal void Predator(RancorHabitatComp own,Being target)
    {
      if(!A.IsCombatOn || !RancorHabitatSys.UsableAttack(own.Being.AIAgent.CombatUnit) || own.Being.AIAgent.DirectControl.IsUnderDirectControl || !own.TargetAllowed(target) || !Identity(own.Being,target)) return;
      var actor=own.Being.AIAgent.CombatUnit; var victim=target.AIAgent.CombatUnit;
      // A genuine manual order is never replaced by the policy's target.
      if(actor.IsAttackTargetForced && actor.AttackTarget!=null && own.PolicyTargetDataId!=actor.AttackTarget.Data.Id) return;
      var p=Add(own.Being,target,true,false,false); if(p==null) return;
      if(actor.Army==null || victim.Army==null)
      {
        var frame=new Request {Owner=this,Sys=state.Sys.Combat,Attacker=actor,Target=victim,Pair=p};
        requests??=new List<Request>(); requests.Add(frame);
        try { if(!state.Query.StartCombatBetween.Ask(actor,victim)) { End(Key(p.Rancor,p.Other),p,true); return; } }
        finally { requests.Remove(frame); }
      }
      if(!Valid(p,true) || actor.Army==null || victim.Army==null || !state.Sys.Combat.Armies.Contains(actor.Army) || !state.Sys.Combat.Armies.Contains(victim.Army)) return;
      p.OwnTarget=true; own.PolicyTargetDataId=target.Data.Id;
      actor.SetAttackTarget(victim,true);
    }
    internal Request BeginManual(CombatUnit actor,CombatUnit target)
    {
      var a=actor?.Agent?.Being; var b=target?.Agent?.Being; if(!Identity(a,b)) return null;
      var r=RancorHabitatComp.For(a)!=null?a:RancorHabitatComp.For(b)!=null?b:null;
      if(r==null || (ReferenceEquals(r,a) && !RancorHabitatComp.For(r).TargetAllowed(b))) return null;
      var p=Add(r,ReferenceEquals(r,a)?b:a,false,true,false); if(p==null) return null; p.Progress=state.Clock.Ticks; retry.Remove(Key(p.Rancor,p.Other));
      if(ReferenceEquals(r,a)) p.RancorOrder=true; else p.OtherOrder=true;
      if(ReferenceEquals(r,a)) { p.OwnTarget=false; RancorHabitatComp.For(r).PolicyTargetDataId=0; }
      var req=new Request {Owner=this,Sys=state.Sys.Combat,Attacker=actor,Target=target,Pair=p,Manual=true}; requests??=new List<Request>(); requests.Add(req); return req;
    }
    internal void Notice(CombatUnit victim,CombatUnit attacker)
    {
      var a=attacker?.Agent?.Being; var b=victim?.Agent?.Being;
      if(Identity(a,b) && RancorHabitatComp.For(a)!=null && RancorHabitatComp.For(a).TargetAllowed(b)) Add(a,b,false,false,true);
    }
    internal bool PairAllowed(CombatUnit actor,CombatUnit target)
    {
      if(actor?.Agent?.Being==null || target?.Agent?.Being==null) return false;
      var a=actor.Agent.Being; var b=target.Agent.Being;
      var own=RancorHabitatComp.For(a);
      if(own!=null) return pairs.TryGetValue(Key(a.Id,b.Id),out var p) && Valid(p,true) && own.TargetAllowed(b);
      if(RancorHabitatComp.For(b)==null || !pairs.TryGetValue(Key(b.Id,a.Id),out var response) || !Valid(response)) return false;
      return response.Provoked || (response.OtherOrder && ManualCurrent(response,actor.Agent.Being.Id));
    }
    internal bool HasCandidate(CombatUnit actor)=>HasParticipant(actor.Agent.Being.Id) && pairs.Values.Any(p=>(p.Rancor==actor.Agent.Being.Id || p.Other==actor.Agent.Being.Id) && (PairAllowed(actor,Find(p.Rancor)?.AIAgent?.CombatUnit) || PairAllowed(actor,Find(p.Other)?.AIAgent?.CombatUnit)));
    internal bool NeedsTicks()=>pairs.Values.Any(p=>Valid(p));
    internal void AttackProgress(CombatUnit actor,CombatUnit victim,bool performed)
    {
      if(!performed || actor?.Agent?.Being==null || victim?.Agent?.Being==null) return;
      int a=actor.Agent.Being.Id,b=victim.Agent.Being.Id;
      if(pairs.TryGetValue(Key(a,b),out var forward)) forward.Progress=state.Clock.Ticks;
      if(pairs.TryGetValue(Key(b,a),out var reverse)) reverse.Progress=state.Clock.Ticks;
    }
    internal bool Threat(CombatUnit actor)
    {
      float radius=Tunables.CombatFleeRadius;
      foreach(var p in pairs.Values)
      {
        var r=Find(p.Rancor)?.AIAgent?.CombatUnit; var o=Find(p.Other)?.AIAgent?.CombatUnit;
        var target=ReferenceEquals(actor,r)?o:ReferenceEquals(actor,o)?r:null;
        if(target==null || !Valid(p) || (!PairAllowed(actor,target) && !(p.Predator && ReferenceEquals(actor,o)))) continue;
        if((actor.Position-target.Position).sqrMagnitude<=radius*radius && EntityUtils.HasLineOfSightCoverFast(actor.SightPosition,target.SightPosition,0f,radius)) return true;
      }
      return false;
    }
    internal Request PrepareNative(CombatUnit actor,CombatUnit target)
    {
      var own=RancorHabitatComp.For(actor?.Agent?.Being);
      if(own==null || !A.IsCombatOn || !Identity(actor.Agent.Being,target?.Agent?.Being) || !own.TargetAllowed(target.Agent.Being) || !RancorHabitatSys.UsableAttack(actor)) return null;
      if(actor.Agent.DirectControl.IsUnderDirectControl) return null;
      var p=Add(actor.Agent.Being,target.Agent.Being,true,false,false); if(p==null) return null;
      var req=new Request {Owner=this,Sys=state.Sys.Combat,Attacker=actor,Target=target,Pair=p}; requests??=new List<Request>(); requests.Add(req); return req;
    }
    internal void Started(Request request,bool success)
    {
      if(!pairs.TryGetValue(Key(request.Pair.Rancor,request.Pair.Other),out var activePair) || !ReferenceEquals(activePair,request.Pair) || request.Pair.Generation!=generation) return;
      var actor=request.Attacker; var target=request.Target; var own=RancorHabitatComp.For(actor?.Agent?.Being);
      bool active=success && Identity(actor?.Agent?.Being,target?.Agent?.Being) && actor.Army!=null && target.Army!=null && state.Sys.Combat.Armies.Contains(actor.Army) && state.Sys.Combat.Armies.Contains(target.Army);
      if(!active) { End(Key(request.Pair.Rancor,request.Pair.Other),request.Pair,true); return; }
      if(!request.Manual && own!=null && own.TargetAllowed(target.Agent.Being)) { request.Pair.OwnTarget=true; own.PolicyTargetDataId=target.Data.Id; }
    }
    internal bool FreshRequest(CombatSys sys,CombatUnit actor,CombatUnit target)=>Identity(actor?.Agent?.Being,target?.Agent?.Being) && requests!=null && requests.Any(r=>ReferenceEquals(r.Sys,sys) && ReferenceEquals(r.Attacker,actor) && ReferenceEquals(r.Target,target) && r.Pair.Generation==generation && pairs.TryGetValue(Key(r.Pair.Rancor,r.Pair.Other),out var active) && ReferenceEquals(active,r.Pair) && (RancorHabitatComp.For(actor.Agent.Being) is RancorHabitatComp own ? own.TargetAllowed(target.Agent.Being) && RancorHabitatSys.UsableAttack(actor) : r.Manual));
    internal void DrainIfPending()
    { if(pairs.Count!=0 || retry.Count!=0 || observedOrders.Count!=0) Clear(); }
    internal void Clear(bool releaseOwned=true)
    {
      var owned=releaseOwned && pairs.Count!=0?pairs.ToArray():null;
      pairs.Clear(); participants.Clear(); retry.Clear(); observedOrders.Clear(); restorePending=true;
      if(owned!=null) foreach(var p in owned) End(p.Key,p.Value,false);
      // Request frames deliberately survive; fresh admission requires active pair membership.
    }
  }
}


