using System;
using System.Reflection;
using Game.CodeGen;
using Game.Constants;
using Game.Data;
using Game.Systems.Creatures;
using Game.Utils;
using KL.Utils;

namespace Game.Components
{
  // This component derives an appearance only. Native docking, repair and needs own state.
  public sealed class PitDroidVisualComp : BaseComponent<PitDroidVisualComp>, ILooksFilter, ITickListener
  {
    private static readonly FieldInfo repairPatient = FindRepairPatient();
    private static bool warned;
    private static bool repairReadFailed;
    private Being owner;
    private BeingLooks ownerLooks;
    private int ownerEntityId;
    private bool initialized;
    private bool lastFold;
    private int lastMobilizer;
    private readonly PartOwnership head = new PartOwnership();
    private readonly PartOwnership body = new PartOwnership();

    [SelfInit]
    private static void Register() => AddComponentPrototype(new PitDroidVisualComp());

    private static FieldInfo FindRepairPatient()
    {
      var field = typeof(RepairStationComp).GetField("currentBeing", BindingFlags.Instance | BindingFlags.NonPublic);
      return field != null && field.FieldType == typeof(Being) && !field.IsStatic ? field : null;
    }

    public override void OnReady(bool wasLoaded) => ResetIdentity();
    public override void OnLateReady(bool wasLoaded) => Reconcile();
    public void Tick(long currentTick) => Reconcile();

    private bool Eligible() => Being != null && Being.Data != null && Being.Species?.Id == "PitDroid"
      && S != null && ReferenceEquals(Being.S, S) && Being.IsActive && EntityId != 0;

    private void ResetIdentity()
    {
      owner = null;
      ownerLooks = null;
      ownerEntityId = 0;
      initialized = false;
      head.Forget();
      body.Forget();
    }

    private void TrackIdentity(BeingLooks looks)
    {
      if (ReferenceEquals(owner, Being) && ReferenceEquals(ownerLooks, looks) && ownerEntityId == EntityId) return;
      ResetIdentity();
      owner = Being;
      ownerLooks = looks;
      ownerEntityId = EntityId;
    }

    private bool CorrectOrder()
    {
      var filters = Being.LooksFilters;
      var ownIndex = filters.IndexOf(this);
      for (var index = 0; index < filters.Count; index++)
        if (filters[index] is MobilizerVisualComp) return ownIndex >= 0 && ownIndex < index;
      return false;
    }

    private void Reconcile()
    {
      if (!Eligible() || Being.Looks?.Looks == null) return;
      TrackIdentity(Being.Looks.Looks);
      if (!CorrectOrder()) { Warn("filter ordering is unavailable; folded appearance disabled"); return; }
      var fold = ShouldFold();
      var mobilizer = MobilizerState();
      if (initialized && fold == lastFold && mobilizer == lastMobilizer) return;
      // Our rebuild also runs native filters. Do not request it over a foreign animation.
      if (HasForeignFilter()) return;
      try
      {
        Being.Looks.Rebuild(true, true);
        lastFold = fold;
        lastMobilizer = mobilizer;
        initialized = true;
      }
      catch (Exception) { initialized = false; Warn("appearance rebuild unavailable; reconciliation will retry"); }
    }

    private bool HasForeignFilter()
    {
      if (Being.Looks.LooksDef == null) return false;
      foreach (var definition in Being.Looks.LooksDef.PartDefs)
      {
        if (definition.Type != LookPartTypeDef.Head && definition.Type != LookPartTypeDef.Body) continue;
        var part = ownerLooks.Get(definition.Type);
        if (part == null) continue;
        var ownership = definition.Type == LookPartTypeDef.Head ? head : body;
        ownership.Bind(part);
        if (!ownership.AcceptFilter(part, definition.PositionFilter, definition.MobilizerAltPosFilter)) return true;
      }
      return false;
    }

