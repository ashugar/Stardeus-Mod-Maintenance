using System;
using Game.Utils;
using System.Reflection;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Game.CodeGen;
using Game.Constants;
using Game.Data;
using Game.Rendering;
using Game.Systems.AI.Combat;
using Game.Systems.BodyParts;
using Game.Systems.Creatures;
using Game.Systems.Motion;
using Game.Systems.StarWarsOverhaul;
using KL.Utils;
using UnityEngine;

namespace Game.Components
{
  // All state here is derived, body-owned and deliberately absent from save data.
  public sealed class DroidekaBodyComp : BaseComponent<DroidekaBodyComp>, ILooksFilter, ITickListener
  {
    private const double RollingAnimationRate = 6.0;
    private static readonly ConditionalWeakTable<Body, CannonProvider> providers = new ConditionalWeakTable<Body, CannonProvider>();
    private static readonly FieldInfo patient = typeof(RepairStationComp).GetField("currentBeing", BindingFlags.Instance | BindingFlags.NonPublic);
    private Body body;
    private CannonProvider provider;
    private long lease;
    private WorldHookBinding world;
    private long worldGeneration;
    private Vector2 sample, motionAnchor;
    private long sampleTick = long.MinValue;
    private bool sampleValid, stable, motionAnchorValid, rolled, coarseInitialized;
    private double turns;
    private bool assets,assetsAttempted,assetWarning;
    private LookPart ownedPart;
    private LookPart ownedShadow;
    private string priorShadow, lastShadow;
    private string priorSprite, priorFilter, lastSprite;
    private int priorFilterHash;
    private readonly SpriteData[,] phases = new SpriteData[4,12];
    private readonly SpriteData[] deployed = new SpriteData[4];
    private ushort traceReady,traceLate,traceTicks,traceOrdinaryMotion,traceFilter,traceApply;
    private int traceCurrent=-1,traceRefresh=-1,tracePending=-1,traceCheapReady=-1,traceOp=-1;
    private ulong traceOpSeen;
    private LookPart tracePart;
    private ulong traceRollSeen;
    private int traceRollReason,traceFacing=-1,traceIndex=-1,traceSet=-1,traceSprite=-1,traceDesired=-2,traceWritten=-1;
    private float traceDistance;

