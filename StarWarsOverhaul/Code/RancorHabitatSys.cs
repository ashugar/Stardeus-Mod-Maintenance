using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using AutoUtilitiesModFramework;
using Game.Components;
using Game.Data;
using Game.Systems.AI;
using Game.Systems.AI.Combat;
using Game.Systems.Combat;
using Game.Systems.Creatures;
using Game.Systems.Drama;
using Game.Systems.Motion;
using Game.Systems.Path;
using Game.Utils;
using HarmonyLib;
using UnityEngine;
using KL.Grid;

namespace Game.Systems.StarWarsOverhaul
{
  public sealed class RancorHabitatSys : GameSystem
  {
    const string Owner="jleas.stardeus.starwarsoverhaul.rancor";
    private delegate bool CloseContact(CombatUnit unit,int myPos,int targetPos,out bool canReach);
    static MethodInfo closeContactTarget;
    static CloseContact closeContact;
    static Func<CombatUnit,bool> usableAttack;
    internal static bool UsableAttack(CombatUnit unit)=>unit!=null && usableAttack!=null && usableAttack(unit);
    static object declaration;
    static object availabilityDeclaration;
    static readonly RancorHookRevision<bool> readiness=new RancorHookRevision<bool>();
    static readonly Func<bool> strictReadiness=FullReadiness;
    static bool revisionReported;
    bool armedReported;
    static MethodBase[] originals;
    static MethodInfo[] patches;
    static FrameworkHookKind[] kinds;
    static WeakReference<RancorHabitatSys> current;
    WorldHookBinding binding;
    RancorEncounters encounters;
    object map,components,beings;
    // Bound runtime state is never rebound speculatively during a partial map load.
    static RancorHabitatSys Bound(GameState state)
    {
      if(current==null || !current.TryGetTarget(out var own) || own.IsDeactivated || !ReferenceEquals(own.S,state)) return null;
      if(own.binding?.Matches(state)!=true || !GameState.IsCurrent(state) || state.Map==null ||
        !ReferenceEquals(own.map,state.Map) || !ReferenceEquals(own.components,state.Map.Components) || !ReferenceEquals(own.beings,state.Map.Beings))
      { own.binding?.Disarm(); own.encounters?.Clear(false); own.claims.Clear(); own.uncertainDeaths.Clear(); return null; }
      return own;
    }
    internal static bool Physical(Being being,GameState state)
    {
      return being!=null && state!=null && ReferenceEquals(being.S,state) && GameState.IsCurrent(state) && being.IsActive && being.IsAlive &&
        !being.Data.HasStateFlag(BeingState.Stored) && !being.Data.HasStateFlag(BeingState.Expedition) && state.Map!=null &&
        state.Map.TryEntityById(being.Id,out var found) && ReferenceEquals(found,being);
    }
    internal static bool Subject(RancorHabitatComp own)=>own!=null && own.Present && Bound(own.S)!=null;
    internal static void RequestRestore(GameState state) { var own=Bound(state); own?.encounters?.RequestRestore(); }
    internal static RancorEncounters Related(GameState state)
    { return Bound(state)?.encounters; }
    internal static bool HasParticipant(CombatUnit actor)
    { return actor?.Agent?.Being is Being b && Physical(b,actor.Agent.S) && Related(actor.Agent.S)?.HasParticipant(b.Id)==true; }
    internal static bool HasPair(CombatUnit actor,CombatUnit target)
    { return actor?.Agent?.Being is Being a && target?.Agent?.Being is Being b && ReferenceEquals(a.S,b.S) && Physical(a,a.S) && Physical(b,a.S) && Related(a.S)?.HasPair(a.Id,b.Id)==true; }
    internal static bool MappedPair(CombatUnit actor,CombatUnit target)
    { var a=actor?.Agent?.Being; var b=target?.Agent?.Being; return a!=null && b!=null && ReferenceEquals(a.S,b.S) && Physical(a,a.S) && Physical(b,a.S) &&
        (a.Species?.Id=="Rancor" || b.Species?.Id=="Rancor"); }
    internal static bool DirectPair(CombatUnit actor,CombatUnit target)=>MappedPair(actor,target) && Bound(actor.Agent.S)!=null;
    static bool Present(GameState state)
    {
      var candidates=state.Map.Components.AllByType<RancorHabitatComp>();
      if(candidates==null || candidates.Count==0) return false;
      foreach(var candidate in candidates) if(candidate is RancorHabitatComp own && own.Present) return true;
      return false;
    }
    internal static RancorEncounters Encounters(GameState state)
    {
      var own=Bound(state); if(own==null) return null;
      if(!Present(state)) { own.encounters?.DrainIfPending(); return null; }
      return Ready(state)?own.encounters:null;
    }
    // Global native combat callbacks only reconcile existing Rancor work. Mere
    // presence is not permission to validate unrelated combat every tick.
    internal static RancorEncounters CombatWork(GameState state,bool restoring)
    {
      var own=Bound(state); if(own==null) return null;
      if(!Present(state)) { own.encounters?.DrainIfPending(); return null; }
      if(own.encounters==null || !(restoring?own.encounters.PendingWork:own.encounters.HasPairs)) return null;
      return Ready(state)?own.encounters:null;
    }
    readonly HashSet<int> claims=new HashSet<int>();
    readonly HashSet<int> uncertainDeaths=new HashSet<int>();
    KL.Signals.Signal1<GameState>.SignalListener listener;
    [ThreadStatic] static List<Transfer> transfers;
    static readonly FieldInfo overrideField=AccessTools.Field(typeof(MotionControl),"posIdxOverride");
    static readonly FieldInfo stunField=AccessTools.Field(typeof(CombatUnit),"stunSuppressionPauseTicksLeft");
    internal static int StunRemaining(CombatUnit unit)=>unit==null || stunField==null?0:Convert.ToInt32(stunField.GetValue(unit));
    internal static bool Stunned(CombatUnit unit)=>unit==null || stunField==null || Convert.ToInt64(stunField.GetValue(unit))>0;
    public override string Id=>"StarWarsOverhaulRancorHabitat";
    [SelfInit] static void Register()=>GameSystems.Register("StarWarsOverhaulRancorHabitat",()=>new RancorHabitatSys());
    protected override void OnInitialize()
    {
      if(current!=null && current.TryGetTarget(out var prior) && !ReferenceEquals(prior,this)) prior.Close();
      Close(); current=new WeakReference<RancorHabitatSys>(this);
      try
      {
        Build();
        ReviewedPatchCompatibility.PrepareMaterialTake(originals[13]);

        RancorGuestPeer.Prepare();
        RancorAvailability.Ensure(ref availabilityDeclaration);
        RancorAggressionPatch.Validate(originals[14]);
        if(!Compatible() || !ProcessHookLifecycle.Ensure(ref declaration,"RancorHabitat",Owner,originals,patches,kinds) || !RancorAggressionPatch.InstalledPattern || !CombatPatterns() || !Membership()) throw new InvalidOperationException("required habitat hooks unavailable; observed targets/owners: "+string.Join("; ",originals.Distinct().Select(m=>m.DeclaringType.FullName+"."+m.Name+"="+string.Join(",",Harmony.GetPatchInfo(m)?.Owners.ToArray() ?? new string[0]))));
        readiness.Initialize(originals.Concat(RancorAvailability.Targets));
        if(!revisionReported) { revisionReported=true; ProcessHookLifecycle.SafeInfo(readiness.FastAvailable ? "[StarWarsOverhaul] Rancor hook revision fast path armed; unchanged code metadata reuses strict validation." : "[StarWarsOverhaul] Rancor hook revision cache unavailable; strict validation fallback active."); }
        RancorAlert.Install();
        listener=Loaded; S.Sig.AfterLoadState.AddListener(listener);
      }
      catch(Exception e) { Close(); ProcessHookLifecycle.SafeWarn("[StarWarsOverhaul] Rancor habitat unavailable; do not introduce Rancors. "+e.GetBaseException().Message); }
    }
    void Loaded(GameState state)
    { readiness.Initialize(originals.Concat(RancorAvailability.Targets)); binding?.Disarm(); encounters?.Clear(false); encounters=null; claims.Clear(); uncertainDeaths.Clear(); if(ReferenceEquals(state,S) && GameState.IsCurrent(state) && Compatible() && Membership()) { binding=new WorldHookBinding(state); map=state.Map; components=state.Map?.Components; beings=state.Map?.Beings; encounters=new RancorEncounters(state,binding.Epoch); if(Ready(state) && !armedReported) { armedReported=true; ProcessHookLifecycle.SafeInfo("[StarWarsOverhaul] Rancor habitat world binding armed; introduction and safety membership ready."); } } }
    void Close() { bool release=ReferenceEquals(Bound(S),this); readiness.Reset(); binding?.Disarm(); encounters?.Clear(release); encounters=null; binding=null; map=components=beings=null; claims.Clear(); uncertainDeaths.Clear(); if(listener!=null && S!=null) S.Sig.AfterLoadState.RemoveListener(listener); listener=null; }
    public override void Unload()=>Close();
    internal static bool Ready(GameState state)
    {
      var own=Bound(state); if(own==null) return false;
      // Pattern flags and world identity remain live even on an unchanged revision.
      if(closeContact!=null && usableAttack!=null && RancorAggressionPatch.InstalledPattern && CombatPatterns() &&
        readiness.TryRead(strictReadiness,out var ready) && ready) return true;
      own.binding.Disarm(); own.encounters?.Clear(); return false;
    }
    static bool FullReadiness()=>RancorAvailability.Membership() && Compatible() && Membership();
    static MethodInfo Exact(Type type,string name,Type result,params Type[] args)
    { var m=AccessTools.DeclaredMethod(type,name,args); if(m==null || m.ReturnType!=result) throw new MissingMethodException(type.FullName,name); return m; }
    static void Build()
    {
      if(originals!=null) return;
      var b=typeof(bool).MakeByRefType();
      closeContactTarget=Exact(typeof(CombatUnit),"TryCloseContact",typeof(bool),typeof(int),typeof(int),b);
      if(!closeContactTarget.IsPrivate || closeContactTarget.IsStatic) throw new InvalidOperationException("native contact geometry contract changed");
      var usable=Exact(typeof(CombatUnit),"HasUsableAttack",typeof(bool));
      if(!usable.IsPrivate || usable.IsStatic) throw new InvalidOperationException("native usable attack contract changed");
      usableAttack=(Func<CombatUnit,bool>)Delegate.CreateDelegate(typeof(Func<CombatUnit,bool>),usable);
      closeContact=(CloseContact)Delegate.CreateDelegate(typeof(CloseContact),closeContactTarget);
      originals=new MethodBase[] {
        Exact(typeof(MotionControl),"TryStartWalk",typeof(bool),typeof(int),typeof(PathReqFlags),typeof(MotionProgress).MakeByRefType(),typeof(int),typeof(int),typeof(float),typeof(Entity),typeof(float)),
        Exact(typeof(MotionControl),"AdvancePath",typeof(bool),typeof(bool)),
        Exact(typeof(MotionControl),"AttemptToTeleport",typeof(bool),typeof(int),typeof(int)),
        Exact(typeof(MotionControl),"TeleportTo",typeof(void),typeof(Vector2)),
        Exact(typeof(MotionControl),"MoveNearbyAndFace",typeof(void),typeof(int)),
        Exact(typeof(MotionSys),"UpdateMotion",typeof(bool),typeof(float),typeof(MotionControl),typeof(int).MakeByRefType()),
        Exact(typeof(CombatUnit),"SetAttackTarget",typeof(void),typeof(CombatUnit),typeof(bool)),
        Exact(typeof(AttackMethod),"TryAttack",typeof(bool),typeof(GameState),typeof(CombatUnit),typeof(IAttackable),typeof(float),typeof(long),typeof(float),b,b),
        Exact(typeof(AttackMethod),"TryAttack",typeof(bool),typeof(GameState),typeof(CombatUnit),typeof(IAttackable),typeof(float),typeof(long),typeof(float),b,b),
        Exact(typeof(RefillableStorageComp),"ProvideRequestedMat",typeof(bool),typeof(UnstoredMatComp),typeof(Being),typeof(AIGoal)),
        Exact(typeof(RefillableStorageComp),"ProvideRequestedMat",typeof(bool),typeof(UnstoredMatComp),typeof(Being),typeof(AIGoal)),
        Exact(typeof(RefillableStorageComp),"ProvideRequestedMat",typeof(bool),typeof(UnstoredMatComp),typeof(Being),typeof(AIGoal)),
        Exact(typeof(AttackMethod),"Shoot",typeof(bool),typeof(GameState),typeof(CombatUnit),typeof(IAttackable),typeof(float),typeof(float),typeof(Game.Systems.Mental.JobSlot)),
        Exact(typeof(UnstoredMatComp),"Take",typeof(int),typeof(Game.Constants.MatType),typeof(Being),typeof(int),typeof(object)),
        Exact(typeof(CombatUnit),"HandleAttackTarget",typeof(void)) };
      string[] names={nameof(Start),nameof(Advance),nameof(Attempt),nameof(Teleport),nameof(Shuffle),nameof(Update),nameof(Target),"Performed",nameof(Attack),nameof(BeforeTransfer),nameof(AfterTransfer),nameof(FinalTransfer),nameof(Shoot),nameof(Taken),"Transpile"};
      patches=names.Select(n=>AccessTools.DeclaredMethod(n=="Transpile"?typeof(RancorAggressionPatch):typeof(RancorHabitatSys),n)).ToArray();
      kinds=names.Select(n=>(n==nameof(AfterTransfer) || n==nameof(Taken))?FrameworkHookKind.Postfix:n==nameof(FinalTransfer)?FrameworkHookKind.Finalizer:n=="Transpile"?FrameworkHookKind.Transpiler:FrameworkHookKind.Prefix).ToArray();
      patches[7]=AccessTools.DeclaredMethod(typeof(RancorCombatIntegration),"Performed"); kinds[7]=FrameworkHookKind.Postfix;
      var extra=new MethodBase[] {
        Exact(typeof(CombatSys),"OnStartCombatBetween",typeof(bool),typeof(CombatUnit),typeof(CombatUnit)),
        Exact(typeof(CombatSys),"OnTick",typeof(void),typeof(long)),
        Exact(typeof(CombatSys),"OnTick",typeof(void),typeof(long)),
        Exact(typeof(CombatUnit),"SelectBestAttackTarget",typeof(void),typeof(GameState),typeof(long)),
        Exact(typeof(CombatUnit),"SelectAdjacentMeleeTarget",typeof(void),typeof(GameState),typeof(long)),
        Exact(typeof(CombatUnit),"IsThreatNear",typeof(bool)),
        Exact(typeof(CombatUnit),"NoticeAttack",typeof(void),typeof(IAttackable)),
        Exact(typeof(Game.Tools.FreeSelectCombatHandler),"SetAttackTarget",typeof(bool),typeof(Game.Tools.FreeSelectContext),typeof(CombatUnit),typeof(CombatUnit),typeof(CombatOrders.Kind)),
        Exact(typeof(Game.Tools.FreeSelectCombatHandler),"SetAttackTarget",typeof(bool),typeof(Game.Tools.FreeSelectContext),typeof(CombatUnit),typeof(CombatUnit),typeof(CombatOrders.Kind)),
        Exact(typeof(Game.Tools.FreeSelectCombatHandler),"SetAttackTarget",typeof(bool),typeof(Game.Tools.FreeSelectContext),typeof(CombatUnit),typeof(CombatUnit),typeof(CombatOrders.Kind)) };
      var callbacks=new[]{"Transpile","BeforeTick","Transpile","Transpile","Transpile","Threat","Noticed","Manual","ManualEnd","Transpile"}.Select(n=>AccessTools.DeclaredMethod(typeof(RancorCombatIntegration),n)).ToArray();
      var types=new[]{FrameworkHookKind.Transpiler,FrameworkHookKind.Prefix,FrameworkHookKind.Transpiler,FrameworkHookKind.Transpiler,FrameworkHookKind.Transpiler,FrameworkHookKind.Postfix,FrameworkHookKind.Postfix,FrameworkHookKind.Prefix,FrameworkHookKind.Finalizer,FrameworkHookKind.Transpiler};
      originals=originals.Concat(extra).ToArray(); patches=patches.Concat(callbacks).ToArray(); kinds=kinds.Concat(types).ToArray();
      var nativeStart=extra[0];
      originals=originals.Concat(new[]{nativeStart,nativeStart}).ToArray();
      patches=patches.Concat(new[]{AccessTools.DeclaredMethod(typeof(RancorCombatIntegration),"InStart"),AccessTools.DeclaredMethod(typeof(RancorCombatIntegration),"ManualEnd")}).ToArray();
      kinds=kinds.Concat(new[]{FrameworkHookKind.Prefix,FrameworkHookKind.Finalizer}).ToArray();
      originals=originals.Concat(new[]{nativeStart}).ToArray(); patches=patches.Concat(new[]{AccessTools.DeclaredMethod(typeof(RancorCombatIntegration),"Started")}).ToArray(); kinds=kinds.Concat(new[]{FrameworkHookKind.Postfix}).ToArray();
      var shift = Exact(typeof(Game.Commands.CmdMoveSectionBase),"MoveBeings",typeof(void),typeof(int),typeof(int),typeof(bool));
      if (AccessTools.DeclaredField(shift.DeclaringType,"bTemp")?.FieldType != typeof(Dictionary<int,List<Being>>) ||
          AccessTools.DeclaredField(shift.DeclaringType,"fTemp")?.FieldType != typeof(Dictionary<int,Tile>))
        throw new InvalidOperationException("Ship move sets changed");
      originals=originals.Concat(new[]{shift,shift}).ToArray();
      patches=patches.Concat(new[]{AccessTools.DeclaredMethod(typeof(RancorHabitatSys),nameof(BeginShift)),
        AccessTools.DeclaredMethod(typeof(RancorHabitatSys),nameof(EndShift))}).ToArray();
      kinds=kinds.Concat(new[]{FrameworkHookKind.Prefix,FrameworkHookKind.Finalizer}).ToArray();
      if(overrideField==null || stunField==null) throw new MissingFieldException("MotionControl.posIdxOverride");
    }
    // Permit only the exact callbacks declared by this candidate's other feature.
    static bool Compatible()=>originals!=null && originals.All(m=> {
      var info=Harmony.GetPatchInfo(m); if(info==null) return true;
      bool observerSeen=false;
      return ReviewedPatchCompatibility.SafetyPrefixMembership(m,info) && ReviewedPatchCompatibility.MaterialTakeMembership(m,info) &&
        info.Prefixes.All(p=>p.owner==Owner || ReviewedDroideka(m,p) || ReviewedPatchCompatibility.SafetyPrefix(m,p) || ReviewedPatchCompatibility.MaterialTakePrefix(m,p)) &&
        info.Transpilers.Concat(info.Finalizers).All(p=>p.owner==Owner || ReviewedDroideka(m,p)) &&
        info.Postfixes.All(p=>p.owner==Owner || ReviewedDroideka(m,p) || RancorCombatPeer.Allows(m,p,ref observerSeen)); });
    static bool ReviewedDroideka(MethodBase m,Patch p)
    {
      if(p.owner!="jleas.stardeus.starwarsoverhaul.droideka") return false;
      if(m==originals[8] || m==originals[7]) return new[]{"BeforeTry","AfterTry","FinalTry"}.Any(n=>p.PatchMethod==AccessTools.DeclaredMethod(typeof(DroidekaHooks),n));
      if(m==originals[12]) return p.PatchMethod==AccessTools.DeclaredMethod(typeof(DroidekaHooks),"BeforeShoot");
      return m==originals[5] && p.PatchMethod==AccessTools.DeclaredMethod(typeof(DroidekaMotionPatch),"Transpile");
    }
    internal static bool ReviewedRancor(MethodBase target,Patch patch)
    {
      if(patch.owner!=Owner || originals==null) return false;
      for(int i=0;i<originals.Length;i++) if(originals[i]==target && patches[i]==patch.PatchMethod) return true;
      return false;
    }
    static readonly int[] combatPatternIndices={15,17,18,19,24};
    static bool CombatPatterns() { if(originals==null) return false; foreach(var i in combatPatternIndices) if(!RancorCombatIntegration.Patterns.Contains(originals[i])) return false; return true; }
    static bool Membership()
    {
      if(originals==null) return false;
      for(int i=0;i<originals.Length;i++) { var info=Harmony.GetPatchInfo(originals[i]); if(info==null) return false;
        var list=kinds[i]==FrameworkHookKind.Prefix?info.Prefixes:kinds[i]==FrameworkHookKind.Postfix?info.Postfixes:kinds[i]==FrameworkHookKind.Transpiler?info.Transpilers:info.Finalizers;
        if(!list.Any(p=>p.owner==Owner && p.PatchMethod==patches[i])) return false; }
      return true;
    }
    static RancorHabitatComp Own(MotionControl m)=>RancorHabitatComp.For(m?.Being);
    static bool Check(MotionControl m,params int[] positions)
    { var own=Own(m); return own==null || !own.Present || own.External || (Subject(own) && Ready(m.S) && positions.All(own.Allowed)); }
    static bool Refuse(MotionControl m,ref bool result) { m.Fail("Rancor habitat boundary"); result=false; return false; }
    static bool Start(MotionControl __instance,int __0,ref MotionProgress __2,ref bool __result)
    { if(Own(__instance)==null || Check(__instance,__instance.Position.Idx,__0)) return true; __2=__instance.Progress; return Refuse(__instance,ref __result); }
    static bool Advance(MotionControl __instance,bool initial,ref bool __result)
    {
      var m=__instance; var own=Own(m); if(own==null || !own.Present || own.External) return true;
      if(!Subject(own)) return Refuse(m,ref __result);
      if(RancorHabitatPolicy.Peek(m.Path,m.PathIdx,initial,m.Position.Idx,
        pos=>m.S.Sys.Path.IsTeleporter(pos,out var exit)?(int?)exit:null,pos=>Check(m,pos))) return true;
      return Refuse(m,ref __result);
    }
    static bool Attempt(MotionControl __instance,int tpIn,int tpOut,ref bool __result)
    { return Own(__instance)==null || Check(__instance,__instance.Position.Idx,tpIn,tpOut) || Refuse(__instance,ref __result); }
    // Core moves occupants before placing their floors. Never use a world-wide winch bypass.
    sealed class Shift
    {
      internal int X,Y;
      internal bool Carried;
      internal Dictionary<int,List<Being>> Occupants;
      internal Dictionary<int,Tile> Floors;
      internal bool Includes(Being who,int from) => who != null && who.IsActive &&
        (who.Carrier != null)==Carried && Occupants.TryGetValue(from,out var list) && list.Contains(who);
    }
    [ThreadStatic] static Shift shifting;
    static void BeginShift(int __0,int __1,bool __2, Dictionary<int,List<Being>> ___bTemp,
      Dictionary<int,Tile> ___fTemp,out Shift __state)
    {
      __state=shifting;
      shifting=new Shift{X=__0,Y=__1,Carried=__2,Occupants=___bTemp,Floors=___fTemp};
    }
    static void EndShift(Shift __state) { shifting=__state; }

