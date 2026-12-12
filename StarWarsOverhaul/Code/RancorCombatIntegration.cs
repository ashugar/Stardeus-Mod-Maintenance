using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using Game.Data;
using Game.Components;
using Game.Systems.AI.Combat;
using Game.Tools;
using Game.Systems.Combat;
using HarmonyLib;

namespace Game.Systems.StarWarsOverhaul
{
  internal static class RancorCombatIntegration
  {
    internal static readonly HashSet<MethodBase> Patterns=new HashSet<MethodBase>();
    static readonly FieldInfo army=AccessTools.Field(typeof(CombatUnit),"Army");
    static readonly FieldInfo state=AccessTools.Field(typeof(CombatUnit),"State");
    static readonly MethodInfo turn=AccessTools.DeclaredMethod(typeof(CombatSys),"TurnAgainstPlayer",new[]{typeof(CombatUnit)});
    static readonly MethodInfo guest=AccessTools.DeclaredMethod(typeof(CombatSys),"TurnGuestHostile",new[]{typeof(CombatUnit)});
    static readonly MethodInfo auto=AccessTools.DeclaredMethod(typeof(CombatSys),"AutoCreateArmies",Type.EmptyTypes);
    static readonly MethodInfo shelter=AccessTools.DeclaredMethod(typeof(CombatSys),"ShelterWithCrew",new[]{typeof(CombatUnit)});
    static readonly MethodInfo quiet=AccessTools.DeclaredMethod(typeof(CombatAlerts),"ShouldEndQuietly",new[]{typeof(List<Army>),typeof(long),typeof(string).MakeByRefType()});
    static Action<CombatSys,CombatUnit> shelterCall=(Action<CombatSys,CombatUnit>)Delegate.CreateDelegate(typeof(Action<CombatSys,CombatUnit>),shelter);
    internal static bool Manual(CombatUnit target,CombatUnit cu,ref bool __result,out RancorEncounters.Request __state)
    {
      __state=null;
      bool affected=cu?.Data?.Species?.Id=="Rancor" || target?.Data?.Species?.Id=="Rancor";
      if(!affected || !RancorHabitatSys.MappedPair(cu,target)) return true;
      if(!RancorHabitatSys.DirectPair(cu,target) || !RancorGuestPeer.Allows(cu?.Agent?.S,cu,target)) { __result=false; return false; }
      __state=RancorHabitatSys.Encounters(cu?.Agent?.S)?.BeginManual(cu,target);
      if(__state!=null) return true;
      __result=false; return false;
    }
    internal static Exception ManualEnd(Exception __exception,RancorEncounters.Request __state)
    { if(__state!=null) RancorEncounters.requests?.Remove(__state); return __exception; }
    internal static bool InStart(CombatSys __instance,CombatUnit attacker,CombatUnit target,ref bool __result,out RancorEncounters.Request __state)
    {
      __state=null;
      bool affected=attacker?.Data?.Species?.Id=="Rancor" || target?.Data?.Species?.Id=="Rancor";
      if(!affected || !RancorHabitatSys.MappedPair(attacker,target)) return true;
      if(!RancorHabitatSys.DirectPair(attacker,target) || !RancorGuestPeer.Allows(__instance.S,attacker,target)) { __result=false; return false; }
      var service=RancorHabitatSys.Encounters(__instance.S);
      if(Context(__instance,attacker,target))
      {
        if(service?.FreshRequest(__instance,attacker,target)!=true) { __result=false; return false; }
        var outer=RancorEncounters.requests.Last(r=>ReferenceEquals(r.Sys,__instance) && ReferenceEquals(r.Attacker,attacker) && ReferenceEquals(r.Target,target));
        __state=new RancorEncounters.Request {Owner=outer.Owner,Sys=__instance,Attacker=attacker,Target=target,Pair=outer.Pair,Manual=outer.Manual}; RancorEncounters.requests.Add(__state); return true;
      }
      // Unrelated native initiators keep their native start semantics; only an
      // admitted real manual/response context receives the ownership exception.
      if(attacker?.Data?.Species?.Id!="Rancor") return true;
      __state=service?.PrepareNative(attacker,target);
      if(__state!=null) return true;
      __result=false; return false;
    }
    internal static void Started(RancorEncounters.Request __state,bool __result)
    { if(__state==null) return; if(!__result) __state.Owner?.Started(__state,false); else RancorHabitatSys.Encounters(__state.Sys?.S)?.Started(__state,true); }
    internal static void BeforeTick(CombatSys __instance)=>RancorHabitatSys.CombatWork(__instance.S,true)?.Reconcile();
    internal static void Noticed(CombatUnit __instance,IAttackable attacker)
    { if(attacker is CombatUnit unit && RancorHabitatSys.DirectPair(unit,__instance) && RancorHabitatComp.For(unit.Agent?.Being)!=null) RancorHabitatSys.Encounters(__instance.Agent?.S)?.Notice(__instance,unit); }
    internal static void Threat(CombatUnit __instance,ref bool __result)
    { if(!__result && RancorHabitatSys.HasParticipant(__instance)) __result=RancorHabitatSys.Encounters(__instance.Agent?.S)?.Threat(__instance)==true; }
    internal static void Performed(CombatUnit attacker,IAttackable target,bool attackPerformed)
    { if(attackPerformed && target is CombatUnit unit && RancorHabitatSys.HasPair(attacker,unit)) RancorHabitatSys.Encounters(attacker?.Agent?.S)?.AttackProgress(attacker,unit,true); }
    // Conversion suppression is an admitted call's immutable safety obligation. It
    // survives cancellation/disarm during native Interrupt; fresh attack eligibility does not.
    static bool Context(CombatSys sys,CombatUnit actor,CombatUnit target)=>RancorEncounters.requests!=null && RancorEncounters.requests.Any(r=>ReferenceEquals(r.Sys,sys) && ReferenceEquals(r.Attacker,actor) && ReferenceEquals(r.Target,target));
    static void Turn(CombatSys sys,CombatUnit target,CombatUnit actor)
    { if(!Context(sys,actor,target)) sys.TurnAgainstPlayer(target); }
    static void Guest(CombatSys sys,CombatUnit target,CombatUnit actor)
    { if(!Context(sys,actor,target)) sys.TurnGuestHostile(target); }
    static void ManualTurn(CombatSys sys,CombatUnit target,CombatUnit actor) { Turn(sys,target,actor); Admit(sys,actor,target); }
    static void ManualGuest(CombatSys sys,CombatUnit target,CombatUnit actor) { Guest(sys,target,actor); Admit(sys,actor,target); }
    static void Admit(CombatSys sys,CombatUnit actor,CombatUnit target)
    {
      if(!Context(sys,actor,target) || RancorHabitatSys.Encounters(sys?.S)?.FreshRequest(sys,actor,target)!=true) return;
      foreach(var u in new[]{actor,target}) if(u?.Army==null && u?.Agent?.Being?.IsActive==true && u.Agent.Being.CanFight && !u.IsDown && u.Data.IsProtectedGuest) shelterCall(sys,u);
    }
    static bool EndZero(int hostile,CombatSys sys)=>hostile==0 && RancorHabitatSys.CombatWork(sys?.S,false)?.NeedsTicks()!=true;
    static bool Quiet(CombatAlerts alerts,List<Army> armies,long ticks,out string why,CombatSys sys)
    {
      var result=alerts.ShouldEndQuietly(armies,ticks,out why);
      return result && RancorHabitatSys.CombatWork(sys?.S,false)?.NeedsTicks()!=true;
    }
    static bool SkipOwn(bool equal,CombatUnit actor)=>equal && (!RancorHabitatSys.HasParticipant(actor) || RancorHabitatSys.Encounters(actor?.Agent?.S)?.HasCandidate(actor)!=true);
    static CombatUnitState Candidate(CombatUnit target,CombatUnit actor)
    {
      bool same=ReferenceEquals(actor.Army,target.Army);
      var own=RancorHabitatComp.For(actor.Agent?.Being);
      bool related=RancorHabitatSys.HasPair(actor,target);
      if((own==null || !own.Present) && !related) return same?CombatUnitState.Incapacitated:target.State;
      if(own!=null && (!RancorHabitatSys.Subject(own) || !own.TargetAllowed(target.Agent?.Being))) return CombatUnitState.Incapacitated;
      if(same && (!related || RancorHabitatSys.Encounters(actor.Agent?.S)?.PairAllowed(actor,target)!=true)) return CombatUnitState.Incapacitated;
      return target.State;
    }
    static MethodInfo Own(string name)=>AccessTools.DeclaredMethod(typeof(RancorCombatIntegration),name);
    static bool LoadLocal(CodeInstruction c)=>c.opcode==OpCodes.Ldloc || c.opcode==OpCodes.Ldloc_S || c.opcode==OpCodes.Ldloc_0 || c.opcode==OpCodes.Ldloc_1 || c.opcode==OpCodes.Ldloc_2 || c.opcode==OpCodes.Ldloc_3;
    static bool IsArmyLocal(CodeInstruction c,MethodBase method)
    {
      int i=c.opcode==OpCodes.Ldloc_0?0:c.opcode==OpCodes.Ldloc_1?1:c.opcode==OpCodes.Ldloc_2?2:c.opcode==OpCodes.Ldloc_3?3:-1;
      if(c.operand is LocalBuilder b) i=b.LocalIndex;
      else if(c.operand is LocalVariableInfo v) i=v.LocalIndex;
      else if(c.operand is byte n) i=n;
      else if(c.operand is int number && LoadLocal(c)) i=number;
      var locals=method.GetMethodBody().LocalVariables; return i>=0 && i<locals.Count && locals[i].LocalType==typeof(Army);
    }
    internal static IEnumerable<CodeInstruction> Transpile(IEnumerable<CodeInstruction> instructions,MethodBase __originalMethod)
    {
      Patterns.Remove(__originalMethod); var code=instructions.ToList(); var output=new List<CodeInstruction>(); int turns=0,guests=0,admissions=0,zeros=0,quiets=0,loops=0,filters=0;
      bool start=__originalMethod.DeclaringType==typeof(CombatSys) && __originalMethod.Name=="OnStartCombatBetween";
      bool manual=__originalMethod.DeclaringType==typeof(FreeSelectCombatHandler) && __originalMethod.Name=="SetAttackTarget";
      bool tick=__originalMethod.DeclaringType==typeof(CombatSys) && __originalMethod.Name=="OnTick";
      bool selector=__originalMethod.DeclaringType==typeof(CombatUnit) && (__originalMethod.Name=="SelectBestAttackTarget" || __originalMethod.Name=="SelectAdjacentMeleeTarget");
      if((!start && !tick && !selector && !manual) || (!manual && (!__originalMethod.IsPrivate || __originalMethod.IsStatic))) throw new InvalidOperationException("unexpected native combat integration target");
      for(int i=0;i<code.Count;i++)
      {
        var c=code[i];
        if((start || manual) && (c.Calls(turn) || c.Calls(guest)))
        {
          if(i<2 || (start && (code[i-2].opcode!=OpCodes.Ldarg_0 || code[i-1].opcode!=OpCodes.Ldarg_2)) || c.labels.Count!=0 || c.blocks.Count!=0) throw new InvalidOperationException("native conversion call shape changed");
          output.Add(new CodeInstruction(manual?OpCodes.Ldarg_2:OpCodes.Ldarg_1));
          output.Add(new CodeInstruction(OpCodes.Call,Own(manual?(c.Calls(turn)?nameof(ManualTurn):nameof(ManualGuest)):(c.Calls(turn)?nameof(Turn):nameof(Guest)))));
          if(c.Calls(turn)) turns++; else guests++; continue;
        }
        if(start && c.Calls(auto))
        {
          output.Add(c); output.Add(new CodeInstruction(OpCodes.Ldarg_0)); output.Add(new CodeInstruction(OpCodes.Ldarg_1)); output.Add(new CodeInstruction(OpCodes.Ldarg_2)); output.Add(new CodeInstruction(OpCodes.Call,Own(nameof(Admit)))); admissions++; continue;
        }
        // Select only the zero-hostile load/branch preceding the *separate* one-army/
        // no-computer branch; preserve its original false target and the other decision.
        if(tick && i+4<code.Count && c.opcode==OpCodes.Ldloc_1 && (code[i+1].opcode==OpCodes.Brfalse_S || code[i+1].opcode==OpCodes.Brfalse)
          && LoadLocal(code[i+2]) && code[i+3].opcode==OpCodes.Ldc_I4_1 && (code[i+4].opcode==OpCodes.Bne_Un || code[i+4].opcode==OpCodes.Bne_Un_S))
        {
          output.Add(c); output.Add(new CodeInstruction(OpCodes.Ldarg_0)); output.Add(new CodeInstruction(OpCodes.Call,Own(nameof(EndZero))));
          var branch=new CodeInstruction(OpCodes.Brtrue,code[i+1].operand); branch.labels.AddRange(code[i+1].labels); branch.blocks.AddRange(code[i+1].blocks); output.Add(branch); i++; zeros++; continue;
        }
        if(tick && c.Calls(quiet))
        { if(c.labels.Count!=0 || c.blocks.Count!=0) throw new InvalidOperationException("quiet-call branch entry changed"); output.Add(new CodeInstruction(OpCodes.Ldarg_0)); output.Add(new CodeInstruction(OpCodes.Call,Own(nameof(Quiet)))); quiets++; continue; }
        if(selector && (c.opcode==OpCodes.Beq || c.opcode==OpCodes.Beq_S || c.opcode==OpCodes.Bne_Un || c.opcode==OpCodes.Bne_Un_S) && i>=2)
        {
          bool comparison=IsArmyLocal(code[i-1],__originalMethod) && IsArmyLocal(code[i-2],__originalMethod) ||
            (i>=3 && code[i-1].LoadsField(army) && code[i-2].opcode==OpCodes.Ldarg_0 && IsArmyLocal(code[i-3],__originalMethod));
          if(comparison) { if(c.labels.Count!=0 || c.blocks.Count!=0) throw new InvalidOperationException("army comparison branch entry changed"); output.Add(new CodeInstruction(OpCodes.Ceq)); output.Add(new CodeInstruction(OpCodes.Ldarg_0)); output.Add(new CodeInstruction(OpCodes.Call,Own(nameof(SkipOwn)))); output.Add(new CodeInstruction(c.opcode==OpCodes.Beq || c.opcode==OpCodes.Beq_S?OpCodes.Brtrue:OpCodes.Brfalse,c.operand)); loops++; continue; }
        }
        if(selector && c.LoadsField(state) && i>0 && LoadLocal(code[i-1]))
        { if(c.labels.Count!=0 || c.blocks.Count!=0) throw new InvalidOperationException("candidate filter branch entry changed"); output.Add(new CodeInstruction(OpCodes.Ldarg_0)); output.Add(new CodeInstruction(OpCodes.Call,Own(nameof(Candidate)))); filters++; continue; }
        output.Add(c);
      }
      if(manual && (turns!=1 || guests!=1) || start && (turns!=1 || guests!=1 || admissions!=1) || tick && (zeros!=1 || quiets!=1) || selector && (loops!=1 || filters!=1))
        throw new InvalidOperationException($"native combat seams changed: {turns}/{guests}/{admissions}/{zeros}/{quiets}/{loops}/{filters}");
      Patterns.Add(__originalMethod); return output;
    }
  }
}