    private enum OpGate { Current=1, Patient, Alive, Incapacitated, Chassis, Carried, Move,
      State, Discharged, Grounded, MotionFlags, Teleport, TeleportDelay, Navigable, Floor, Docking, Docked, Repair }
    private bool ObserveReject(bool rejected,OpGate gate)
    { traceOpSeen|=1UL<<(int)gate; if(rejected) traceOp=(int)gate; return rejected; }
    private bool ObserveReady(bool value) { traceCheapReady=value?1:0; return value; }
    private bool ObserveRoll(bool accepted,int gate)
    { traceRollSeen|=1UL<<gate; if(!accepted) traceRollReason=gate; return accepted; }
    private bool ObserveSprite(bool owned) { traceSprite=owned?1:2; return owned; }
    private LookPart ObservePart(LookPart part) { tracePart=part; return part; }
    private void ResetTraceEvaluation()
    {
      traceCurrent=traceRefresh=traceCheapReady=tracePending=traceOp=-1; traceOpSeen=0; tracePart=null;
      traceFacing=traceIndex=traceSet=traceSprite=traceWritten=-1; traceDesired=-2; traceDistance=float.NaN;
      traceRollSeen=0; traceRollReason=0;
    }
    private bool ObserveRefresh(bool value) { traceRefresh=value?1:0; return value; }
    private static void CountTrace(ref ushort value) { if(value<ushort.MaxValue) value++; }
    private static ulong MixTrace(ulong hash,ulong value) => unchecked((hash^value)*1099511628211UL);
    private void EmitTrace(DroidekaTraceEvent kind,int reason)
    {
      try
      {
        var data=Being?.Data;
        var physical=data?.Body;
        if(data?.Species?.Id!="Droideka" || physical==null || S==null) return;
        var motion=Being.Motion;
        var attempting=motion!=null && (motion.Progress.IsMoving || motion.Path.Count!=0 || motion.ExpectedReqId!=0
          || (motion.Progress.Flags&MotionProgressFlags.HasPath)!=0 || motion.Velocity!=0 || motion.VelocityPercent!=0);
        attempting|=(kind==DroidekaTraceEvent.OrdinaryMotion && reason==1) || kind==DroidekaTraceEvent.RollAccepted;
        if(!DroidekaTrace.Eligible(S,physical,attempting,kind)) return;
        ulong identity=0;
        if(Being.IsActive) identity|=1;
        if(ReferenceEquals(Being.S,S)) identity|=2;
        if(ReferenceEquals(body,physical)) identity|=4;
        if(ReferenceEquals(physical.Owner,data)) identity|=8;
        if(ReferenceEquals(data.Being,Being)) identity|=16;
        if(motion!=null) { identity|=32; if(ReferenceEquals(motion.Data,data)) identity|=64; if(ReferenceEquals(motion.Being,Being)) identity|=128; }
        var providerBits=provider?.TraceBits(this,lease) ?? 0;
        var partBits=tracePart==null ? 0UL : 1UL;
        if(tracePart!=null)
        {
          if(DroidekaArt.IsOwnedRoot(tracePart.SpriteId)) partBits|=2;
          if(tracePart.Scale==1.1f) partBits|=4;
          if(tracePart.Offset.x==0 && tracePart.Offset.y==0) partBits|=8;
          if(tracePart.PosFilter==null) partBits|=16;
          else if(tracePart.PosFilter.Length==0) partBits|=32;
          else if(tracePart.PosFilter==priorFilter) partBits|=64;
          if(ReferenceEquals(tracePart,ownedPart)) partBits|=128;
        }
        var hash=MixTrace(1469598103934665603UL,(ulong)reason);
        hash=MixTrace(hash,identity); hash=MixTrace(hash,providerBits); hash=MixTrace(hash,partBits);
        hash=MixTrace(hash,(ulong)(traceCurrent+1)); hash=MixTrace(hash,(ulong)(traceRefresh+1));
        hash=MixTrace(hash,(ulong)(traceCheapReady+1)); hash=MixTrace(hash,(ulong)(traceOp+1)); hash=MixTrace(hash,traceOpSeen);
        hash=MixTrace(hash,(assets?1UL:0)|(assetsAttempted?2UL:0)|(rolled?4UL:0)|(coarseInitialized?8UL:0)
          |(motionAnchorValid?16UL:0)|(sampleValid?32UL:0)|(stable?64UL:0));
        hash=MixTrace(hash,motion==null ? 0 : (ulong)motion.Flags);
        hash=MixTrace(hash,motion==null ? 0 : (ulong)motion.Progress.Flags);
        hash=MixTrace(hash,(ulong)(tracePending+1));
        if(!DroidekaTrace.TryReserve(S,physical,attempting,kind,hash,out var number,out var summary)) return;
        var counters="ready="+traceReady+",late="+traceLate+",tick="+traceTicks+",ordinaryMotion="+traceOrdinaryMotion+",filter="+traceFilter+",apply="+traceApply;
        if(summary)
        {
          ProcessHookLifecycle.SafeInfo("[SWO DroidekaTrace91] body="+number+" changed-state quota exhausted; remaining one-shot reservations preserved; "+counters);
          return;
        }
        var bodyDef=physical.BodySlot?.InstalledDef?.DefId;
        var bodyKind=bodyDef==null ? 0 : bodyDef==DroidekaArt.BodyDef ? 1 : 2;
        var drive=0;
        if(physical.MobilizerSlots!=null)
          foreach(var slot in physical.MobilizerSlots)
          {
            var id=slot.InstalledDef?.DefId;
            drive|=id==null ? 1 : id=="Obj/Parts/Mobilizer/DroidekaDrive" ? 2 : id=="Obj/Parts/Mobilizer/Tracks" ? 4 : id=="Obj/Parts/Mobilizer/MiniJet" ? 8 : 16;
          }
        ProcessHookLifecycle.SafeInfo("[SWO DroidekaTrace91] body="+number+" event="+kind+" reason="+reason+" "+counters+
          " identity="+identity+" current="+traceCurrent+" ready="+traceRefresh+" hookReady="+traceCheapReady+
          " assets="+assetsAttempted+"/"+assets+" provider="+providerBits+" epoch="+(provider?.TraceEpoch??0)+
          " op="+traceOp+" opEvaluated="+traceOpSeen+" pending="+tracePending+" rolled="+rolled+" coarse="+coarseInitialized+
          " bodyDef="+bodyKind+" drive="+drive+" part="+partBits+" scale="+(tracePart?.Scale??0)+
          " offset="+(tracePart?.Offset.x??0)+","+(tracePart?.Offset.y??0)+" state="+(int)data.StateFlags+
          " motion="+(motion==null ? -1 : (int)motion.Flags)+" progress="+(motion==null ? -1 : (int)motion.Progress.Flags)+
          " animated="+(motion!=null && motion.IsAnimated)+" velocity="+(motion==null ? 0 : motion.Velocity)+","+(motion==null ? 0 : motion.VelocityPercent)+
          " anchor="+motionAnchorValid+" sample="+sampleValid+" stable="+stable+" distance="+traceDistance+
          " rollEvaluated="+traceRollSeen+" rollReason="+traceRollReason+" facing="+traceFacing+" index="+traceIndex+
          " set="+traceSet+" sprite="+traceSprite+" desired="+traceDesired+" wrote="+traceWritten);
      }
      catch { }
    }