    internal static int ShiftAnchor(int anchor,int dx,int dy)
    {
      var move=shifting;
      return anchor!=0 && move!=null && move.X==dx && move.Y==dy && move.Floors.ContainsKey(anchor)
        ? Pos.NeighborAt(anchor,dx,dy) : anchor;
    }

    static bool ShipTranslation(MotionControl motion,Vector2 target,int effective)
    {
      var move=shifting;
      if(move==null || !move.Includes(motion.Being,motion.Position.Idx)) return false;
      int next=Pos.NeighborAt(motion.Position.Idx,move.X,move.Y);
      return next!=Pos.Invalid && (effective!=0 ? effective : Pos.FromVector(target))==next &&
        target.Equals(motion.Position.Exact + new Vector2(move.X,move.Y));
    }
    static bool Teleport(MotionControl __instance,Vector2 pos)
    { var own=Own(__instance); if(own==null) return true; var p=(int)overrideField.GetValue(__instance);
      if(ShipTranslation(__instance,pos,p)) return true;
      if(own!=null && own.InitialSynchronization(Pos.FromVector(pos),p)) return true;
      if(Check(__instance,__instance.Position.Idx,Pos.FromVector(pos),p!=0?p:Pos.FromVector(pos))) return true; __instance.Fail("Rancor habitat boundary"); return false; }
    static bool Shuffle(MotionControl __instance,int posIdx)
    { // Native interpolation can cross a corner; require all eight surrounding cells too.
      var own=Own(__instance); if(own==null || !own.Present || own.External) return true;
      if(!Subject(own)) return false;
      if(!Check(__instance,__instance.Position.Idx,posIdx)) return false;
      var p=Pos.ToVector(posIdx); for(int x=-1;x<=1;x++) for(int y=-1;y<=1;y++) if(!own.Allowed(Pos.FromVector(p+new Vector2(x,y)))) return false;
      return true;
    }
    static bool Update(MotionControl mov,ref int curPosIfMoving,ref bool __result)
    { if(Own(mov)==null || Own(mov).External || (Check(mov,mov.Position.Idx) && (mov.Position.NextIdx<=0 || Check(mov,mov.Position.NextIdx)))) return true;
      curPosIfMoving=Pos.Invalid; return Refuse(mov,ref __result); }
    static bool Target(CombatUnit __instance,CombatUnit target)
    { var own=RancorHabitatComp.For(__instance?.Agent?.Being); return own==null || !own.Present || target==null || (Subject(own) && Ready(own.S) && own.TargetAllowed(target.Agent?.Being)); }
    internal static bool Contact(CombatUnit actor,int from,int to)
    {
      if(actor==null || closeContact==null || !Subject(RancorHabitatComp.For(actor.Agent?.Being)) || !Ready(actor.Agent?.S)) return false;
      try { return closeContact(actor,from,to,out var reachable) && reachable; }
      catch { return false; }
    }
    static bool NativeAttackAllowed(GameState state,CombatUnit attacker,IAttackable target)
    {
      var own=RancorHabitatComp.For(attacker?.Agent?.Being);
      if(own==null || !own.Present) return RancorHabitatPolicy.NativeDamage(false,false,false);
      var unit=target as CombatUnit;
      // Every pet uses the clean contact lifecycle, never ordinary hits or charge execution.
      return RancorHabitatPolicy.NativeDamage(true,unit?.Data?.Species?.IsPet==true,
        Subject(own) && Ready(state) && unit!=null && own.TargetAllowed(unit.Agent?.Being));
    }
    static bool Shoot(AttackMethod __instance,GameState s,CombatUnit attacker,IAttackable target,ref bool __result)
    { if(NativeAttackAllowed(s,attacker,target)) return true;
      __instance.Interrupt(); __result=false; return false; }
    static bool Attack(AttackMethod __instance,GameState s,CombatUnit attacker,IAttackable target,ref bool mustFaceTarget,ref bool attackPerformed,ref bool __result)
    { if(NativeAttackAllowed(s,attacker,target)) return true;
      __instance.Interrupt(); mustFaceTarget=false; attackPerformed=false; __result=false; return false; }

