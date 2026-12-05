using System;
using System.Runtime.CompilerServices;
using Game.Data;
using Game.Systems.BodyParts;
using Game.Systems.StarWarsOverhaul;

namespace Game.Components
{
  internal enum DroidekaTraceEvent
  {
    Ready, LateReady, Tick, Movement, OrdinaryMotion, RollAccepted, RollRejected,
    FilterAccepted, FilterRejected, ApplyAccepted, ApplyRejected, Select, Changed
  }

  // Diagnostic budgets never retain their world key, a component, or a physical body.
  internal static class DroidekaTrace
  {
    private static readonly ConditionalWeakTable<GameState, Budget> worlds = new ConditionalWeakTable<GameState, Budget>();
    private static readonly ConditionalWeakTable<GameState, Budget>.CreateValueCallback create = key => new Budget();
    internal static bool Eligible(GameState state,Body body,bool moving,DroidekaTraceEvent kind=DroidekaTraceEvent.Changed)
    {
      try
      {
        if(state==null || body==null) return false;
        if(!worlds.TryGetValue(state,out var budget)) return moving;
        lock(budget)
        {
          if(budget.Closed) return false;
          for(var i=0;i<budget.Count;i++)
            if(budget.Bodies[i].Body.TryGetTarget(out var own) && ReferenceEquals(own,body))
            {
              var slot=budget.Bodies[i]; var index=(int)kind;
              return slot.Changes<7 || !slot.Summary || (index>=0 && index<12 && (slot.Reserved&(1<<index))==0);
            }
          return moving && budget.Count<2;
        }
      }
      catch { return false; }
    }

    internal static void Bootstrap(GameState state,bool late)
    {
      try
      {
        if(state==null) return;
        var budget=worlds.GetValue(state,create);
        lock(budget)
        {
          if(budget.Closed || (late ? budget.LateSeen : budget.ReadySeen)) return;
          if(late) budget.LateSeen=true; else budget.ReadySeen=true;
          ProcessHookLifecycle.SafeInfo(late
            ? "[SWO DroidekaTrace91] world OnLateReady observed; may belong to another actor; body slots reserved for movement attempts."
            : "[SWO DroidekaTrace91] world OnReady observed; may belong to another actor; body slots reserved for movement attempts.");
        }
      }
      catch { }
    }

    internal static bool TryReserve(GameState state, Body body, bool moving, DroidekaTraceEvent kind,
      ulong mask, out int number, out bool summary)
    {
      number=0; summary=false;
      try
      {
        if(state==null || body==null) return false;
        if(!worlds.TryGetValue(state,out var budget))
        {
          if(!moving) return false;
          budget=worlds.GetValue(state,create);
        }
        lock(budget)
        {
          if(budget.Closed) return false;
          BodyBudget slot=null;
          for(var i=0;i<budget.Count;i++)
            if(budget.Bodies[i].Body.TryGetTarget(out var candidate) && ReferenceEquals(candidate,body)) { slot=budget.Bodies[i]; number=i+1; break; }
          if(slot==null)
          {
            if(!moving || budget.Count==2) return false;
            number=++budget.Count; slot=new BodyBudget(body); budget.Bodies[number-1]=slot;
          }
          var index=(int)kind;
          if(index<0 || index>12) return false;
          var bit=1<<index;
          bool changed=(slot.Known&bit)==0 || slot.Masks[index]!=mask;
          slot.Known|=bit; slot.Masks[index]=mask;
          if(index<12 && (slot.Reserved&bit)==0)
          {
            slot.Reserved|=bit; slot.Lines++; return true;
          }
          if(slot.Changes>=7 && !slot.Summary) { slot.Summary=true; slot.Lines++; summary=true; return true; }
          if(!changed) return false;
          if(slot.Changes<7) { slot.Changes++; slot.Lines++; return true; }
          if(!slot.Summary) { slot.Summary=true; slot.Lines++; summary=true; return true; }
          return false;
        }
      }
      catch { return false; }
    }

    internal static void Cleanup(GameState state)
    {
      try
      {
        if(state==null || !worlds.TryGetValue(state,out var budget)) return;
        lock(budget)
        {
          if(budget.Closed) return;
          budget.Closed=true;
          for(var i=0;i<budget.Count;i++) budget.Bodies[i]=null;
          // Keep only the closed sentinel while this exact weak world key survives. Late
          // callbacks cannot reopen quotas; a new GameState gets an independent budget.
        }
      }
      catch { }
    }

    private sealed class Budget
    {
      internal readonly BodyBudget[] Bodies=new BodyBudget[2];
      internal int Count;
      internal bool Closed,ReadySeen,LateSeen;
    }
    private sealed class BodyBudget
    {
      internal readonly WeakReference<Body> Body;
      internal readonly ulong[] Masks=new ulong[13];
      internal int Reserved,Known,Changes,Lines;
      internal bool Summary;
      internal BodyBudget(Body body) { Body=new WeakReference<Body>(body); }
    }
  }
}