    private bool ShouldFold()
    {
      if (!Being.IsAlive) return false;
      var docked = false;
      if (Being.Data.Dockable.DockId != 0
          && Being.TryGetComponent<BotDockableComp>(out var dockable))
      {
        // AssignedDock/IsDocked getters repair assignments: never call them from visuals.
        var dock = S.Components.Find<BotDockComp>(Being.Data.Dockable.DockId);
        docked = dock != null && ReferenceEquals(dock.S, S) && dock.Entity.IsActive && dock.IsDocked(dockable);
      }
      var patient = false;
      if (repairPatient == null) Warn("repair-patient contract unavailable; repair folding disabled");
      else if (!repairReadFailed && RepairStationComp.TryGetAt(Being.PosIdx, out var station) && station != null
          && ReferenceEquals(station.S, S) && station.Entity.IsActive && station.IsRepairing)
      {
        try { patient = ReferenceEquals(repairPatient.GetValue(station), Being); }
        catch (Exception) { repairReadFailed = true; Warn("repair-patient read failed; repair folding disabled"); }
      }
      return PitDroidFoldPolicy.ShouldFold(Being.IsAlive, docked, patient,
        Being.Data.HasCondition(ConditionIdH.Discharged));
    }

    // Matches native MobilizerVisual: removed slots are empty; only usable Fly parts fly.
    private int MobilizerState()
    {
      var slots = Being.Data.Body?.MobilizerSlots;
      var empty = true;
      if (slots != null)
        foreach (var slot in slots)
        {
          if (slot.IsPartRemoved) continue;
          empty = false;
          if (slot.IsUsableWithParent && Arrays.ContainsSafe(slot.InstalledDef.AddsAbilities, AbilityId.Fly)) return 1;
        }
      return empty ? 2 : 0;
    }

    public bool FilterLooks(SpeciesLooksDef looksDef, BeingLooks looks)
    {
      if (!Eligible() || looksDef == null || looks == null || !CorrectOrder()) return false;
      TrackIdentity(looks);
      var fold = ShouldFold();
      var mobilizer = MobilizerState();
      bool changed = false;
      foreach (var definition in looksDef.PartDefs)
      {
        if (definition.Type != LookPartTypeDef.Head && definition.Type != LookPartTypeDef.Body) continue;
        var part = looks.Get(definition.Type);
        if (part == null) continue;
        var isHead = definition.Type == LookPartTypeDef.Head;
        var ownership = isHead ? head : body;
        ownership.Bind(part);
        var desired = PitDroidFoldPolicy.Sprite(part.SpriteId, isHead, fold, mobilizer);
        if (desired == null) { ownership.Forget(); continue; }
        // Respect a foreign animation filter rather than replacing its appearance.
        var normal = mobilizer == 2 ? null : mobilizer == 1 && definition.MobilizerAltPosFilter != null
          ? definition.MobilizerAltPosFilter : definition.PositionFilter;
        if (!ownership.AcceptFilter(part, definition.PositionFilter, definition.MobilizerAltPosFilter)) continue;
        var nextFilter = fold ? null : normal;
        if (part.SpriteId != desired) { part.SpriteId = desired; changed = true; }
        if (part.PosFilter != nextFilter) { part.PosFilter = nextFilter; part.PosFilterH = nextFilter == null ? -1 : 0; changed = true; }
        else if (nextFilter == null && part.PosFilterH != -1) { part.PosFilterH = -1; changed = true; }
        ownership.Written(part, normal, mobilizer);
      }
      // Tick state follows the most recent rebuild, including external and load rebuilds.
      lastFold = fold;
      lastMobilizer = mobilizer;
      initialized = true;
      return changed;
    }

