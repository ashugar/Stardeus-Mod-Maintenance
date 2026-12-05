using System;
using System.Linq;
using System.Reflection;
using Game.Systems.Mental;
using Game.Utils;
using HarmonyLib;

namespace Game.Systems.StarWarsOverhaul
{
  // The callback is a pure process-lifetime rule. It retains no world, mind or slot.
  public sealed class FX7CombatSys : GameSystem
  {
    private const string Owner = "jleas.stardeus.starwarsoverhaul.fx7combat";
    private static object declaration;
    private static MethodInfo target;
    private static MethodInfo callback;
    private static bool ready;
    private static bool warned;

    public override string Id => "StarWarsOverhaulFX7Combat";
    public override bool SkipInSandbox => false;

    [SelfInit]
    private static void Register() => GameSystems.Register(
      "StarWarsOverhaulFX7Combat", () => new FX7CombatSys());

    protected override void OnInitialize()
    {
      ready = false;
      try
      {
        target = AccessTools.DeclaredMethod(typeof(JobSlot), "get_Incapable", Type.EmptyTypes);
        callback = AccessTools.DeclaredMethod(typeof(FX7CombatSys), nameof(AfterIncapable));
        if (target == null || target.IsStatic || target.ReturnType != typeof(bool) ||
            target.GetParameters().Length != 0 || callback == null)
          throw new MissingMethodException("FX-7 JobSlot.Incapable contract changed");
        if (!ProcessHookLifecycle.Compatible(target, Owner))
          throw new InvalidOperationException("another mod changes JobSlot.Incapable");
        if (!ProcessHookLifecycle.Ensure(ref declaration, "FX7Combat", Owner,
          new MethodBase[] { target }, new[] { callback }, new[] { false }))
        {
          Warn("framework registration was not accepted");
          return;
        }
        if (!HasMembership())
          throw new InvalidOperationException("FX-7 incapability hook membership is incomplete");
        ready = true;
        ProcessHookLifecycle.SafeInfo("[StarWarsOverhaul] FX-7 noncombat programming verified; pure process hook active.");
      }
      catch (Exception error) { Fail(error.GetBaseException().Message); }
    }

    private static bool HasMembership() => target != null && callback != null &&
      Harmony.GetPatchInfo(target)?.Postfixes.Any(p => p.owner == Owner && p.PatchMethod == callback) == true;

    private static void AfterIncapable(JobSlot __instance, ref bool __result)
    {
      try
      {
        if (__result || __instance == null ||
            !FX7CombatPolicy.IsRestricted(__instance.Owner?.Species?.Id, __instance.Job?.Id)) return;
        if (!ready || ProcessHookLifecycle.RestartRequired) return;
        if (!ProcessHookLifecycle.Compatible(target, Owner) || !HasMembership())
        {
          Fail("target ownership or membership changed");
          return;
        }
        __result = FX7CombatPolicy.Incapable(__result, __instance.Owner?.Species?.Id, __instance.Job?.Id);
      }
      catch (Exception error) { Fail(error.GetBaseException().Message); }
    }

    private static void Fail(string reason)
    {
      ready = false;
      Warn(reason);
    }

    private static void Warn(string reason)
    {
      if (warned) return;
      warned = true;
      ProcessHookLifecycle.SafeWarn("[StarWarsOverhaul] FX-7 durable noncombat programming unavailable. " +
        "Initial combat incapability and empty equipment slots remain, but native retraining may enable combat. " + reason);
    }

    // AUMF owns this pure process hook. No world binding exists to clear or retain.
    public override void Unload() { }
  }
}
