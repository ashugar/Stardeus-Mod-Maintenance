using System;
using System.Linq;
using System.Reflection;
using Game.Data;
using Game.Systems.BodyParts;
using Game.Systems.Creatures;
using Game.Utils;
using HarmonyLib;

namespace Game.Systems.StarWarsOverhaul
{
  // Initial creation only. This is not a repair loop or a mobilizer lock.
  public sealed class DarkTrooperSpawnSys : GameSystem
  {
    private const string Owner = "jleas.stardeus.starwarsoverhaul.darktroopermobilizer";
    private static object declaration;
    private static MethodInfo target, before, after;
    private static WeakReference<DarkTrooperSpawnSys> current;
    private static bool warned;
    private bool armed;

    public override string Id => "StarWarsOverhaulDarkTrooperSpawn";
    public override bool SkipInSandbox => false;

    [SelfInit]
    private static void Register() => GameSystems.Register(
      "StarWarsOverhaulDarkTrooperSpawn", () => new DarkTrooperSpawnSys());

    protected override void OnInitialize()
    {
      armed = false;
      if (current != null && current.TryGetTarget(out var prior)) prior.armed = false;
      current = null;
      try
      {
        target = AccessTools.DeclaredMethod(typeof(BeingsSys), "Activate", new[] { typeof(BeingData) });
        before = AccessTools.DeclaredMethod(typeof(DarkTrooperSpawnSys), nameof(BeforeActivate));
        after = AccessTools.DeclaredMethod(typeof(DarkTrooperSpawnSys), nameof(AfterActivate));
        if (target == null || target.IsStatic || target.ReturnType != typeof(bool) ||
            target.GetParameters().Length != 1 || before == null || after == null)
          throw new MissingMethodException("Dark Trooper initial activation contract changed");
        if (!Compatible()) throw new InvalidOperationException("another mod changes initial Being activation");
        if (!ProcessHookLifecycle.Ensure(ref declaration, "DarkTrooperInitialMobilizer", Owner,
          new MethodBase[] { target, target }, new[] { before, after }, new[] { true, false }))
        { Warn("framework registration was not accepted"); return; }
        if (!Membership()) throw new InvalidOperationException("initial mobilizer hook membership is incomplete");
        current = new WeakReference<DarkTrooperSpawnSys>(this);
        armed = true;
        ProcessHookLifecycle.SafeInfo("[StarWarsOverhaul] Dark Trooper fresh activation Mini Jet rule armed; existing records are excluded.");
      }
      catch (Exception error) { armed = false; Warn(error.GetBaseException().Message); }
    }

