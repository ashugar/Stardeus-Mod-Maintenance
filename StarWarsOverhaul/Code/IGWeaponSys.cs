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
    private static object declaration, preferenceDeclaration;
    private bool preferenceReady;
    private static bool warnedPreference;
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
      warnedPreference = false;
      if (currentOwner != null && currentOwner.TryGetTarget(out var prior) && !ReferenceEquals(prior, this)) prior.CloseLifecycle();
      try
      {
        allowedTarget = AccessTools.DeclaredMethod(typeof(InventoryItemDef), "IsAllowedFor", new[] { typeof(Species), typeof(FactionDef) });
        if (allowedTarget == null || !Prepare(allowedTarget, nameof(Allow), ReviewedPatchCompatibility.Policy.Legality))
          throw new InvalidOperationException("IsAllowedFor eligibility contract unavailable");
        if (!ProcessHookLifecycle.Ensure(ref declaration, "IGWeapons", Owner,
          new MethodBase[] { allowedTarget }, new[] { Callback(nameof(Allow)) }, new[] { false })) return;
        if (!Legal()) throw new InvalidOperationException("eligibility hook membership is incomplete");
        preferenceReady = InstallPreference();
        if (ProcessHookLifecycle.RestartRequired) return;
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
      if (!CurrentSystem(state, active) || ProcessHookLifecycle.RestartRequired || !Legal())
      { Disarm(); return; }
      if (preferenceReady && !CheckSetupPreference(active))
      {
        preferenceReady = false;
        PreferenceWarning("BetterItem membership changed during setup");
      }
      if (binding != null && binding.World.Matches(state))
      {
        if (!preferenceReady) binding.Preference = false;
        if (active) ReportFinal(binding);
        return;
      }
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
      binding = new Binding(state, species, dark, bx) { Preference = preferenceReady };
      current = new WeakReference<Binding>(binding);
      if (active) ReportFinal(binding);
    }
    private static MethodInfo Callback(string name) => AccessTools.DeclaredMethod(typeof(IGWeaponSys), name);
    private static bool Prepare(MethodInfo target, string name, ReviewedPatchCompatibility.Policy policy) =>
      ReviewedPatchCompatibility.Prepare(target, Callback(name), Owner, policy);
    private static bool Legal() => ReviewedPatchCompatibility.Check(allowedTarget, Callback(nameof(Allow)), Owner,
      ReviewedPatchCompatibility.Policy.Legality);
    private static bool PreferenceCompatible() => ReviewedPatchCompatibility.Check(betterTarget, Callback(nameof(Prefer)), Owner,
      ReviewedPatchCompatibility.Policy.Comparison);
    private static void ReportFinal(Binding value)
    {
      ProcessHookLifecycle.SafeInfo("[StarWarsOverhaul] AfterLoadState IG/Dark/BX eligibility armed. IG preference " +
        (value.Preference ? "armed." : "inactive, native and peer selection retained."));
    }
    private static bool CheckSetupPreference(bool afterLoad)
    {
      try
      {
        if (PreferenceCompatible()) return true;
        // TACC can register after our initial scan. Only review new methods at
        // the load boundary. Prepare permits absent own hooks, so require a
        // fresh strict membership check too. Never repatch or retry in Prefer.
        return afterLoad && Prepare(betterTarget, nameof(Prefer), ReviewedPatchCompatibility.Policy.Comparison)
          && PreferenceCompatible();
      }
      catch (Exception error) { PreferenceWarning(error.Message); return false; }
    }
    private static bool InstallPreference()
    {
      try
      {
        betterTarget = AccessTools.DeclaredMethod(typeof(InventoryItemSlot), "BetterItem", new[] { typeof(ObjData), typeof(ObjData) });
        if (betterTarget != null && Prepare(betterTarget, nameof(Prefer), ReviewedPatchCompatibility.Policy.Comparison) &&
          ProcessHookLifecycle.Ensure(ref preferenceDeclaration, "IGPreference", Owner,
            new MethodBase[] { betterTarget }, new[] { Callback(nameof(Prefer)) }, new[] { false }) &&
          PreferenceCompatible()) return true;
        PreferenceWarning("BetterItem signature, patch role, ordering or membership conflict");
      }
      catch (Exception error) { PreferenceWarning(error.Message); }
      return false;
    }
    private static void PreferenceWarning(string reason)
    {
      if (warnedPreference) return;
      warnedPreference = true;
      ProcessHookLifecycle.SafeWarn("[StarWarsOverhaul] IG preference inactive. Native and peer selection retained. " + reason);
    }
    private static Binding Eligible()
    {
      if (current == null || !current.TryGetTarget(out var own) || !own.World.IsEligible) return null;
      if (Legal()) return own;
      own.World.Disarm(); Warn("eligibility membership changed"); return null;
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
        if (!own.Preference) return;
        if (!PreferenceCompatible())
        {
          own.Preference = false;
          PreferenceWarning("BetterItem membership changed");
          return;
        }
        var choice = IGWeaponPolicy.Preference(a.Item.DefId, b.Item.DefId);
        if (choice < 0) __result = a;
        else if (choice > 0) __result = b;
      }
      catch (Exception error)
      {
        if (current != null && current.TryGetTarget(out var own)) own.Preference = false;
        PreferenceWarning(error.Message);
      }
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
      internal bool Preference;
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







