using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using Game.Constants;
using Game.Systems.AI.Combat;
using Game.UI;
using HarmonyLib;
using AutoUtilitiesModFramework;

namespace Game.Systems.StarWarsOverhaul
{
  internal sealed class RancorAlertClock
  {
    long? last;
    internal bool Allow(long now)
    {
      if(last.HasValue && now>=last.Value && now-last.Value<Consts.TicksPer5Minutes) return false;
      last=now;
      return true;
    }
  }

  internal static class RancorAlert
  {
    const string Owner="jleas.stardeus.starwarsoverhaul.rancoralert";
    static object declaration;
    static bool armed, matched, warned;
    struct Scope { internal CombatSys System; internal int Position; }
    [ThreadStatic] static Scope current;

    internal static void Install()
    {
      armed=false;
      try
      {
#if STARDEUS_1_0_OR_NEWER
        var alert=AccessTools.DeclaredMethod(typeof(CombatSys),"RaiseCombatAlert",new[]{typeof(int),typeof(bool)});
#else
        var alert=AccessTools.DeclaredMethod(typeof(CombatSys),"RaiseCombatAlert",new[]{typeof(int)});
#endif
        var cue=AccessTools.DeclaredMethod(typeof(CombatSys),"PlayRaidSound",Type.EmptyTypes);
        if(alert?.ReturnType!=typeof(void) || cue?.ReturnType!=typeof(void) || alert.IsStatic || cue.IsStatic ||
           !ProcessHookLifecycle.Compatible(alert,Owner) || !ProcessHookLifecycle.Compatible(cue,Owner))
          throw new InvalidOperationException("unrecognized combat alert hooks");
#if STARDEUS_1_0_OR_NEWER
        if(!Matches(alert,PatchProcessor.GetOriginalInstructions(alert).ToArray()) ||
           !Matches(cue,PatchProcessor.GetOriginalInstructions(cue).ToArray()))
          throw new InvalidOperationException("combat alert audio flow changed");
#endif
        MethodInfo Handler(string name)=>AccessTools.DeclaredMethod(typeof(RancorAlert),name);
        armed=ProcessHookLifecycle.Ensure(ref declaration,"RancorAlert",Owner,
          new MethodBase[]{alert,alert,cue},new[]{Handler(nameof(Begin)),Handler(nameof(End)),Handler(nameof(Rewrite))},
          new[]{FrameworkHookKind.Prefix,FrameworkHookKind.Finalizer,FrameworkHookKind.Transpiler}) && matched;
        if(!armed) Warn("sound call not verified");
        else ProcessHookLifecycle.SafeInfo("[StarWarsOverhaul] Rancor combat sound cooldown armed (5 game minutes).");
      }
      catch(Exception ex){ Warn(ex.Message); }
    }
    static void Warn(string reason)
    {
      if(warned)return;
      warned=true;
      ProcessHookLifecycle.SafeWarn("[StarWarsOverhaul] Rancor alert using native audio: "+reason);
    }
    static void Begin(CombatSys __instance,int __0,out Scope __state)
    {
      __state=current;
      current=new Scope{System=__instance,Position=__0};
    }
    static void End(Scope __state) { current=__state; }

#if STARDEUS_1_0_OR_NEWER
    static bool Jump(CodeInstruction op,CodeInstruction to,bool onTrue=false) =>
      (onTrue ? op.opcode==OpCodes.Brtrue || op.opcode==OpCodes.Brtrue_S :
        op.opcode==OpCodes.Brfalse || op.opcode==OpCodes.Brfalse_S) &&
      op.operand is Label dest && to.labels.Contains(dest);

    static int Slot(CodeInstruction op)
    {
      var c=op.opcode;
      if(c==OpCodes.Ldloc_0 || c==OpCodes.Stloc_0) return 0;
      if(c==OpCodes.Ldloc_1 || c==OpCodes.Stloc_1) return 1;
      if(c==OpCodes.Ldloc_2 || c==OpCodes.Stloc_2) return 2;
      if(c==OpCodes.Ldloc_3 || c==OpCodes.Stloc_3) return 3;
      return op.operand is LocalVariableInfo v ? v.LocalIndex : op.operand is byte b ? b : -1;
    }

