using System;
using Game.Utils;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using AutoUtilitiesModFramework;
using Game.CodeGen;
using Game.Components;
using Game.Data;
using Game.Systems.AI.Combat;
using Game.Systems.Creatures;
using Game.Systems.Mental;
using Game.Systems.Motion;
using Game.Systems.Combat;
using HarmonyLib;

namespace Game.Systems.StarWarsOverhaul
{
  public sealed class DroidekaHooks : GameSystem
  {
    private const string Owner="jleas.stardeus.starwarsoverhaul.droideka";
    private static object declaration;
    private static MethodBase[] originals;
    private static MethodInfo[] callbacks;
    private static FrameworkHookKind[] kinds;
    private static Action<AttackMethod,int> endBurst;
    private static WeakReference<WorldHookBinding> current;
    private static WeakReference<DroidekaHooks> currentOwner;
    private static long nextGeneration,armedGeneration;
    private static bool identities;
    private WorldHookBinding binding;
    private WeakReference<GameState> subscribedState;
    private KL.Signals.Signal1<GameState>.SignalListener loadListener;
    private long generation,sourceEpoch;
    private int initializedGameId,sourceGameId;
    private bool closed=true;
    [ThreadStatic] private static List<Invocation> invocations;
    public override string Id => "StarWarsOverhaulDroideka";
    [SelfInit] private static void Register() => GameSystems.Register("StarWarsOverhaulDroideka",()=>new DroidekaHooks());
    protected override void OnInitialize()
    {
      CloseLifecycle();
      try
      {
        if(!CurrentSystem(S,false)) throw new InvalidOperationException("Droideka system is not owned by the current runtime/state");
        if(currentOwner!=null && currentOwner.TryGetTarget(out var prior) && !ReferenceEquals(prior,this)) prior.CloseLifecycle();
        closed=false; generation=++nextGeneration; initializedGameId=S.GameId;
        currentOwner=new WeakReference<DroidekaHooks>(this);
        BuildDeclaration();
        DroidekaMotionPatch.ValidateOriginal(originals[9]);
        if (!identities || !Compatible() || !ProcessHookLifecycle.Ensure(ref declaration,"DroidekaSafety",Owner,originals,callbacks,kinds)
          || !DroidekaMotionPatch.InstalledPattern || !Membership()) throw new InvalidOperationException("complete Droideka safety/motion group unavailable");
        var token=generation;
        loadListener=state=>OnLoadState(state,token);
        subscribedState=new WeakReference<GameState>(S);
        S.Sig.AfterLoadState.AddListener(loadListener);
        ProcessHookLifecycle.SafeInfo("[StarWarsOverhaul] Droideka process safety group verified; waiting for native AfterLoadState before world readiness.");
      }
      catch (Exception error)
      {
        CloseLifecycle();
        ProcessHookLifecycle.SafeWarn("[StarWarsOverhaul] Droideka initialization REJECTED: "+error.GetBaseException().Message+
          ". No cannon is registered. This candidate is unsafe to load or accept until the foundational grounding group succeeds; no native fallback is approved.");
      }
    }
    private bool CurrentSystem(GameState state,bool active)
    {
      return state!=null && ReferenceEquals(state,S) && !IsDeactivated && R!=null && R.IsCurrent
        && ReferenceEquals(R.State,state) && ReferenceEquals(R.Sys,state.Sys) && state.Sys!=null
        && state.Sys.Known.TryGetValue(Id,out var owner) && ReferenceEquals(owner,this)
        && (!active || state.Sys.Active.Contains(this));
    }
    private void OnLoadState(GameState state,long token)
    {
      if(closed || token!=generation || currentOwner==null || !currentOwner.TryGetTarget(out var own) || !ReferenceEquals(own,this)) return;
      if(!CurrentSystem(state,true) || ProcessHookLifecycle.RestartRequired || !identities || !DroidekaMotionPatch.InstalledPattern || !Compatible() || !Membership())
      { Disarm(); return; }
      if(binding!=null && binding.Matches(state) && current!=null && current.TryGetTarget(out var existing) && ReferenceEquals(existing,binding) && armedGeneration==generation) return;
      sourceGameId=binding?.GameId ?? initializedGameId;
      sourceEpoch=binding?.Epoch ?? 0;
      Disarm();
      binding=new WorldHookBinding(state); armedGeneration=generation;
      current=new WeakReference<WorldHookBinding>(binding);
      ProcessHookLifecycle.SafeInfo("[StarWarsOverhaul] Droideka final world binding armed after native AfterLoadState; current GameId and complete safety/motion membership verified.");
    }
    private static MethodInfo Exact(Type type,string name,Type result,params Type[] args)
    {
      var method=AccessTools.DeclaredMethod(type,name,args);
      if (method==null || method.ReturnType!=result || method.IsGenericMethod) throw new MissingMethodException(type.FullName,name);
      return method;
    }
    private static void BuildDeclaration()
    {
      if (originals!=null) return;
      var byref=typeof(bool).MakeByRefType();
      var attack=Exact(typeof(AttackMethod),"TryAttack",typeof(bool),typeof(GameState),typeof(CombatUnit),typeof(IAttackable),typeof(float),typeof(long),typeof(float),byref,byref);
      var shoot=Exact(typeof(AttackMethod),"Shoot",typeof(bool),typeof(GameState),typeof(CombatUnit),typeof(IAttackable),typeof(float),typeof(float),typeof(JobSlot));
      var end=Exact(typeof(AttackMethod),"EndBurst",typeof(void),typeof(int));
      if (!end.IsPrivate || end.IsStatic || !shoot.IsPrivate) throw new InvalidOperationException("native burst boundary changed");
      endBurst=(Action<AttackMethod,int>)Delegate.CreateDelegate(typeof(Action<AttackMethod,int>),end);
      originals=new MethodBase[] {
        attack,attack,attack,shoot,
        Exact(typeof(MotionControl),"SetAbleToFly",typeof(void),typeof(bool)),
        Exact(typeof(BeingData),"HasAbility",typeof(bool),typeof(int)),
        Exact(typeof(BeingUtils),"EnsureFlying",typeof(bool),typeof(BeingData)),
        Exact(typeof(CombatUnit),"IsUsable",typeof(bool),typeof(AttackMethod),typeof(bool)),
        Exact(typeof(CombatUnit),"HasWeaponAttack",typeof(bool)),
        Exact(typeof(MotionSys),"UpdateMotion",typeof(bool),typeof(float),typeof(MotionControl),typeof(int).MakeByRefType()),
        Exact(typeof(AttackMethod),"CreateFor",typeof(AttackMethod),typeof(IAttackMethodProvider),typeof(AttackMethodData)),
        Exact(typeof(BeingGraphicsComp),"LeaningRot",typeof(float),typeof(float),typeof(float))
      };
      var names=new[]{nameof(BeforeTry),nameof(AfterTry),nameof(FinalTry),nameof(BeforeShoot),nameof(Ground),nameof(NoFly),nameof(NoEnsureFly),nameof(Usable),nameof(Weapon),nameof(AfterOrdinaryMove),nameof(Created),nameof(NoRollLean)};
      callbacks=names.Select(name=>AccessTools.DeclaredMethod(typeof(DroidekaHooks),name)).ToArray();
      callbacks[9]=AccessTools.DeclaredMethod(typeof(DroidekaMotionPatch),nameof(DroidekaMotionPatch.Transpile));
      kinds=new[]{FrameworkHookKind.Prefix,FrameworkHookKind.Postfix,FrameworkHookKind.Finalizer,FrameworkHookKind.Prefix,
        FrameworkHookKind.Prefix,FrameworkHookKind.Prefix,FrameworkHookKind.Prefix,FrameworkHookKind.Postfix,FrameworkHookKind.Postfix,FrameworkHookKind.Transpiler,FrameworkHookKind.Postfix,FrameworkHookKind.Prefix};
      if(!((MethodInfo)originals[10]).IsStatic || !((MethodInfo)originals[6]).IsStatic || ((MethodInfo)originals[11]).IsStatic)
        throw new InvalidOperationException("native static/instance contract changed");
      identities=true;
    }
    private static bool Compatible() => originals!=null && originals.All(method=> {
      var info=Harmony.GetPatchInfo(method); return info==null ||
        info.Prefixes.Concat(info.Postfixes).Concat(info.Transpilers).Concat(info.Finalizers)
          .All(p=>p.owner==Owner || RancorHabitatSys.ReviewedRancor(method,p));
    });
    private static bool Membership()
    {
      if (originals==null) return false;
      for(int i=0;i<originals.Length;i++)
      {
        var info=Harmony.GetPatchInfo(originals[i]);
        if(info==null) return false;
        var list=kinds[i]==FrameworkHookKind.Prefix ? info.Prefixes : kinds[i]==FrameworkHookKind.Postfix ? info.Postfixes : kinds[i]==FrameworkHookKind.Transpiler ? info.Transpilers : info.Finalizers;
        if(!list.Any(p=>p.owner==Owner && p.PatchMethod==callbacks[i])) return false;
      }
      return true;
    }
    internal static bool Ready(GameState state,bool verify=false)
    {
      if(current==null || !current.TryGetTarget(out var value) || !value.Matches(state) || currentOwner==null
        || !currentOwner.TryGetTarget(out var owner) || owner.closed || owner.IsDeactivated || owner.generation!=armedGeneration
        || !ReferenceEquals(owner.binding,value) || owner.R==null || !owner.R.IsCurrent || !ReferenceEquals(owner.S,state)
        || !ReferenceEquals(owner.R.State,state)) return false;
      if(!verify) return identities;
      if(identities && owner.CurrentSystem(state,true) && DroidekaMotionPatch.InstalledPattern && Compatible() && Membership()) return true;
      value.Disarm(); return false;
    }
    internal static long Epoch(GameState state) => Ready(state) && current.TryGetTarget(out var value) ? value.Epoch : 0;
    internal static long Generation(GameState state) => currentOwner!=null && currentOwner.TryGetTarget(out var owner)
      && !owner.closed && !owner.IsDeactivated && ReferenceEquals(owner.S,state) && owner.R!=null && owner.R.IsCurrent
      && ReferenceEquals(owner.R.State,state) ? owner.generation : 0;
    internal static bool CanRenew(GameState state,int priorGameId,long priorEpoch,long sourceGeneration)
    {
      if(!Ready(state) || !currentOwner.TryGetTarget(out var owner)) return false;
      return sourceGeneration!=0 && sourceGeneration==owner.generation && priorGameId==owner.sourceGameId && priorEpoch==owner.sourceEpoch;
    }
    private static bool Restricted(CombatUnit attacker) => DroidekaBodyComp.Physical(attacker?.Data);
    private static bool Guarded(AttackMethod method,CombatUnit attacker) => Restricted(attacker)
      || method?.Provider is DroidekaBodyComp.CannonProvider;
    private static bool Forbidden(AttackMethod method) => method?.Provider==null || !method.Provider.IsBodyPart;
    private static bool Allowed(AttackMethod method,GameState s,CombatUnit attacker)
    {
      if (!Guarded(method,attacker)) return true;
      if (!Restricted(attacker)) return false; // A stale owned method never follows a transferred mind/body.
      if (Forbidden(method)) return false;
      if (method.IsMelee) return true;
      var own=DroidekaBodyComp.For(attacker.Agent.Being);
      return Ready(s,true) && own!=null && ReferenceEquals(own.S,s) && own.TryGetOwnedCannon(method)
        && method.Provider.HasRequiredAbilities(attacker) && own.CanFireNow();
    }
    private static bool BeforeTry(AttackMethod __instance,GameState s,CombatUnit attacker,long ticks,
      ref bool mustFaceTarget,ref bool attackPerformed,ref bool __result,out Invocation __state)
    {
      __state=null;
      if (!Guarded(__instance,attacker)) return true;
      var frame=new Invocation(__instance,attacker,s);
      (invocations ?? (invocations=new List<Invocation>())).Add(frame); __state=frame;
      if(Allowed(__instance,s,attacker)) return true;
      frame.Veto=true; __instance.Interrupt(); __instance.TickCooldown(ticks);
      mustFaceTarget=attackPerformed=__result=false; return false;
    }
    private static void AfterTry(ref bool mustFaceTarget,ref bool attackPerformed,ref bool __result,Invocation __state)
    { if(__state?.Veto==true) mustFaceTarget=attackPerformed=__result=false; }
    private static Exception FinalTry(Exception __exception,Invocation __state)
    {
      if(__state!=null && invocations!=null)
      {
        // Identity removal, never a blind pop: nested calls and other finalizers may throw.
        for(int i=invocations.Count-1;i>=0;i--) if(ReferenceEquals(invocations[i],__state)) { invocations.RemoveAt(i); break; }
        if(invocations.Count==0) invocations=null;
      }
      return __exception;
    }
    private static bool BeforeShoot(AttackMethod __instance,GameState s,CombatUnit attacker,ref bool __result)
    {
      if(Allowed(__instance,s,attacker)) return true;
      if(invocations!=null)
        for(int i=invocations.Count-1;i>=0;i--)
        {
          var frame=invocations[i];
          if(ReferenceEquals(frame.Method,__instance) && ReferenceEquals(frame.Attacker,attacker) && ReferenceEquals(frame.World,s)) { frame.Veto=true; break; }
        }
      __instance.Interrupt(); endBurst(__instance,__instance.EffectiveCooldownTicks); __result=false; return false;
    }
    // Grounding remains enforced for this physical chassis even when cannon readiness is false.
    private static void Ground(MotionControl __instance,ref bool yes)
    { if(DroidekaBodyComp.Physical(__instance.Data) || DroidekaBodyComp.Physical(__instance.Being?.Data)) yes=false; }
    private static bool NoFly(BeingData __instance,int abilityId,ref bool __result)
    { if(abilityId!=AbilityIdH.Fly || !DroidekaBodyComp.Physical(__instance)) return true; __result=false; return false; }
    private static bool NoEnsureFly(BeingData data,ref bool __result)
    { if(!DroidekaBodyComp.Physical(data)) return true; __result=false; return false; }
    private static void Usable(CombatUnit __instance,AttackMethod meth,ref bool __result)
    { if(Restricted(__instance) && (Forbidden(meth) || (!meth.IsMelee && DroidekaBodyComp.For(__instance.Agent.Being)?.TryGetOwnedCannon(meth)!=true))) __result=false; }
    private static void Weapon(CombatUnit __instance,ref bool __result)
    {
      if(!Restricted(__instance)) return;
      var own=DroidekaBodyComp.For(__instance.Agent.Being);
      __result=own!=null && own.TryGetOwnedCannon(own.OwnedCannon) && __instance.Agent.Jobs.CanDo(JobTypeIdH.Shooting);
    }
    internal static void AfterOrdinaryMove(MotionControl motion,float distance)
    {
      DroidekaBodyComp own=null;
      try
      {
        if(!DroidekaBodyComp.Physical(motion?.Data)) return;
        own=DroidekaBodyComp.For(motion.Being);
        if(own==null || !ReferenceEquals(own.Being?.Motion,motion) || !ReferenceEquals(own.S,motion.S)) return;
        own?.UpdateRollFromMotion(distance);
      }
      catch { try { own?.MotionObservationFailed(); } catch { } }
    }
    internal static void AfterNativeAnimation(MotionControl motion)
    {
      DroidekaBodyComp own=null;
      try
      {
        if(!DroidekaBodyComp.Physical(motion?.Data) || !Ready(motion.S)) return;
        own=DroidekaBodyComp.For(motion.Being);
        if(own==null || !ReferenceEquals(own.Being?.Motion,motion) || !ReferenceEquals(own.S,motion.S)) return;
        own.Reapply();
      }
      catch { try { own?.MotionObservationFailed(); } catch { } }
    }
    private static void Created(IAttackMethodProvider provider,AttackMethod __result)
    {
      if(provider is DroidekaBodyComp.CannonProvider own) own.Capture(__result);
    }
    private static bool NoRollLean(BeingGraphicsComp __instance,ref float __result)
    { if(DroidekaBodyComp.For(__instance.Being)?.SuppressRollLean!=true) return true; __result=0; return false; }
    public override void Unload() { CloseLifecycle(); DroidekaTrace.Cleanup(S); }
    public override void OnDeactivate() { CloseLifecycle(); DroidekaTrace.Cleanup(S); }
    private void CloseLifecycle()
    {
      closed=true;
      if(loadListener!=null && subscribedState!=null && subscribedState.TryGetTarget(out var state)) state.Sig?.AfterLoadState?.RemoveListener(loadListener);
      loadListener=null; subscribedState=null; Disarm();
    }
    private void Disarm()
    {
      var prior=binding;
      prior?.Disarm(); binding=null;
      if(prior!=null && current!=null && current.TryGetTarget(out var published) && ReferenceEquals(prior,published)) current=null;
    }
    internal sealed class Invocation
    {
      internal readonly AttackMethod Method; internal readonly CombatUnit Attacker; internal readonly GameState World; internal bool Veto;
      internal Invocation(AttackMethod method,CombatUnit attacker,GameState world) { Method=method; Attacker=attacker; World=world; }
    }
  }
}