    private static bool Compatible() => target != null && ProcessHookLifecycle.Compatible(target, Owner);
    private static bool Membership()
    {
      var patches = target == null ? null : Harmony.GetPatchInfo(target);
      return patches != null && patches.Prefixes.Any(p => p.owner == Owner && p.PatchMethod == before) &&
        patches.Postfixes.Any(p => p.owner == Owner && p.PatchMethod == after);
    }
    private bool CurrentWorld(BeingsSys native, BeingData data) =>
      armed && !IsDeactivated && !ProcessHookLifecycle.RestartRequired && S != null &&
      native != null && !native.IsDeactivated && ReferenceEquals(native.S, S) && data?.Being != null &&
      ReferenceEquals(data.Being.S, S) && R != null && R.IsCurrent &&
      ReferenceEquals(R.State, S) && ReferenceEquals(R.Sys, S.Sys) && S.Sys != null &&
      S.Sys.Known.TryGetValue(Id, out var own) && ReferenceEquals(own, this) && S.Sys.Active.Contains(this) &&
      S.Sys.Known.TryGetValue("BeingsSys", out var beings) && ReferenceEquals(beings, native) && S.Sys.Active.Contains(native);
    private static DarkTrooperSpawnSys Eligible(BeingsSys native, BeingData data)
    {
      if (current == null || !current.TryGetTarget(out var own) || !own.CurrentWorld(native, data)) return null;
      if (Compatible() && Membership()) return own;
      own.armed = false;
      Warn("activation ownership or membership changed");
      return null;
    }
    private static void BeforeActivate(BeingsSys __instance, BeingData data, ref InitialChange __state)
    {
      __state = null;
      if (!DarkTrooperSpawnPolicy.IsFresh(data?.Species?.Id, data?.Id ?? 1)) return;
      try
      {
        if (Eligible(__instance, data) == null || data.Body == null || !ReferenceEquals(data.Body.Owner, data) ||
            !data.Body.TryGetSlot("Mobilizer", out var slot)) return;
        // Sources already registered on custom Id-zero records must not be rewritten.
        if (slot.IsLoaded) { Warn("an initial mobilizer slot was already loaded; native state retained"); return; }
        if (!DarkTrooperSpawnPolicy.NeedsDefault(slot.InstalledDef?.Id, slot.IsPartRemoved)) return;
        var jet = BodyPartDef.Get(DarkTrooperSpawnPolicy.MiniJetId);
        if (jet == null) { Warn("native Mini Jet definition is unavailable"); return; }
        if (!ReferenceEquals(slot.Body, data.Body) || !jet.IsCompatibleWith(slot, out _))
        { Warn("initial mobilizer anatomy is incompatible with the native Mini Jet"); return; }
        var existingState = slot.State;
        var removed = slot.IsPartRemoved;
        var installed = slot.InstalledDef;
        var state = existingState ?? BodyPartState.Used(data.Species.LifeCycleStageFor(data.Body.Age));
        try
        {
          // Mirrors native generation setters, before native activation's Body.AfterLoad.
          slot.InstalledDef = jet;
          if (existingState == null) slot.SetState(state);
          slot.IsPartRemoved = false;
          __state = new InitialChange(data, slot);
        }
        catch
        {
          slot.InstalledDef = installed;
          slot.IsPartRemoved = removed;
          if (existingState == null) slot.SetState(null);
          throw;
        }
      }
      catch (Exception error) { Warn(error.GetBaseException().Message); }
    }
    private static void AfterActivate(BeingsSys __instance, BeingData data, bool __result, InitialChange __state)
    {
      if (__state == null || !__result) return;
      try
      {
        if (Eligible(__instance, data) == null || !__state.Matches(data)) return;
        // Create finalized graphics before activation. Refresh even if a wounded
        // Mini Jet does not change CanFly, so automatic flight transitions do not fire.
        data.Being.Looks?.Rebuild(force: true, clearCache: true);
      }
      catch (Exception error) { Warn(error.GetBaseException().Message); }
    }
    // Invocation-local identity only, never retained by a static/world collection.
    private sealed class InitialChange
    {
      private readonly BeingData data;
      private readonly Body body;
      private readonly BodyPartSlot slot;
      private readonly object being;
      internal InitialChange(BeingData value, BodyPartSlot changed)
      { data = value; body = value.Body; slot = changed; being = value.Being; }
      internal bool Matches(BeingData value) => ReferenceEquals(value, data) &&
        ReferenceEquals(value?.Body, body) && ReferenceEquals(value?.Being, being) &&
        body.TryGetSlot("Mobilizer", out var currentSlot) && ReferenceEquals(currentSlot, slot) &&
        ReferenceEquals(slot.Body, body) && slot.InstalledDef?.Id == DarkTrooperSpawnPolicy.MiniJetId && !slot.IsPartRemoved;
    }
    public override void Unload() => armed = false;
    public override void OnDeactivate() => armed = false;
    private static void Warn(string reason)
    {
      if (warned) return;
      warned = true;
      ProcessHookLifecycle.SafeWarn("[StarWarsOverhaul] Dark Trooper exceptional first-spawn Mini Jet normalization unavailable; native default configuration remains, but explicit/damaged event overrides may remain. " + reason);
    }
  }

  internal static class DarkTrooperSpawnPolicy
  {
    internal const string SpeciesId = "ImperialDarkTrooper";
    internal const string MiniJetId = "Mobilizer/MiniJet";
    internal static bool IsFresh(string species, uint id) => species == SpeciesId && id == 0;
    internal static bool NeedsDefault(string installed, bool removed) => installed != MiniJetId || removed;
  }
}