    // The prefix only captures enemyPos. Core keeps byOrder and its native
    // notification/voice behavior. Raid and restored alerts lack this scope.
    internal static bool Matches(MethodBase target,CodeInstruction[] code)
    {
      if(target==null || target.IsStatic || target.IsGenericMethod || target.DeclaringType!=typeof(CombatSys) ||
         !(target is MethodInfo method) || method.ReturnType!=typeof(void) ||
         code==null || code.Any(i=>i==null || i.blocks.Count!=0 || (i.opcode==OpCodes.Nop && i.labels.Count!=0)))
        return false;
      var c=code.Where(i=>i.opcode!=OpCodes.Nop).ToArray();
      MethodInfo Find(string name,params Type[] args)=>AccessTools.DeclaredMethod(typeof(CombatSys),name,args);
      var cue=Find("PlayRaidSound");
      if(Equals(target,cue)) return SoundContract(c) && method.GetParameters().Length==0;
      if(!Equals(target,Find("RaiseCombatAlert",typeof(int),typeof(bool))))return false;
      var alerts=AccessTools.DeclaredField(typeof(CombatSys),"alerts");
      var stage=AccessTools.DeclaredField(typeof(CombatAlerts),nameof(CombatAlerts.Stage));
      var hide=Find("HidesHostileAlerts");
      var show=Find("ShowHostileEvent",typeof(bool),typeof(int),typeof(bool),typeof(bool));
      if(alerts?.FieldType!=typeof(CombatAlerts) || alerts.IsStatic || stage?.FieldType!=typeof(HostileAlert) ||
         stage.IsStatic || hide?.ReturnType!=typeof(bool) || hide.IsStatic || cue?.ReturnType!=typeof(void) ||
         cue.IsStatic || show?.ReturnType!=typeof(void) || show.IsStatic || c.Count(i=>i.Calls(cue))!=1 ||
         c.Count(i=>i.Calls(show))!=1 || c.Count(i=>i.Calls(hide))!=1)return false;
      int at=Array.FindIndex(c,i=>i.Calls(cue));
      if(at<17 || at+6>=c.Length)return false;
      int quiet=Slot(c[at-12]);
      return quiet>=0 && c[at-17].IsLdarg(0) && c[at-16].LoadsField(alerts) && c[at-15].LoadsField(stage) &&
        c[at-14].LoadsConstant((int)HostileAlert.Quiet) && c[at-13].opcode==OpCodes.Ceq && c[at-12].IsStloc() &&
        c[at-11].IsLdarg(0) && c[at-10].LoadsField(alerts) && c[at-9].LoadsConstant((int)HostileAlert.InCombat) &&
        c[at-8].StoresField(stage) && c[at-7].IsLdarg(0) && c[at-6].Calls(hide) &&
        Jump(c[at-5],c[at-3]) && c[at-4].opcode==OpCodes.Ret &&
        c[at-3].IsLdloc() && Slot(c[at-3])==quiet && Jump(c[at-2],c[at+1]) &&
        c[at-1].IsLdarg(0) && c[at+1].IsLdarg(0) && c[at+2].LoadsConstant(1) &&
        c[at+3].IsLdarg(1) && c[at+4].IsLdloc() && Slot(c[at+4])==quiet &&
        c[at+5].IsLdarg(2) && c[at+6].Calls(show) &&
        !c.Skip(at-16).Take(23).Any(i=>i.labels.Count!=0 && i!=c[at-3] && i!=c[at+1]);
    }

    static bool SoundContract(CodeInstruction[] c)
    {
      var demo=AccessTools.DeclaredField(typeof(G),nameof(G.IsDemoMode));
      var play=AccessTools.DeclaredMethod(typeof(UISounds),"Play",new[]{typeof(string),typeof(float)});
      if(demo?.FieldType!=typeof(bool) || !demo.IsStatic || play?.ReturnType!=typeof(void) ||
         !play.IsStatic || c.Count(i=>i.Calls(play))!=1)return false;
      int at=Array.FindIndex(c,i=>i.Calls(play));
      return at>=4 && at+1<c.Length && c[at-4].LoadsField(demo) && Jump(c[at-3],c.Last(),true) &&
        c.Last().opcode==OpCodes.Ret && c[at-2].opcode==OpCodes.Ldstr &&
        Equals(c[at-2].operand,"FX/RaidAlert") && c[at-1].opcode==OpCodes.Ldc_R4 &&
        Equals(c[at-1].operand,1f) && c[at].opcode==OpCodes.Call &&
        !c.Skip(at-2).Take(3).Any(i=>i.labels.Count!=0);
    }
#endif

    // Replace only the literal raid sound call. Core owns demo checks, rumble,
    // notification, speech, log, fanfare and clock handling.
    static IEnumerable<CodeInstruction> Rewrite(IEnumerable<CodeInstruction> instructions)
    {
      matched=false;
      var code=instructions.ToList();
#if STARDEUS_1_0_OR_NEWER
      var cue=AccessTools.DeclaredMethod(typeof(CombatSys),"PlayRaidSound",Type.EmptyTypes);
      if(!Matches(cue,code.ToArray())) { Warn("sound flow changed during patching"); return code; }
#endif
      var play=AccessTools.DeclaredMethod(typeof(UISounds),"Play",new[]{typeof(string),typeof(float)});
      if(play==null || !play.IsStatic || play.ReturnType!=typeof(void)) return code;
      int i=code.FindIndex(x=>x.Calls(play));
      if(i<2 || code.Count(x=>x.Calls(play))!=1 || code[i-2].opcode!=OpCodes.Ldstr ||
         !Equals(code[i-2].operand,"FX/RaidAlert") || code[i-1].opcode!=OpCodes.Ldc_R4 ||
         code[i].labels.Count!=0 || code[i].blocks.Count!=0) return code;
      code[i]=new CodeInstruction(OpCodes.Call,AccessTools.DeclaredMethod(typeof(RancorAlert),nameof(Play)));
      code.Insert(i,new CodeInstruction(OpCodes.Ldarg_0));
      matched=true;
      return code;
    }
    static void Play(string sound,float volume,CombatSys sys)
    {
      if(armed && matched && ReferenceEquals(current.System,sys) && !ProcessHookLifecycle.RestartRequired)
      {
        try
        {
          var service=RancorHabitatSys.CombatWork(sys.S,false);
          if(service!=null && service.OnlyRancorContact(sys,current.Position) &&
             !service.AlertClock.Allow(sys.S.Clock.Ticks))return;
        }
        catch(Exception ex){ armed=false; Warn(ex.Message); }
      }
      UISounds.Play(sound,volume);
    }
  }
}