    public override void OnRemove()
    {
      // Restore only fields still owned on the same Looks instance. Native removal owns ticks.
      if (ReferenceEquals(owner, Being) && ReferenceEquals(ownerLooks, Being?.Looks?.Looks)
          && Being.Looks.LooksDef != null)
      {
        var mobilizer = MobilizerState();
        foreach (var definition in Being.Looks.LooksDef.PartDefs)
        {
          var normal = mobilizer == 2 ? null : mobilizer == 1 && definition.MobilizerAltPosFilter != null
            ? definition.MobilizerAltPosFilter : definition.PositionFilter;
          if (definition.Type == LookPartTypeDef.Head) head.Restore(mobilizer, normal);
          else if (definition.Type == LookPartTypeDef.Body) body.Restore(mobilizer, normal);
        }
      }
      Being?.LooksFilters.Remove(this);
      ResetIdentity();
    }

    private static void Warn(string reason)
    {
      if (warned) return;
      warned = true;
      UnityEngine.Debug.LogWarning("[StarWarsOverhaul] Pit Droid visual selector: " + reason + ". Native behavior is unchanged.");
    }

    private sealed class PartOwnership
    {
      private LookPart part;
      private string lastSprite;
      private string lastFilter;
      private string activeSprite;
      private string activeFilter;
      private int lastFilterHash;
      public void Bind(LookPart value) { if (!ReferenceEquals(part, value)) { Forget(); part = value; } }
      public bool AcceptFilter(LookPart value, string normal, string alternate) => value.PosFilter == null
        || value.PosFilter == normal || value.PosFilter == alternate ||
          (ReferenceEquals(part, value) && value.PosFilter == lastFilter && value.PosFilterH == lastFilterHash);
      public void Written(LookPart value, string normal, int mobilizer)
      {
        part = value;
        lastSprite = value.SpriteId;
        lastFilter = value.PosFilter;
        lastFilterHash = value.PosFilterH;
        activeSprite = PitDroidFoldPolicy.Sprite(value.SpriteId, value.Type == LookPartTypeDef.Head, false, mobilizer);
        activeFilter = normal;
      }
      public void Restore(int mobilizer, string normal)
      {
        if (part == null) return;
        activeSprite = PitDroidFoldPolicy.Sprite(lastSprite, part.Type == LookPartTypeDef.Head, false, mobilizer);
        activeFilter = normal;
        if (part.SpriteId == lastSprite && activeSprite != null) part.SpriteId = activeSprite;
        if (part.PosFilter == lastFilter && part.PosFilterH == lastFilterHash)
        { part.PosFilter = activeFilter; part.PosFilterH = activeFilter == null ? -1 : 0; }
      }
      public void Forget() { part = null; lastSprite = lastFilter = activeSprite = activeFilter = null; lastFilterHash = 0; }
    }
  }

  internal static class PitDroidFoldPolicy
  {
    internal static bool ShouldFold(bool alive, bool docked, bool repairPatient, bool discharged) =>
      alive && (docked || repairPatient || discharged);

    internal static string Sprite(string sprite, bool head, bool folded, int mobilizer)
    {
      if (sprite == null) return null;
      var category = head ? "Beings/Heads/" : "Beings/Bodies/";
      var rootEnd = sprite.IndexOf('/', category.Length);
      if (!sprite.StartsWith(category, StringComparison.Ordinal) || rootEnd < 0) return null;
      var root = sprite.Substring(category.Length, rootEnd - category.Length);
      var leaf = sprite.Substring(rootEnd);
      if (leaf != (head ? "/[N]Head01" : "/[N]Body01")) return null;
      var known = root == "PitDroid" || root == "PitDroid_Folded" || (!head &&
        (root == "PitDroid_NoTracks" || root == "PitDroid_NoMobilizer" ||
         root == "PitDroid_NoTracks_Folded" || root == "PitDroid_NoMobilizer_Folded"));
      if (!known) return null;
      return category + (folded ? "PitDroid_Folded" : head ? "PitDroid" :
        mobilizer == 1 ? "PitDroid_NoTracks" : mobilizer == 2 ? "PitDroid_NoMobilizer" : "PitDroid") + leaf;
    }
  }
}
