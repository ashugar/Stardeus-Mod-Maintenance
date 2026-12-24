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
        var alert=AccessTools.DeclaredMethod(typeof(CombatSys),"RaiseCombatAlert",new[]{typeof(int)});
        var cue=AccessTools.DeclaredMethod(typeof(CombatSys),"PlayRaidSound",Type.EmptyTypes);
        if(alert?.ReturnType!=typeof(void) || cue?.ReturnType!=typeof(void) || alert.IsStatic || cue.IsStatic ||
           !ProcessHookLifecycle.Compatible(alert,Owner) || !ProcessHookLifecycle.Compatible(cue,Owner))
          throw new InvalidOperationException("unrecognized combat alert hooks");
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

    // Replace only the literal raid sound call. Core owns demo checks, rumble,
    // notification, speech, log, fanfare and clock handling.
    static IEnumerable<CodeInstruction> Rewrite(IEnumerable<CodeInstruction> instructions)
    {
      matched=false;
      var code=instructions.ToList();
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
