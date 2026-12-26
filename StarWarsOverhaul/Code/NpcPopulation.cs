using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Game.Data;
using Game.Data.Factions;
using Game.Systems.AI.Combat;
using Game.Systems.Creatures;
using HarmonyLib;
using Kind=AutoUtilitiesModFramework.FrameworkHookKind;

namespace Game.Systems.StarWarsOverhaul
{
  // Only three caller sites use this scope. The shared selector also feeds gifts,
  // scripted events and other mods, which keep the existing generic SWO split.
  internal static class NpcPopulation
  {
    const string Owner="jleas.stardeus.starwarsoverhaul.npcorganic";
    static object declaration;
    // AUMF can retain the transpilers. Never re-arm a refused route on reload.
    static volatile bool refused;
    static volatile NpcPopulationState active;
    [ThreadStatic] static Dictionary<Species,float> selecting;

    sealed class NpcPopulationState
    {
      internal readonly PopulationRules Rules;
      internal readonly NpcWeights<Species> Matrix;
      internal readonly WeakReference<GameState> World;
      internal NpcPopulationState(GameState state)
      {
        World=new WeakReference<GameState>(state);
        Rules=PopulationPolicy.Rules;
        var catalog=StartingFactionLoader.Load();
        Matrix=new NpcWeights<Species>(catalog,id=>Species.Known.Values.Single(s=>
          s.Id==id && s.IsBiological && s.IsHumanoid && !s.IsPet));
      }
      internal bool Current() => ReferenceEquals(Rules,PopulationPolicy.Rules) &&
        World.TryGetTarget(out var state) && ReferenceEquals(state,A.S) && !ProcessHookLifecycle.RestartRequired;
    }

    internal static void Clear() => active=null;
    internal static bool Scoped(Dictionary<Species,float> pool) =>
      pool!=null && ReferenceEquals(pool,selecting);

    internal static void Initialize(GameState state)
    {
      Clear();
      try {
        if(refused) return;
        var selector=NpcContract.Selector();
        var info=Harmony.GetPatchInfo(selector);
        var handler=AccessTools.DeclaredMethod(typeof(PopulationIntegrationSys),"RaidPool");
        if(info==null || info.Postfixes.Count(p=>p.owner==PopulationIntegrationSys.Owner &&
            p.PatchMethod==handler)!=1 || info.Transpilers.Count!=0 ||
           info.Owners.Any(o=>o!=PopulationIntegrationSys.Owner && o!=PopulationIntegrationSys.PaeOwner) ||
           !Verified(selector)) throw new InvalidOperationException("unverified species selector or peer");
        var targets=NpcContract.Targets();
        if(targets.Length!=3 || targets.Distinct().Count()!=3)
          throw new InvalidOperationException("incomplete NPC selector targets");
        foreach(var method in targets) {
          if(!Verified(method)) throw new InvalidOperationException("changed contract "+method.Name);
          var peers=Harmony.GetPatchInfo(method);
          if(peers==null) continue;
          foreach(var p in peers.Prefixes.Concat(peers.Postfixes).Concat(peers.Finalizers).Concat(peers.Transpilers)) {
            if(p.owner==Owner) continue;
            if(method.DeclaringType==typeof(Game.Systems.Story.DerelictShipWithSurvivorsStoryEvent) &&
               p.owner==PopulationIntegrationSys.PaeOwner &&
               p.PatchMethod.DeclaringType.FullName=="ProstheticsAndroidsExpanded.Systems.AndroidSpecialPopulationScopePatch" &&
               (p.PatchMethod.Name=="Prefix" || p.PatchMethod.Name=="Finalizer")) continue;
            throw new InvalidOperationException("unexpected peer on "+method.Name);
          }
        }
        var next=new NpcPopulationState(state);
        var patch=AccessTools.DeclaredMethod(typeof(NpcPopulation),nameof(Route));
        if(!ProcessHookLifecycle.Ensure(ref declaration,"NpcOrganic",Owner,targets,
           new[]{patch,patch,patch},new[]{Kind.Transpiler,Kind.Transpiler,Kind.Transpiler})) return;
        if(refused) return;
        active=next;
        ProcessHookLifecycle.SafeInfo("[StarWarsOverhaul] NPC organic matrix active for five factions.");
      }
      catch(Exception ex) { PopulationIntegrationSys.Warn("NPC organic matrix",ex); }
    }

    static bool Verified(MethodInfo target) => target!=null &&
      NpcContract.Matches(target,PatchProcessor.GetOriginalInstructions(target).ToArray());

    static IEnumerable<CodeInstruction> Route(IEnumerable<CodeInstruction> instructions,MethodBase __originalMethod)
    {
      var code=instructions.ToArray();
      if(!NpcContract.Matches(__originalMethod,code)) {
        refused=true;
        Clear();
        ProcessHookLifecycle.SafeWarn("[StarWarsOverhaul] NPC routing refused for "+__originalMethod.Name);
        return code;
      }
      var original=NpcContract.Selector();
      var call=code.Single(i=>i.Calls(original));
      call.operand=AccessTools.DeclaredMethod(typeof(NpcPopulation),nameof(Fill));
      return code;
    }

    // Preserve the original RNG, tier, bot exclusions and peer postfixes. Defer
    // only our own generic redistribution for the exact pool on this thread.
    internal static void Fill(FactionDef faction,int tier,bool flyingOnly,
      Dictionary<Species,float> pool,HashSet<Species> except)
    {
      var current=active;
      if(flyingOnly || current==null || !current.Current() || faction==null ||
         current.Rules.RaidFactions==null || !current.Rules.RaidFactions.Contains(faction.Id)) {
        RaiderSpecies.WeightedFor(faction,tier,flyingOnly,pool,except);
        return;
      }
      var prior=selecting;
      selecting=pool;
      try { RaiderSpecies.WeightedFor(faction,tier,flyingOnly,pool,except); }
      finally { selecting=prior; }
      if(current!=active || !current.Current()) return;
      try { current.Matrix.Apply(faction.Id,pool,except,flyingOnly); }
      catch(Exception ex) { PopulationIntegrationSys.Warn("NPC organic distribution",ex); }
    }
  }
}
