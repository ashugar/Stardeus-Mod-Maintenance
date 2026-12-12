using System;
using Game.CodeGen;
using Game.Constants;
using Game.Data;
using Game.Rendering;
using Game.Systems.Creatures;
using Game.Systems.Motion;
using Game.Systems.Rendering;
using Game.Utils;
using UnityEngine;

namespace Game.Components
{
  // Presentation only. Native abilities, anatomy, movement and animation own gameplay.
  public sealed class ConvorVisualComp : BaseComponent<ConvorVisualComp>, ILooksFilter, ITickListener
  {
    internal const string GroundRoot = ConvorMotionSample.GroundRoot;
    internal const string FlightRoot = ConvorMotionSample.FlightRoot;
    private Being owner;
    private object physicalBody;
    private BeingLooks ownerLooks;
    private LookPart part;
    private int ownerId;
    private bool released, assetsReady, writing, wrote;
    private int assetAttempts;
    private long assetAttemptTick = long.MinValue;
    private string lastSprite, lastFilter;
    private int lastFilterHash;
    private float lastScale;
    private Vector2 lastOffset;
    private readonly ConvorMotionSample sample = new ConvorMotionSample();

    [SelfInit] private static void Register() => AddComponentPrototype(new ConvorVisualComp());
    public override void OnReady(bool wasLoaded) { Forget(); released = false; }
    public override void OnLateReady(bool wasLoaded) => Reconcile();
    public void Tick(long currentTick) => Reconcile();

    private bool IdentityValid() => !released && Being != null && Being.Data?.Body != null
      && Being.Species?.Id == "Convor" && S != null && GameState.IsCurrent(S)
      && ReferenceEquals(Being.S, S) && EntityId != 0 && Being.IsActive;

    private bool Bind(BeingLooks looks)
    {
      if (!IdentityValid() || looks == null) return false;
      if (!ReferenceEquals(owner, Being) || !ReferenceEquals(physicalBody, Being.Data.Body)
        || !ReferenceEquals(ownerLooks, looks) || ownerId != EntityId)
      {
        Forget(); owner = Being; physicalBody = Being.Data.Body; ownerLooks = looks; ownerId = EntityId;
      }
      var next = looks.Get(LookPartTypeDef.Body);
      if (!ReferenceEquals(next, part)) { part = next; wrote = false; sample.Reset(); }
      return part != null;
    }

    private bool CanShowFlight()
    {
      var motion = Being?.Motion;
      return IdentityValid() && motion != null && ReferenceEquals(motion.Data, Being.Data)
        && Being.IsAlive && !Being.Data.Body.IsIncapacitated && Being.Data.Body.BodySlot?.IsUsableWithParent == true
        && motion.IsFlying && !motion.IsImmobilized && !motion.IsRiding && Being.Carrier == null
        && !Being.IsHidden && !Being.Data.HasStateFlag(BeingState.InDevice)
        && motion.TeleporterDelay == 0 && !motion.Progress.IsTeleporting
        && motion.Progress.IsMoving && !motion.HasProgressFlag(MotionProgressFlags.Blocked);
    }

    private bool DesiredFlight()
    {
      var motion = Being?.Motion;
      if (motion == null) { sample.Reset(); return false; }
      var p = motion.Position.Exact;
      return sample.Observe(S.Clock.Ticks, p.x, p.y, CanShowFlight()) && AssetsReady();
    }

    private bool AssetsReady()
    {
      if (assetsReady || assetAttempts >= 4 || assetAttemptTick == S.Clock.Ticks) return assetsReady;
      assetAttempts++; assetAttemptTick = S.Clock.Ticks; assetsReady = true;
      foreach (var root in new[] { GroundRoot, FlightRoot })
        foreach (var suffix in new[] { "", "_1", "_H" })
          foreach (var direction in new[] { "_D", "_L", "_U", "_R" })
            if (!RenderingService.Sprites.TryFind(root + suffix + direction, out var unused)) assetsReady = false;
      // Asset failure is deliberately a folded native-ground appearance, never a motion change.
      return assetsReady;
    }

