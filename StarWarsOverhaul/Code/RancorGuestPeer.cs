using System;
using System.Collections.Generic;
using System.Reflection;
using Game.Data;
using Game.Systems.AI.Combat;
using HarmonyLib;

namespace Game.Systems.StarWarsOverhaul
{
  // Only static methods/delegates are cached. Every result is recomputed for the
  // supplied current world, and every delegate call requires fresh patch membership.
  internal static class RancorGuestPeer
  {
    internal static readonly MethodInfo TargetMethod=AccessTools.DeclaredMethod(typeof(CombatUnit),"SetAttackTarget",new[]{typeof(CombatUnit),typeof(bool)});
    internal static readonly MethodInfo StartMethod=AccessTools.DeclaredMethod(typeof(CombatSys),"OnStartCombatBetween",new[]{typeof(CombatUnit),typeof(CombatUnit)});
    static readonly MethodInfo[] nativeTargets={TargetMethod,StartMethod};
    static readonly RancorHookRevision<Patches>[] metadata={new RancorHookRevision<Patches>(),new RancorHookRevision<Patches>()};
    static readonly Func<Patches>[] readMetadata={()=>Harmony.GetPatchInfo(TargetMethod),()=>Harmony.GetPatchInfo(StartMethod)};
    static bool TryInfo(int index,out Patches info)=>metadata[index].TryRead(readMetadata[index],out info);
    delegate void Filter(CombatUnit actor,ref CombatUnit target);
    delegate bool Start(CombatUnit actor,CombatUnit target,ref bool result);
    sealed class Query { internal Filter Call; internal Start StartCall; internal Func<GameState,object> System; internal Type SystemType; }
    static readonly Dictionary<MethodInfo,Query> queries=new Dictionary<MethodInfo,Query>();
    internal static void Prepare()
    {
      for(int i=0;i<nativeTargets.Length;i++) metadata[i].Initialize(new[]{nativeTargets[i]});
      ReviewedPatchCompatibility.PrepareSafety(TargetMethod);
      ReviewedPatchCompatibility.PrepareSafety(StartMethod);
      foreach(var target in nativeTargets)
      {
      var info=Harmony.GetPatchInfo(target); if(info==null) continue;
      foreach(var patch in info.Prefixes)
      {
        var method=patch.PatchMethod;
        if(!ReviewedPatchCompatibility.SafetyPrefix(target,patch) || queries.ContainsKey(method)) continue;
        Query query=null;
        try
        {
          var type=method.Module.Assembly.GetType("GuestDeck.GuestDeckSys",true);
          var lookup=AccessTools.DeclaredMethod(type,"For",new[]{typeof(GameState)});
          if(lookup==null || !lookup.IsStatic || lookup.ReturnType!=type) throw new InvalidOperationException("GuestDeck lookup contract changed");
          query=new Query { SystemType=type, Call=target==TargetMethod?(Filter)Delegate.CreateDelegate(typeof(Filter),method):null, StartCall=target==StartMethod?(Start)Delegate.CreateDelegate(typeof(Start),method):null, System=(Func<GameState,object>)Delegate.CreateDelegate(typeof(Func<GameState,object>),lookup) };
        }
        catch { }
        queries.Add(method,query);
      }
      }
    }
    internal static bool Allows(GameState state,CombatUnit actor,CombatUnit target)
    {
      try
      {
        for(int i=0;i<nativeTargets.Length;i++) if(!TryInfo(i,out var observed) || !ReviewedPatchCompatibility.SafetyPrefixMembership(nativeTargets[i],observed)) return false;
        for(int i=0;i<nativeTargets.Length;i++)
        {
        var native=nativeTargets[i];
        if(!TryInfo(i,out var info)) return false; if(info==null) continue;
        foreach(var patch in info.Prefixes)
        {
          // Own exact membership and all other safety targets are checked by Ready.
          if(patch.owner=="jleas.stardeus.starwarsoverhaul.rancor") continue;
          if(state==null || !ReferenceEquals(A.S,state) || !GameState.IsCurrent(state) || actor?.Agent?.Being?.IsActive!=true || target?.Agent?.Being?.IsActive!=true || !ReferenceEquals(actor.Agent.S,state) || !ReferenceEquals(target.Agent.S,state)) return false;
          if(!ReviewedPatchCompatibility.SafetyPrefix(native,patch) || !queries.TryGetValue(patch.PatchMethod,out var query) || query==null || !state.Sys.Known.TryGetValue("GuestDeckLocalSys",out var system) || system==null || system.GetType()!=query.SystemType || system.IsDeactivated || !ReferenceEquals(system.S,state) || !ReferenceEquals(query.System(state),system)) return false;
          if(native==TargetMethod) { var local=target; query.Call(actor,ref local); if(!ReferenceEquals(local,target)) return false; }
          else { bool localResult=true; if(!query.StartCall(actor,target,ref localResult) || !localResult) return false; }
        }
        }
        return true;
      }
      catch { return false; }
    }
  }
}