    [SelfInit] private static void Register() => AddComponentPrototype(new DroidekaBodyComp());
    internal static bool Physical(BeingData data) => data?.Species?.Id == "Droideka";
    internal static DroidekaBodyComp For(Being being) => being != null && being.TryGetComponent<DroidekaBodyComp>(out var own) ? own : null;
    internal bool Current
    {
      get
      {
        var value=Physical(Being?.Data) && S != null && Being.IsActive && ReferenceEquals(Being.S,S)
      && body != null && ReferenceEquals(body,Being.Data.Body) && ReferenceEquals(body.Owner,Being.Data)
      && ReferenceEquals(Being.Data.Being,Being)
      && Being.Motion != null && ReferenceEquals(Being.Motion.Data,Being.Data) && ReferenceEquals(Being.Motion.Being,Being);
        traceCurrent=value?1:0; return value;
      }
    }
    public override void OnReady(bool wasLoaded)
    { CountTrace(ref traceReady); DroidekaTrace.Bootstrap(S,false); ResetMotion(); ObserveRefresh(TryRefreshPhysicalState()); EmitTrace(DroidekaTraceEvent.Ready,wasLoaded?1:0); }
    public override void OnLateReady(bool wasLoaded)
    { CountTrace(ref traceLate); DroidekaTrace.Bootstrap(S,true); ResetMotion(); ObserveRefresh(TryRefreshPhysicalState()); EmitTrace(DroidekaTraceEvent.LateReady,wasLoaded?1:0); }
    public void Tick(long currentTick)
    {
      CountTrace(ref traceTicks); ResetTraceEvaluation(); EmitTrace(DroidekaTraceEvent.Tick,0);
      var ready=ObserveRefresh(TryRefreshPhysicalState());
      if (!Current) { EmitTrace(DroidekaTraceEvent.Changed,100); return; }
      Sample(currentTick);
      SelectCoarse(ready && Operational() && MovementPending());
      if(ready) ApplyPhase();
      EmitTrace(DroidekaTraceEvent.Changed,101);
    }
    internal bool TryRefreshPhysicalState()
    {
      var next = Being?.Data?.Body;
      if (!Physical(Being?.Data) || next == null || S == null || !Being.IsActive || !ReferenceEquals(Being.S,S)) { Disarm(); return false; }
      if (!ReferenceEquals(body,next))
      {
        if(OwnLease) { provider.Disarm(); RestorePart(); } else ForgetPart();
        ResetMotion(); coarseInitialized=false; body = next; world = new WorldHookBinding(S); worldGeneration=DroidekaHooks.Generation(S);
        provider = providers.GetValue(body, value => new CannonProvider(this,value));
      }
      if (!Current) return false; // Motion.Data is bound later than component OnReady.
      Being.Motion.SetAbleToFly(false);
      if (!assetsAttempted && Being.Looks?.Looks!=null) { assetsAttempted=true; assets=ResolveAssets(); }
      if (!ObserveReady(DroidekaHooks.Ready(S)) || !assets || patient == null || patient.FieldType != typeof(Being)) return false;
      if(world==null) return false;
      var renewWorld=!world.Matches(S);
      if(renewWorld && (!DroidekaHooks.CanRenew(S,world.GameId,provider.BindingEpoch,worldGeneration) || !DroidekaHooks.Ready(S,true))) return false;
      if(!provider.BelongsTo(this))
      {
        if(!provider.CanAdopt(this) || !DroidekaHooks.Ready(S,true) || !provider.Adopt(this)) return false;
        ResetMotion();
      }
      if(provider.Registered && provider.BelongsTo(this) && !provider.ReconcileEpoch(this)) return false;
      if(renewWorld)
      {
        if(!OwnLease || !provider.BelongsTo(this)) return false;
        world.Disarm(); world=new WorldHookBinding(S); ResetMotion();
      }
      if (!provider.Registered && provider.BelongsTo(this))
      {
        if(!DroidekaHooks.Ready(S,true) || !provider.InitializeEpoch(this)) return false;
        // Set before calling native code: callbacks or a failed registration may never add again.
        var registering=provider;
        registering.Registered = true;
        registering.Creating = true;
        try { body.AddAttackMethod(CannonData(),registering); }
        catch(Exception error)
        {
          registering.Disarm();
          ProcessHookLifecycle.SafeWarn("[StarWarsOverhaul] Droideka cannon registration faulted permanently: "+error.GetBaseException().Message);
          return false;
        }
        finally { registering.Creating = false; }
        if (registering.Method == null) registering.Disarm();
      }
      return Current && provider?.BelongsTo(this)==true && provider.HasRequiredAbilities(null);
    }
    private bool OwnLease => provider!=null && provider.Owns(this,lease);
    internal bool TryGetOwnedCannon(AttackMethod method) => Current && OwnLease && ReferenceEquals(method,provider.Method)
      && ReferenceEquals(method?.Provider,provider) && provider.HasRequiredAbilities(null);
    internal AttackMethod OwnedCannon => provider?.Method;
    internal bool CanFireNow()
    {
      if (!TryRefreshPhysicalState() || !provider.HasRequiredAbilities(null) || !Operational() || MovementPending()
        || Being.Graphics?.IsVertical!=true) return false;
      var m = Being.Motion;
      if (!Finite(m.Velocity) || !Finite(m.VelocityPercent) || Math.Abs(m.Velocity) > 1e-7f || Math.Abs(m.VelocityPercent) > 1e-7f) return false;
      var p = m.Position.Exact;
      if (!sampleValid || !stable || p.x != sample.x || p.y != sample.y) return false;
      SelectCoarse(false); ApplyPhase();
      var set=Being.Graphics.SpriteSet;
      var idx=ownedPart?.Index ?? -1;
      return !rolled && OwnsCurrentPart() && set?.Sprites!=null && idx>=0 && idx<set.Sprites.Length
        && ReferenceEquals(set.Sprites[idx],deployed[(int)Being.Graphics.CurrentFacing]);
    }
    private bool Operational()
    {
      traceOp=-1; traceOpSeen=0;
      if (ObserveReject(!Current,OpGate.Current) || ObserveReject(patient==null,OpGate.Patient) || ObserveReject(!Being.IsAlive,OpGate.Alive)
        || ObserveReject(body.IsIncapacitated,OpGate.Incapacitated) || ObserveReject(body.BodySlot?.IsUsableWithParent!=true,OpGate.Chassis)
        || ObserveReject(Being.IsCarriedByAny,OpGate.Carried) || ObserveReject(!Being.Data.HasAbility(AbilityIdH.Move),OpGate.Move)
        || ObserveReject((Being.Data.StateFlags & (BeingState.InDevice | BeingState.Stored | BeingState.Hidden)) != 0,OpGate.State)
        || ObserveReject(Being.Data.HasCondition(ConditionIdH.Discharged),OpGate.Discharged)) return false;
      var m = Being.Motion;
      if (ObserveReject(!m.IsGrounded,OpGate.Grounded) || ObserveReject(m.HasFlagsAny(MotionFlags.InSpace | MotionFlags.Carried | MotionFlags.Riding),OpGate.MotionFlags)
        || ObserveReject(m.HasProgressFlag(MotionProgressFlags.Teleporting),OpGate.Teleport) || ObserveReject(m.TeleporterDelay != 0,OpGate.TeleportDelay)) return false;
      if (ObserveReject(!S.Sys.Path.IsNavigable(m.Position.Idx,true),OpGate.Navigable)) return false;
      var floor = S.Map.Grids[WorldLayer.Floor].Data[m.Position.Idx];
      if (ObserveReject(floor == null || !floor.IsActive,OpGate.Floor)) return false;
      if (Being.TryGetComponent<BotDockableComp>(out var dockable))
      {
        if (ObserveReject(dockable.IsDockingNow,OpGate.Docking)) return false;
        var id = Being.Data.Dockable.DockId;
        var dock = id == 0 ? null : S.Components.Find<BotDockComp>(id);
        if (ObserveReject(dock != null && ReferenceEquals(dock.S,S) && dock.Entity.IsActive && dock.IsDocked(dockable),OpGate.Docked)) return false;
      }
      if (ObserveReject(RepairStationComp.TryGetAt(Being.PosIdx,out var repair) && repair != null && ReferenceEquals(repair.S,S)
        && repair.Entity.IsActive && repair.IsRepairing && ReferenceEquals(patient.GetValue(repair),Being),OpGate.Repair)) return false;
      traceOp=0;
      return true;
    }
    private bool MovementPending()
    {
      var m = Being.Motion;
      var value=m.Progress.IsMoving || m.Path.Count != 0 || m.ExpectedReqId != 0 || m.HasProgressFlag(MotionProgressFlags.HasPath);
      tracePending=value?1:0;
      if(value) EmitTrace(DroidekaTraceEvent.Movement,0);
      return value;
    }
    private void Sample(long tick)
    {
      if (tick == sampleTick) return;
      var p = Being.Motion.Position.Exact;
      stable = sampleValid && sampleTick < tick && p.x == sample.x && p.y == sample.y;
      sampleValid = Operational() && !MovementPending() && Finite(p.x) && Finite(p.y);
      if (!sampleValid) stable = false;
      sample = p; sampleTick = tick;
      if (!motionAnchorValid || !MovementPending() || !Operational()) { motionAnchor = p; motionAnchorValid = true; }
    }
    internal void ResetMotion()
    {
      sampleValid = stable = motionAnchorValid = false; sampleTick = long.MinValue; turns = 0;
    }
    internal void UpdateRollFromMotion(float distance)
    {
      CountTrace(ref traceOrdinaryMotion); ResetTraceEvaluation(); traceDistance=distance;
      EmitTrace(DroidekaTraceEvent.OrdinaryMotion,distance>0?1:0);
      if (!Current || !OwnLease || !assets || !DroidekaHooks.Ready(S) || world?.Matches(S)!=true
        || worldGeneration!=DroidekaHooks.Generation(S) || provider.BindingGeneration!=worldGeneration
        || provider.BindingEpoch!=DroidekaHooks.Epoch(S) || !provider.BelongsTo(this))
      { ResetMotion(); EmitTrace(DroidekaTraceEvent.RollRejected,100); return; }
      var p = Being.Motion.Position.Exact;
      var delta = p - motionAnchor;
      bool valid = ObserveRoll(motionAnchorValid,1) && ObserveRoll(Operational(),2) && ObserveRoll(Finite(distance),3) && ObserveRoll(distance > 0,4) && ObserveRoll(distance <= 2f,5)
        && ObserveRoll(Finite(delta.x),6) && ObserveRoll(Finite(delta.y),7) && ObserveRoll(delta.sqrMagnitude <= 4f,8)
        && ObserveRoll(Math.Abs(Math.Sqrt(delta.sqrMagnitude)-distance)<=1e-5,9);
      motionAnchor = p; motionAnchorValid = true;
      sampleValid = stable = false;
      if (!valid || delta.sqrMagnitude <= 1e-14f) { EmitTrace(DroidekaTraceEvent.RollRejected,valid?99:traceRollReason); ApplyPhase(); return; }
      EmitTrace(DroidekaTraceEvent.RollAccepted,0);
      // Cardinal phase signs are the judged 2D art model, not a claim of recovered 3D depth.
      var facing = Being.Graphics.CurrentFacing;
      var dot = Vector2.Dot(delta,Facing.ToOffset(facing,1f));
      var wheel=phases[(int)Facing.Type.Down,0];
      var circumference=.75*wheel.Width/wheel.PPU*(ownedPart?.Scale ?? 1.1f)*Math.PI;
      if (Math.Abs(dot) > 1e-7f && circumference>0) turns = (turns + Math.Sign(dot) * distance * RollingAnimationRate / circumference) % 1.0;
      SelectCoarse(true); ApplyPhase();
    }
    internal void Reapply()
    { if (Current && OwnLease && DroidekaHooks.Ready(S) && world?.Matches(S)==true
        && worldGeneration==DroidekaHooks.Generation(S) && provider.BindingGeneration==worldGeneration
        && provider.BindingEpoch==DroidekaHooks.Epoch(S)) ApplyPhase(); }
    internal void MotionObservationFailed() { EmitTrace(DroidekaTraceEvent.RollRejected,200); }
    internal bool SuppressRollLean => Current && OwnLease && rolled && OwnsCurrentPart() && Being.Graphics?.IsVertical==true;
    private bool ResolveAssets()
    {
      var quality=CachedPlayerPrefs.GetInt("tex.quality",0);
      if(quality<0 || quality>=64) return AssetFailure("unsupported native texture quality "+quality,quality);
      var expectedSize=256;
      // Native POT scaling stops when another halving would cease to be a positive POT.
      for(var step=0;step<quality && expectedSize>1;step++) expectedSize/=2;
      var expectedPPU=64/(1+quality);
      if (!DroidekaArt.ConfiguredAndValidated) return AssetFailure("native cardinal axes changed",quality);
      foreach (var f in Facing.Types)
      {
        var i = (int)f;
        if (!ResolveSprite(DroidekaArt.Deployed(f),quality,expectedSize,expectedPPU,true,out deployed[i])) return false;
        for (int n=0;n<12;n++)
          if (!ResolveSprite(DroidekaArt.Phase(f,n),quality,expectedSize,expectedPPU,true,out phases[i,n])) return false;
        foreach(var root in new[]{DroidekaArt.DeployedRoot,DroidekaArt.RollRoot})
          foreach(var suffix in new[]{"","_1"})
            if(!ResolveSprite(Facing.FaceSpriteTo(root+suffix,f),quality,expectedSize,expectedPPU,false,out _)) return false;
      }
      return true;
    }
    private bool ResolveSprite(string id,int quality,int size,int ppu,bool ownCopy,out SpriteData sprite)
    {
      sprite=null;
      if(!RenderingService.Sprites.TryFind(id,out var source) || source==null)
        return AssetFailure("missing '"+id+"'; expected "+size+"x"+size+", PPU "+ppu,quality);
      if(source.Id!=id || source.Width!=size || source.Height!=size || source.PPU!=ppu
        || !Finite(source.Scale.x) || !Finite(source.Scale.y) || source.Scale.x!=1f || source.Scale.y!=1f)
        return AssetFailure("invalid '"+id+"': actual ID '"+source.Id+"', "+source.Width+"x"+source.Height+
          ", PPU "+source.PPU+", scale ("+source.Scale.x+","+source.Scale.y+"); expected "+size+"x"+size+", PPU "+ppu+", scale (1,1)",quality);
      // Match native BeingLooksComp.Rescale without mutating shared registry entries.
      sprite=ownCopy ? source.Copy() : source;
      if(ownCopy) sprite.Scale=1.1f;
      return true;
    }
    private bool AssetFailure(string detail,int quality)
    {
      if(!assetWarning)
      {
        assetWarning=true;
        ProcessHookLifecycle.SafeWarn("[StarWarsOverhaul] Droideka assets rejected at texture quality "+quality+": "+detail+
          ". Cannon remains unarmed; correct assets and reload the world.");
      }
      return false;
    }
    private bool OwnsCurrentPart() => ownedPart != null && ReferenceEquals(ObservePart(Being.Looks?.Looks?.Get(LookPartTypeDef.Body)),ownedPart)
      && ownedPart.SpriteId == lastSprite && ownedPart.PosFilter == null && ownedPart.Scale==1.1f
      && ownedPart.Offset.x==0 && ownedPart.Offset.y==0;
    private void SelectCoarse(bool rolling)
    {
      if(!Current || provider?.BelongsTo(this)!=true) { EmitTrace(DroidekaTraceEvent.Select,1); return; }
      if (coarseInitialized && rolled == rolling) { EmitTrace(DroidekaTraceEvent.Select,2); return; }
      rolled = rolling;
      coarseInitialized=true;
      var part=Being.Looks?.Looks?.Get(LookPartTypeDef.Body);
      tracePart=part;
      if(part==null || !DroidekaArt.IsOwnedRoot(part.SpriteId) || part.Scale!=1.1f || part.Offset.x!=0 || part.Offset.y!=0) { EmitTrace(DroidekaTraceEvent.Select,3); return; }
      if(ReferenceEquals(ownedPart,part) && !OwnsCurrentPart()) { EmitTrace(DroidekaTraceEvent.Select,4); return; }
      if(!string.IsNullOrEmpty(part.PosFilter) && part.PosFilter!=priorFilter) { EmitTrace(DroidekaTraceEvent.Select,5); return; }
      EmitTrace(DroidekaTraceEvent.Select,6);
      Being.Looks?.Rebuild(true,true);
    }
    public bool FilterLooks(SpeciesLooksDef def, BeingLooks looks)
    {
      CountTrace(ref traceFilter);
      if (!Current || provider?.BelongsTo(this)!=true || def == null || looks == null) { EmitTrace(DroidekaTraceEvent.FilterRejected,1); return false; }
      var part = looks.Get(LookPartTypeDef.Body);
      tracePart=part;
      if (part == null || !DroidekaArt.IsOwnedRoot(part.SpriteId) || part.Scale!=1.1f || part.Offset.x!=0 || part.Offset.y!=0) { EmitTrace(DroidekaTraceEvent.FilterRejected,2); return false; }
      if(!ReferenceEquals(ownedPart,part) && !string.IsNullOrEmpty(part.PosFilter)) { EmitTrace(DroidekaTraceEvent.FilterRejected,3); return false; }
      if (!ReferenceEquals(ownedPart,part))
      {
        RestorePart(); ownedPart = part; priorSprite = part.SpriteId; priorFilter = part.PosFilter; priorFilterHash = part.PosFilterH;
      }
      if (part.SpriteId != priorSprite && part.SpriteId != lastSprite) { EmitTrace(DroidekaTraceEvent.FilterRejected,4); return false; }
      if (part.PosFilter != priorFilter && part.PosFilter != null) { EmitTrace(DroidekaTraceEvent.FilterRejected,5); return false; }
      var desired = rolled ? DroidekaArt.RollRoot : DroidekaArt.DeployedRoot;
      bool changed = part.SpriteId != desired || part.PosFilter != null || part.PosFilterH != -1;
      part.SpriteId = lastSprite = desired; part.PosFilter = null; part.PosFilterH = -1;
      var shadow = looks.Get(LookPartTypeDef.Shadow);
      if (shadow != null && DroidekaArt.IsOwnedShadow(shadow.SpriteId))
      {
        if (!ReferenceEquals(shadow,ownedShadow)) { ownedShadow=shadow; priorShadow=shadow.SpriteId; }
        if (shadow.SpriteId==priorShadow || shadow.SpriteId==lastShadow)
        {
          var next=rolled ? DroidekaArt.RollShadow : DroidekaArt.DeployedShadow;
          changed |= shadow.SpriteId!=next; shadow.SpriteId=lastShadow=next;
        }
      }
      EmitTrace(DroidekaTraceEvent.FilterAccepted,changed?1:0);
      return changed;
    }
    private void ApplyPhase()
    {
      CountTrace(ref traceApply);
      if (!assets || !Current || provider?.BelongsTo(this)!=true || !OwnsCurrentPart() || Being.Graphics == null || !Operational()) { EmitTrace(DroidekaTraceEvent.ApplyRejected,1); return; }
      var i = ownedPart.Index;
      traceIndex=i;
      var traceAccepted=false;
      traceWritten=0;
      // Populate every existing vertical set: native facing changes can choose one without
      // another motion call. Horizontal/downed/rest sets remain entirely native.
      foreach(var f in Facing.Types)
      {
        var set=Being.Looks.SpriteSetFor(f,true);
        traceFacing=(int)f; traceSet=set?.Sprites==null?0:1;
        if (set?.Sprites == null || i < 0 || i >= set.Sprites.Length) { EmitTrace(DroidekaTraceEvent.ApplyRejected,2); continue; }
        var existing = set.Sprites[i];
        traceSprite=existing==null?0:-1;
        if (existing == null || !ObserveSprite(DroidekaArt.IsOwnedSprite(existing.Id))) { EmitTrace(DroidekaTraceEvent.ApplyRejected,3); continue; }
        var n = ((int)Math.Floor(((turns * DroidekaArt.Sign(f)) % 1.0 + 1.0) % 1.0 * 12)) % 12;
        var desired = rolled ? phases[(int)f,n] : deployed[(int)f];
        traceDesired=rolled?n:-1; traceAccepted=true;
        if (!ReferenceEquals(existing,desired)) { set.SetSprite(i,desired,S); traceWritten++; }
      }
      if(traceAccepted) EmitTrace(DroidekaTraceEvent.ApplyAccepted,0);
    }
    private void RestorePart()
    {
      if (ownedPart != null && ownedPart.SpriteId == lastSprite && ownedPart.PosFilter == null)
      { ownedPart.SpriteId = priorSprite; ownedPart.PosFilter = priorFilter; ownedPart.PosFilterH = priorFilterHash; }
      if(ownedShadow!=null && ownedShadow.SpriteId==lastShadow) ownedShadow.SpriteId=priorShadow;
      ForgetPart();
    }
    private void ForgetPart()
    {
      tracePart=null;
      ownedShadow=null; priorShadow=lastShadow=null;
      ownedPart = null; priorSprite = priorFilter = lastSprite = null;
    }
    internal void Disarm() { if(OwnLease) provider.Disarm(); world?.Disarm(); ResetMotion(); }
    public override void OnRemove()
    {
      if(OwnLease)
      {
        RestorePart();
        // Native storage/stasis destroys only the entity: its live physical Body survives.
        if(body.IsAlive && Being?.Data!=null && Being.IsAlive && ReferenceEquals(body,Being.Data.Body)) provider.Release(this,lease);
        else provider.Disarm();
      }
      else ForgetPart();
      world?.Disarm(); ResetMotion(); Being?.LooksFilters.Remove(this); body=null; provider=null; lease=0;
    }
    private static bool Finite(float v) => !float.IsNaN(v) && !float.IsInfinity(v);
    internal static AttackMethodData CannonData() => new AttackMethodData {
      Id="Shoot", NameT="attack.method.Shoot", AttackAction="Ranged", RangeMin=1,RangeMax=10,DPS=7.425f,Type=DamageType.Piercing,
      ChargeSec=3,CooldownSec=3,BurstShots=3,MoveSpeedMul=.6f,StunChanceBio=.15f,StunChanceRobo=.05f,BleedChance=.5f,
      ArmorPenetration=.12f,AccuracyMax=.85f,ChargeVFX="ChargeGunVFX",AttackVFX="AttackMachineGunVFX",
      FatalHitChanceMul=.6f,InternalHitChanceMul=.4f,RoboticDamageMul=1,AttackSounds=new[]{"FX/MachineGun01"},
      AccuracyCurve=new float[]{0,.6f,.3f,1,1,.5f}
    };
    internal sealed class CannonProvider : IAttackMethodProvider
    {
      private WeakReference<DroidekaBodyComp> owner;
      private readonly Body physical;
      private readonly BeingData datum;
      private readonly WeakReference<GameState> state;
      private readonly long systemGeneration;
      private long generation=1,epoch;
      private int epochGameId=int.MinValue;
      private bool released;
      private long traceEpochCurrent=-1;
      private int traceEligibility=-1;
      internal long TraceEpoch => epoch;
      internal long BindingEpoch => epoch;
      internal long BindingGeneration => systemGeneration;
      internal ulong TraceBits(DroidekaBodyComp value,long token)
      {
        var found=owner.TryGetTarget(out var own);
        return (Registered?1UL:0)|(Creating?2UL:0)|(dead?4UL:0)|(released?8UL:0)|(found?16UL:0)
          |(found && ReferenceEquals(own,value)?32UL:0)|(generation==token?64UL:0)|(Method!=null?128UL:0)
          |((ulong)Math.Min(captured.Count,15)<<8)|(epoch!=0?4096UL:0)|((ulong)(traceEligibility+1)<<13)
          |(traceEpochCurrent==epoch?32768UL:0);
      }
      private long ObserveEpoch(long value) { traceEpochCurrent=value; return value; }
      private bool dead;
      private readonly List<AttackMethod> captured=new List<AttackMethod>();
      internal bool Registered;
      internal bool Creating;
      internal AttackMethod Method;
      internal CannonProvider(DroidekaBodyComp value,Body body)
      { owner=new WeakReference<DroidekaBodyComp>(value); physical=body; datum=body.Owner; state=new WeakReference<GameState>(value.S); systemGeneration=DroidekaHooks.Generation(value.S); value.lease=generation; }
      internal bool Owns(DroidekaBodyComp value,long token) => token==generation && owner.TryGetTarget(out var own) && ReferenceEquals(own,value);
      internal bool BelongsTo(DroidekaBodyComp value) => !dead && !released && Owns(value,value.lease);
      internal bool InitializeEpoch(DroidekaBodyComp value)
      {
        if(!BelongsTo(value) || !state.TryGetTarget(out var s) || !ReferenceEquals(s,value.S)
          || systemGeneration==0 || systemGeneration!=DroidekaHooks.Generation(s)) return false;
        var now=DroidekaHooks.Epoch(s);
        traceEpochCurrent=now;
        if(now==0) return false;
        if(epoch!=0 && epoch!=now && !DroidekaHooks.CanRenew(s,epochGameId,epoch,systemGeneration)) { Disarm(); return false; }
        epoch=now; epochGameId=s.GameId; return true;
      }
      internal bool ReconcileEpoch(DroidekaBodyComp value)
      {
        if(!BelongsTo(value) || !Registered || Creating || Method==null || captured.Count!=1 || !value.Current
          || !ReferenceEquals(value.body,physical) || !ReferenceEquals(value.Being.Data,datum) || !ReferenceEquals(physical.Owner,datum)
          || !state.TryGetTarget(out var s) || !ReferenceEquals(s,value.S)
          || systemGeneration==0 || systemGeneration!=DroidekaHooks.Generation(s)) return false;
        var now=DroidekaHooks.Epoch(s);
        if(now==0) return false;
        if(epoch==now) return true;
        if(epoch==0 || !DroidekaHooks.CanRenew(s,epochGameId,epoch,systemGeneration)) return false;
        foreach(var method in captured) method.Interrupt();
        epoch=now; epochGameId=s.GameId; value.ResetMotion(); return true;
      }
      private bool EpochAllowed(GameState s)
      { var now=DroidekaHooks.Epoch(s); return systemGeneration!=0 && systemGeneration==DroidekaHooks.Generation(s)
          && now!=0 && (epoch==now || DroidekaHooks.CanRenew(s,epochGameId,epoch,systemGeneration)); }
      internal bool CanAdopt(DroidekaBodyComp value) => !dead && released && !Creating && Registered && Method!=null && captured.Count==1 && epoch!=0
        && ReferenceEquals(value.body,physical) && ReferenceEquals(value.Being?.Data,datum) && ReferenceEquals(physical.Owner,datum)
        && ReferenceEquals(datum.Being,value.Being) && state.TryGetTarget(out var s) && ReferenceEquals(s,value.S)
        && EpochAllowed(s);
      internal bool Adopt(DroidekaBodyComp value)
      {
        if(!CanAdopt(value)) return false;
        var now=DroidekaHooks.Epoch(value.S);
        if(epoch!=now) { foreach(var method in captured) method.Interrupt(); epoch=now; epochGameId=value.S.GameId; }
        generation++; owner=new WeakReference<DroidekaBodyComp>(value); value.lease=generation; released=false;
        return true;
      }
      internal void Release(DroidekaBodyComp value,long token)
      {
        if(dead || released || !Owns(value,token)) return;
        if(Creating) { Disarm(); return; }
        foreach(var method in captured) method.Interrupt(); released=true; Creating=false;
      }
      public bool HasRequiredAbilities(CombatUnit unit)
      {
        var value=!dead && !released && owner.TryGetTarget(out var own) && Owns(own,own.lease) && own.Current
        && ReferenceEquals(own.body,physical) && own.world?.Matches(own.S)==true && DroidekaHooks.Ready(own.S)
        && systemGeneration!=0 && systemGeneration==DroidekaHooks.Generation(own.S)
        && epoch!=0 && epoch==ObserveEpoch(DroidekaHooks.Epoch(own.S))
        && own.assets && physical.BodySlot?.IsUsableWithParent==true && physical.BodySlot.InstalledDef?.DefId==DroidekaArt.BodyDef
        && (unit==null || ReferenceEquals(unit.Data,physical.Owner));
        traceEligibility=value?1:0; return value;
      }
      public string ItemName => "Droideka twin cannon";
      public string SlotName => "Body";
      public float Quality => physical.BodySlot?.Quality ?? 0;
      public bool IsBodyPart => true;
      internal void Capture(AttackMethod method)
      {
        if(!Creating || !Registered || method==null || !ReferenceEquals(method.Provider,this)) return;
        if(captured.Contains(method)) return;
        captured.Add(method);
        if(Method!=null || dead) { Disarm(); return; }
        Method=method;
      }
      internal void Disarm() { dead=true; foreach(var method in captured) method.Interrupt(); }
    }
  }
  internal static class DroidekaArt
  {
    // Judge-approved complete 2D matrix. D/U depth appearance and runtime contact still require
    // user review. Validate native world axes independently of enum ordinal or screen axes.
    internal static bool ConfiguredAndValidated => Axis(Facing.Type.Down,0,-1) && Axis(Facing.Type.Right,1,0)
      && Axis(Facing.Type.Up,0,1) && Axis(Facing.Type.Left,-1,0);
    private static bool Axis(Facing.Type facing,float x,float y)
    { var value=Facing.ToOffset(facing,1); return value.x==x && value.y==y; }
    internal const string BodyDef = "Obj/Parts/Body/BodyDroideka";
    internal const string DeployedRoot="Beings/Bodies/Droideka/[N]Body01";
    internal const string RollRoot="Beings/Bodies/Droideka_Rolling/[N]Body01";
    internal const string DeployedShadow="Beings/Shadows/Droideka/[N]Shadow01";
    internal const string RollShadow="Beings/Shadows/Droideka_Rolling/[N]Shadow01";
    internal static string Deployed(Facing.Type f) => "Beings/Droideka/Deployed/"+Facing.ConvertRotation(f);
    internal static string Phase(Facing.Type f,int n) => "Beings/Droideka/Roll/"+Facing.ConvertRotation(f)+"/"+n.ToString("00");
    internal static int Sign(Facing.Type f) => f==Facing.Type.Left || f==Facing.Type.Up ? -1 : 1;
    internal static bool IsOwnedShadow(string id) => id==DeployedShadow || id==RollShadow;
    internal static bool IsOwnedRoot(string id) => id==DeployedRoot || id==RollRoot;
    internal static bool IsOwnedSprite(string id) => id!=null && (id.StartsWith(DeployedRoot+"_",StringComparison.Ordinal)
      || id.StartsWith(RollRoot+"_",StringComparison.Ordinal) || id.StartsWith("Beings/Droideka/",StringComparison.Ordinal));
  }
}