    private SpeciesLooksPartDef BodyDef(SpeciesLooksDef definition)
    {
      if (definition?.PartDefs == null) return null;
      foreach (var item in definition.PartDefs) if (item.Type == LookPartTypeDef.Body) return item;
      return null;
    }

    private bool Ownable(SpeciesLooksPartDef definition)
    {
      if (part == null || definition == null) return false;
      if (part.SpriteId != GroundRoot && part.SpriteId != FlightRoot) return false;
      if (wrote) return part.SpriteId == lastSprite && part.PosFilter == lastFilter
        && part.PosFilterH == lastFilterHash && part.Scale == lastScale && part.Offset == lastOffset;
      // Accept our serialized flight root after load, but never adopt arbitrary visual fields.
      return ConvorMotionSample.InitialFields(part.SpriteId, part.Scale, definition.Scale,
        part.Offset == definition.Offset, part.PosFilter, definition.PositionFilter);
    }

    private void Reconcile()
    {
      if (writing || !IdentityValid() || Being.Looks?.Looks == null || !Bind(Being.Looks.Looks)) return;
      var definition = BodyDef(Being.Looks.LooksDef);
      var fly = DesiredFlight();
      if (!Ownable(definition)) return;
      if (Matches(fly, definition)) return;
      writing = true;
      try { Being.Looks.Rebuild(true, false); }
      finally { writing = false; }
    }

    private bool Matches(bool fly, SpeciesLooksPartDef definition) => part.SpriteId == (fly ? FlightRoot : GroundRoot)
      && part.Scale == (fly ? 1.4f : definition.Scale)
      && part.PosFilter == (fly ? null : definition.PositionFilter)
      && (!fly || part.PosFilterH == -1);

    public bool FilterLooks(SpeciesLooksDef looksDef, BeingLooks looks)
    {
      if (!Bind(looks)) return false;
      var definition = BodyDef(looksDef);
      var fly = DesiredFlight();
      if (!Ownable(definition) || Matches(fly, definition)) return false;
      part.SpriteId = fly ? FlightRoot : GroundRoot;
      part.Scale = fly ? 1.4f : definition.Scale;
      part.PosFilter = fly ? null : definition.PositionFilter;
      part.PosFilterH = ConvorMotionSample.FilterHash(part.PosFilter);
      lastSprite = part.SpriteId; lastScale = part.Scale; lastFilter = part.PosFilter;
      lastFilterHash = part.PosFilterH; lastOffset = part.Offset; wrote = true;
      // Native RebuildSprites sees true and refreshes the avatar only at a pose edge.
      // Surgery preview is separately cached; invalidate its already-built views at that edge.
      looks.SurgeryPreview?.Rebuild(Being.Data);
      return true;
    }

    public override void OnRemove()
    {
      var restored = false;
      if (ReferenceEquals(owner, Being) && ReferenceEquals(ownerLooks, Being?.Looks?.Looks))
      {
        var definition = BodyDef(Being.Looks.LooksDef);
        if (wrote && Ownable(definition))
        {
          part.SpriteId = GroundRoot; part.Scale = definition.Scale;
          part.PosFilter = definition.PositionFilter; part.PosFilterH = ConvorMotionSample.FilterHash(part.PosFilter);
          restored = true;
        }
      }
      Being?.LooksFilters.Remove(this);
      // A standalone component removal can leave an active being. Refresh that same owner;
      // entity/world teardown does not recreate renderers or preview textures.
      try
      {
        if (restored && IdentityValid())
        {
          Being.Looks.Rebuild(true, false);
          Being.Data.Avatar.Rebuild(Being.Data);
          ownerLooks.SurgeryPreview?.Rebuild(Being.Data);
        }
      }
      finally { Forget(); released = true; }
    }

    private void Forget()
    {
      owner = null; physicalBody = null; ownerLooks = null; part = null; ownerId = 0;
      wrote = false; assetAttempts = 0; assetAttemptTick = long.MinValue; assetsReady = false; sample.Reset();
      lastSprite = lastFilter = null; lastScale = 0; lastFilterHash = 0; lastOffset = default;
    }
  }

}