    internal static bool Delivering(RancorHabitatComp own,Being worker)
    {
      if(transfers!=null && transfers.Any(t=>!t.Ambiguous && t.Worker==worker && own.BowlAllowed(t.Storage))) return true;
      var a=worker?.AIAgent; if(a==null || a.Goal==null || !ReferenceEquals(a.Goal.Agent,a) || !AIGoal.IsActive(a.Goal)) return false;
      if(a.CurrentAction is AIActionGatherMats && a.ActionMemory is AIActionGatherMats.Memory m)
        return (m.Phase==AIActionGatherMats.Phase.BringCollectedMat || m.Phase==AIActionGatherMats.Phase.LoadCollectedMat) && m.MatRequester is RefillableStorageComp r && own.BowlAllowed(r) && CompatibleStack(r,m.CarriedMat);
      if(a.CurrentAction is AIActionGatherMatsMulti && a.ActionMemory is AIActionGatherMatsMulti.Memory mm)
        return (mm.Phase==AIActionGatherMatsMulti.Phase.BringMats || mm.Phase==AIActionGatherMatsMulti.Phase.DeliverMats) && mm.MatRequester is RefillableStorageComp rr && own.BowlAllowed(rr) && mm.CarriedMats!=null && mm.CarriedMats.Any(p=>CompatibleStack(rr,p));
      return false;
    }
    static bool CompatibleStack(RefillableStorageComp r,UnstoredMatComp stack)=>stack!=null && stack.StackSize>0 && stack.Type==r.MatType;
    sealed class Transfer { internal RefillableStorageComp Storage; internal Being Worker; internal UnstoredMatComp Stack; internal float Stock; internal int Amount,Taken,TakeCalls; internal bool Ambiguous,Done; internal List<RancorHabitatComp> Recipients; }
    static void BeforeTransfer(RefillableStorageComp __instance,UnstoredMatComp unstoredMat,Being worker,out Transfer __state)
    {
      __state=null;
      if(worker==null || __instance==null || !ReferenceEquals(__instance.S,worker.S) || !ReferenceEquals(unstoredMat?.S,worker.S) ||
        !CompatibleStack(__instance,unstoredMat) || !RequestedIdentity(worker,__instance,unstoredMat) || __instance.Tile==null ||
        !__instance.Tile.TryGetComponent<PetFoodSourceComp>(out var bowl) || !ReferenceEquals(bowl.Storage,__instance) ||
        !Physical(worker,worker.S) || Bound(worker.S)==null) return;
      var candidates=worker.S.Map.Components.AllByType<RancorHabitatComp>(); if(candidates==null || candidates.Count==0) return;
      List<RancorHabitatComp> recipients=null;
      // The assigned bed room is only a cheap relevance test, never housing approval.
      foreach(var candidate in candidates) if(candidate is RancorHabitatComp c && c.Present && c.RelatedBowl(__instance))
      { recipients??=new List<RancorHabitatComp>(); recipients.Add(c); }
      if(recipients==null || !Ready(worker.S)) return;
      recipients.RemoveAll(c=>!c.BowlAllowed(__instance) || !Delivering(c,worker));
      if(recipients.Count==0) return;
      transfers??=new List<Transfer>(); foreach(var old in transfers) old.Ambiguous=true;
      __state=new Transfer {Storage=__instance,Worker=worker,Stack=unstoredMat,Stock=__instance.CurrentStock,Amount=unstoredMat.StackSize,Ambiguous=transfers.Count>0,Recipients=recipients}; transfers.Add(__state);
    }
    static void AfterTransfer(Transfer __state)
    {
      if(__state==null) return;
      var t=__state; t.Done=true;
      try {
        if(!RancorHabitatPolicy.Accepted(t.Stock,t.Storage.CurrentStock,t.Amount,t.Stack.StackSize,t.Taken,t.Ambiguous || t.TakeCalls!=1,false) ||
          !Physical(t.Worker,t.Worker.S) || !t.Recipients.Any(Subject) || !Ready(t.Worker.S)) return;
        foreach(var own in t.Recipients) { var b=own.Being;
          if(!Subject(own) || !own.BowlAllowed(t.Storage) || !Delivering(own,t.Worker) || b.Data.Mind==null || t.Worker.Data.Mind==null) continue;
          var opinion=t.Worker.S.Query.GetOpinionAbout.Ask(b.Data.Mind,t.Worker.Data.Mind);
          opinion?.ApplySocialInteraction(t.Worker.S,new SocialInteraction {FriendshipChange=.01f},b.Data.Mind,t.Worker.Data.Mind,1f);
        }
      } finally { transfers?.Remove(t); }
    }
    static bool RequestedIdentity(Being worker,RefillableStorageComp requester,UnstoredMatComp stack)
    {
      var a=worker.AIAgent;
      return (a?.ActionMemory is AIActionGatherMats.Memory m && ReferenceEquals(m.CarriedMat,stack) && ReferenceEquals(m.MatRequester,requester)) ||
        (a?.ActionMemory is AIActionGatherMatsMulti.Memory mm && ReferenceEquals(mm.MatRequester,requester) && mm.CarriedMats?.Any(p=>ReferenceEquals(p,stack))==true);
    }
    static void Taken(UnstoredMatComp __instance,int __result)
    {
      if(transfers==null || transfers.Count==0) return;
      var t=transfers[transfers.Count-1]; if(!ReferenceEquals(t.Stack,__instance)) return;
      t.TakeCalls++; t.Taken+=__result;
    }
    static Exception FinalTransfer(Exception __exception,Transfer __state) { if(__state!=null) transfers?.Remove(__state); return __exception; }
    internal static void Consume(RancorHabitatComp own,Being target,long ticks)
    {
      if(!Subject(own) || !Ready(own.S) || !current.TryGetTarget(out var service) || !own.ContactAllowed(target) || service.uncertainDeaths.Contains(target.Id) || !service.claims.Add(target.Id)) return;
      try
      {
        var predatorData=own.Being.Data;
        var preyData=target.Data;
        if(own.ContactAllowed(target) && BeingUtils.Eliminate(own.S,preyData,"StarWarsOverhaul.RancorConsumed".T(),ticks))
          RancorConsumptionNotice.Record(own.S,predatorData,preyData);
      }
      catch(Exception e) { service.uncertainDeaths.Add(target.Id); ProcessHookLifecycle.SafeWarn("[StarWarsOverhaul] Rancor consumption stopped after native elimination exception: "+e.GetBaseException().Message); }
      finally { service.claims.Remove(target.Id); }
    }
  }
}


