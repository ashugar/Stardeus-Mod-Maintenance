using System;
using System.Reflection;
using System.Linq;
using System.Runtime.CompilerServices;
using Game.Constants;
using Game.CodeGen;
using Game.Data;
using Game.Data.Factions;
using Game.Systems.Creatures;
using Game.Systems.Items;
using Game.Systems.Stats;
using Game.Utils;
using HarmonyLib;

namespace Game.Systems.StarWarsOverhaul
{
  public sealed class IGWeaponSys : GameSystem
  {
    private const string Owner = "jleas.stardeus.starwarsoverhaul.igweapons";
    private static object declaration;
    private static MethodInfo allowedTarget, betterTarget;
    private static WeakReference<Binding> current;
    private static bool warned;
    private static bool warnedDark;
    private static bool warnedBx;
    private static WeakReference<IGWeaponSys> currentOwner;
    private Binding binding;
    private WeakReference<GameState> subscribedState;
    private KL.Signals.Signal1<GameState>.SignalListener loadListener;
    private long generation;
    private bool closed = true;
    public override string Id => "StarWarsOverhaulIGWeapons";
    public override bool SkipInSandbox => false;
    [SelfInit]
    private static void Register() => GameSystems.Register("StarWarsOverhaulIGWeapons", () => new IGWeaponSys());
    protected override void OnInitialize()
    {
      CloseLifecycle();
      if (currentOwner != null && currentOwner.TryGetTarget(out var prior) && !ReferenceEquals(prior, this)) prior.CloseLifecycle();
      try
      {
        allowedTarget = AccessTools.DeclaredMethod(typeof(InventoryItemDef), "IsAllowedFor", new[] { typeof(Species), typeof(FactionDef) });
        betterTarget = AccessTools.DeclaredMethod(typeof(InventoryItemSlot), "BetterItem", new[] { typeof(ObjData), typeof(ObjData) });
        if (allowedTarget == null || allowedTarget.ReturnType != typeof(bool) || betterTarget == null || betterTarget.ReturnType != typeof(ObjData))
          throw new MissingMethodException("IG weapon target contract changed");
        if (!PrepareCompatibility()) throw new InvalidOperationException("another mod changes IG weapon integration targets");
        if (!ProcessHookLifecycle.Ensure(ref declaration, "IGWeapons", Owner,
          new MethodBase[] { allowedTarget, betterTarget },
          new[] { AccessTools.DeclaredMethod(typeof(IGWeaponSys), nameof(Allow)), AccessTools.DeclaredMethod(typeof(IGWeaponSys), nameof(Prefer)) }, new[] { false, false })) return;
        if (!HasPostfix(allowedTarget, nameof(Allow)) || !HasPostfix(betterTarget, nameof(Prefer)))
          throw new InvalidOperationException("IG hook group membership is incomplete");
        closed = false;
        generation++;
        currentOwner = new WeakReference<IGWeaponSys>(this);
        var token = generation;
        loadListener = state => OnLoadState(state, token);
        subscribedState = new WeakReference<GameState>(S);
        S.Sig.AfterLoadState.AddListener(loadListener);
        // Preserve initial load-time legality, then refresh the captured GameId
        // after native new-world/load initialization has reached its final identity.
        Bind(S, false);
      }
      catch (Exception error) { CloseLifecycle(); Warn(error.Message); }
    }
    private bool CurrentSystem(GameState state, bool active) =>
      state != null && ReferenceEquals(state, S) && !IsDeactivated && R != null && R.IsCurrent &&
      ReferenceEquals(R.State, state) && ReferenceEquals(R.Sys, state.Sys) && state.Sys != null &&
      state.Sys.Known.TryGetValue(Id, out var owner) && ReferenceEquals(owner, this) &&
      (!active || state.Sys.Active.Contains(this));
    private void OnLoadState(GameState state, long token)
    {
      if (closed || token != generation || currentOwner == null ||
          !currentOwner.TryGetTarget(out var own) || !ReferenceEquals(own, this)) return;
      try { Bind(state, true); }
      catch (Exception error) { Disarm(); Warn(error.Message); }
    }
    private void Bind(GameState state, bool active)
    {
      if (!CurrentSystem(state, active) || ProcessHookLifecycle.RestartRequired || !Compatible() ||
          !HasPostfix(allowedTarget, nameof(Allow)) || !HasPostfix(betterTarget, nameof(Prefer)))
      { Disarm(); return; }
      if (binding != null && binding.World.Matches(state)) return;
      var species = Species.Get("IGSeriesDroid");
      if (species == null) throw new InvalidOperationException("IG species is unavailable");
      var dark = Species.Get(IGWeaponPolicy.DarkSpeciesId);
      if (dark == null && !warnedDark)
      {
        warnedDark = true;
        ProcessHookLifecycle.SafeWarn("[StarWarsOverhaul] Dark Trooper weapon support unavailable: species missing; IG support remains active.");
      }
      var bx = Species.Get(IGWeaponPolicy.BxSpeciesId);
      if (bx == null && !warnedBx)
      {
        warnedBx = true;
        ProcessHookLifecycle.SafeWarn("[StarWarsOverhaul] BX Commando weapon support unavailable: species missing; IG/Dark support remains active.");
      }
      Disarm();
      binding = new Binding(state, species, dark, bx);
      current = new WeakReference<Binding>(binding);
      ProcessHookLifecycle.SafeInfo("[StarWarsOverhaul] IG/Dark/BX weapon world binding armed for current native identity.");
    }
    private static bool PrepareCompatibility() =>
      ReviewedPatchCompatibility.Prepare(allowedTarget, AccessTools.DeclaredMethod(typeof(IGWeaponSys), nameof(Allow)), Owner, ReviewedPatchCompatibility.Policy.Legality) &&
      ReviewedPatchCompatibility.Prepare(betterTarget, AccessTools.DeclaredMethod(typeof(IGWeaponSys), nameof(Prefer)), Owner, ReviewedPatchCompatibility.Policy.Comparison);
    private static bool Compatible() =>
      ReviewedPatchCompatibility.Check(allowedTarget, AccessTools.DeclaredMethod(typeof(IGWeaponSys), nameof(Allow)), Owner, ReviewedPatchCompatibility.Policy.Legality) &&
      ReviewedPatchCompatibility.Check(betterTarget, AccessTools.DeclaredMethod(typeof(IGWeaponSys), nameof(Prefer)), Owner, ReviewedPatchCompatibility.Policy.Comparison);
    private static bool HasPostfix(MethodBase target, string name) => Harmony.GetPatchInfo(target)?.Postfixes.Any(p => p.owner == Owner && p.PatchMethod == AccessTools.DeclaredMethod(typeof(IGWeaponSys), name)) == true;
    private static Binding Eligible()
    {
      if (current == null || !current.TryGetTarget(out var own) || !own.World.IsEligible) return null;
      if (Compatible() && HasPostfix(allowedTarget, nameof(Allow)) && HasPostfix(betterTarget, nameof(Prefer))) return own;
      own.World.Disarm(); Warn("target membership changed; native weapon rules restored"); return null;
    }
    private static void Allow(InventoryItemDef __instance, Species body, ref bool __result)
    {
      try
      {
        if (__result || __instance == null || !IGWeaponPolicy.IsSupported(body?.Id) ||
            __instance.SlotType?.IdH != InventorySlotIdH.Weapon || __instance.RequiredBodyFlags != StatFlags.Humanoid) return;
        var own = Eligible();
        if (own != null && own.Contains(body) &&
            IGWeaponPolicy.Allow(false, body?.Id, __instance.SlotType?.IdH == InventorySlotIdH.Weapon,
              __instance.RequiredBodyFlags == StatFlags.Humanoid)) __result = true;
      }
      catch (Exception error) { Fail(error); }
    }
    private static void Prefer(InventoryItemSlot __instance, ObjData a, ObjData b, ref ObjData __result, bool __runOriginal)
    {
      if (!__runOriginal) return;
      try
      {
        var being = __instance?.Inventory?.Owner;
        if (being?.Species?.Id != "IGSeriesDroid" || __instance.Type?.IdH != InventorySlotIdH.Weapon || a?.Item == null || b?.Item == null) return;
        var own = Eligible();
        if (own == null || being?.Being == null || !own.World.Matches(being.Being.S) ||
            !own.Species.TryGetTarget(out var species) || !ReferenceEquals(being.Species, species) ||
            __instance.Type?.IdH != InventorySlotIdH.Weapon || a?.Item == null || b?.Item == null ||
            a.Item.SlotType?.IdH != InventorySlotIdH.Weapon || b.Item.SlotType?.IdH != InventorySlotIdH.Weapon) return;
        var choice = IGWeaponPolicy.Preference(a.Item.DefId, b.Item.DefId);
        if (choice < 0) __result = a;
        else if (choice > 0) __result = b;
      }
      catch (Exception error) { Fail(error); }
    }
    private static void Fail(Exception error)
    {
      if (current != null && current.TryGetTarget(out var own)) own.World.Disarm();
      Warn(error.Message);
    }
    public override void Unload() => CloseLifecycle();
    public override void OnDeactivate() => CloseLifecycle();
    private void CloseLifecycle()
    {
      closed = true;
      generation++;
      if (loadListener != null && subscribedState != null && subscribedState.TryGetTarget(out var state))
        state.Sig?.AfterLoadState?.RemoveListener(loadListener);
      loadListener = null;
      subscribedState = null;
      Disarm();
    }
    private void Disarm() { binding?.World.Disarm(); binding = null; }
    private static void Warn(string reason)
    {
      if (warned) return; warned = true;
      ProcessHookLifecycle.SafeWarn("[StarWarsOverhaul] IG weapon behavior unavailable; native weapon rules apply, including illegal weapon drops. " + reason);
    }
    private sealed class Binding
    {
      internal readonly WorldHookBinding World;
      internal readonly WeakReference<Species> Species;
      internal readonly WeakReference<Species> DarkSpecies;
      internal readonly WeakReference<Species> BxSpecies;
      internal Binding(GameState state, Species species, Species dark, Species bx)
      {
        World = new WorldHookBinding(state);
        Species = new WeakReference<Species>(species);
        if (dark != null) DarkSpecies = new WeakReference<Species>(dark);
        if (bx != null) BxSpecies = new WeakReference<Species>(bx);
      }
      internal bool Contains(Species value) =>
        (Species.TryGetTarget(out var ig) && ReferenceEquals(value, ig)) ||
        (DarkSpecies != null && DarkSpecies.TryGetTarget(out var dark) && ReferenceEquals(value, dark)) ||
        (BxSpecies != null && BxSpecies.TryGetTarget(out var bx) && ReferenceEquals(value, bx));
    }
  }
  internal static class IGWeaponPolicy
  {
    internal const string DarkSpeciesId = "ImperialDarkTrooper";
    internal const string BxSpeciesId = "BXCommandoDroid";
    internal static bool IsSupported(string species) => species == "IGSeriesDroid" || species == DarkSpeciesId || species == BxSpeciesId;
    internal static bool Allow(bool native, string species, bool weapon, bool exactHumanoid) =>
      native || (IsSupported(species) && weapon && exactHumanoid);
    internal static bool IsPreferred(string id) => id == "Obj/Equipment/Weapons/SniperRifle01" ||
      id == "Obj/Equipment/StarWarsOverhaul/E17dSniperRifle" || id == "Obj/Equipment/StarWarsOverhaul/KurukSniperRifle" ||
      id == "Obj/Equipment/StarWarsOverhaul/FennecShandRifle" || id == "Obj/Equipment/StarWarsOverhaul/BosskHuntingRifle" ||
      id == "Obj/Equipment/StarWarsOverhaul/AmbanRifle" || id == "Obj/Equipment/StarWarsOverhaul/TuskenLongRifle";
    // Zero delegates the complete quality/tie/hysteresis decision to the native result.
    internal static int Preference(string a, string b) => IsPreferred(a) == IsPreferred(b) ? 0 : IsPreferred(a) ? -1 : 1;
  }
}





