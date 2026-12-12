using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using Game.Components;
using Game.Constants;
using Game.Data;
using Game.Rendering;
using Game.Systems.Creatures;
using Game.Utils;
using HarmonyLib;
using KL.Utils;
using UnityEngine;

namespace Game.Systems.StarWarsOverhaul
{
  public sealed class LasatCapFitSys : GameSystem
  {
    private const string Owner = "jleas.stardeus.starwarsoverhaul.lasatcapfit";
    private static readonly ConditionalWeakTable<GameState, FitBinding> bindings = new ConditionalWeakTable<GameState, FitBinding>();
    private static readonly ConditionalWeakTable<AnimatedSpriteSet, FitOwner> ownership = new ConditionalWeakTable<AnimatedSpriteSet, FitOwner>();
    private static object declaration;
    private static MethodInfo targetMethod;
    private static MethodInfo adjustMethod;
    private static readonly CompatibilityRevision compatibility = new CompatibilityRevision();
    private static bool compatibilityModeReported;
    private static bool warned;
    private FitBinding binding;
    private static WeakReference<FitBinding> current;

    public override string Id => "StarWarsOverhaulLasatCapFit";
    public override bool SkipInSandbox => false;

    [SelfInit]
    private static void Register() =>
      GameSystems.Register("StarWarsOverhaulLasatCapFit", () => new LasatCapFitSys());

    protected override void OnInitialize()
    {
      try
      {
        RequireField(typeof(BeingLooksComp), "Looks", typeof(BeingLooks));
        RequireField(typeof(BeingLooksComp), "LooksDef", typeof(SpeciesLooksDef));
        RequireField(typeof(BeingLooksComp), "IsFailed", typeof(bool));
        RequireField(typeof(BeingLooksComp), "Being", typeof(Being));
        RequireField(typeof(BeingLooks), "Parts", typeof(LookPart[]));
        RequireField(typeof(SpeciesLooksDef), "HasHorizontal", typeof(bool));
        RequireField(typeof(AnimatedSpriteSet), "Offsets", typeof(Vector2[]));
        RequireField(typeof(AnimatedSpriteSet), "Sprites", typeof(SpriteData[]));
        RequireField(typeof(LookPart), "Type", typeof(LookPartTypeDef));
        RequireField(typeof(LookPart), "SpriteId", typeof(string));
        RequireField(typeof(LookPart), "Index", typeof(int));
        var target = AccessTools.DeclaredMethod(typeof(BeingLooksComp), "BuildSpriteSetFor",
          new[] { typeof(Facing.Type), typeof(bool) });
        var accessor = AccessTools.DeclaredMethod(typeof(BeingLooksComp), "SpriteSetFor",
          new[] { typeof(Facing.Type), typeof(bool) });
        if (target == null || target.ReturnType != typeof(void) ||
            accessor == null || accessor.ReturnType != typeof(AnimatedSpriteSet))
          throw new MissingMethodException("BeingLooksComp directional sprite-set contract changed");
        var own = AccessTools.DeclaredMethod(typeof(LasatCapFitSys), nameof(Adjust),
          new[] { typeof(BeingLooksComp), typeof(Facing.Type), typeof(bool) });
        if (own == null || !own.IsStatic || own.ReturnType != typeof(void))
          throw new MissingMethodException("cap fitting callback contract changed");
        if (!ReviewedPatchCompatibility.Prepare(target, own, Owner, ReviewedPatchCompatibility.Policy.Headwear))
          throw new InvalidOperationException("another mod changes directional sprite-set construction");
        targetMethod = target;
        adjustMethod = own;
        if (!ProcessHookLifecycle.Ensure(ref declaration, "SpeciesHeadwear", Owner,
          new MethodBase[] { target }, new[] { own }, new[] { false })) { Disarm(); return; }
        compatibility.Initialize(targetMethod);
        if (!Compatible()) throw new InvalidOperationException("headwear hook membership changed");
        if (!compatibilityModeReported)
        {
          compatibilityModeReported = true;
          ProcessHookLifecycle.SafeInfo(compatibility.FastAvailable
            ? "[StarWarsOverhaul] SpeciesHeadwear compatibility fast path armed; unchanged target revisions reuse strict validation."
            : "[StarWarsOverhaul] SpeciesHeadwear compatibility uses strict fallback; target revision cache unavailable.");
        }
        if (binding != null && binding.World.Matches(S)) return;
        Disarm();
        if (current != null && current.TryGetTarget(out var prior)) Cleanup(prior);
        binding = new FitBinding(S);
        current = new WeakReference<FitBinding>(binding);
        bindings.Remove(S); bindings.Add(S, binding);
        ProcessHookLifecycle.SafeInfo("[StarWarsOverhaul] SpeciesHeadwear world binding armed.");
      }
      catch (Exception error)
      {
        Disarm();
        Warn(error.Message);
      }
    }

    private static bool Compatible() => compatibility.Check();

    private static bool FullCompatible() => ReviewedPatchCompatibility.Check(targetMethod,
      adjustMethod, Owner, ReviewedPatchCompatibility.Policy.Headwear);

    // Only code metadata is retained. A fresh target entry is published by this
    // exact Harmony build on each normal patch/unpatch; unchanged entries need
    // no repeated deserialization. Unknown private contracts use strict checks.
    private sealed class CompatibilityRevision
    {
      private readonly object gate = new object();
      private Dictionary<MethodBase, byte[]> registry;
      private MethodBase target;
      private byte[] snapshot;
      private bool hasSnapshot, verdict;
      private long epoch;

      internal bool FastAvailable { get { lock (gate) return registry != null; } }

      internal void Initialize(MethodBase value)
      {
        long reset;
        lock (gate)
        {
          reset = ++epoch;
          registry = null;
          target = value;
          snapshot = null;
          hasSnapshot = verdict = false;
        }
        var table = ReviewedRegistry();
        lock (gate) if (epoch == reset) registry = table;
      }

      private static Dictionary<MethodBase, byte[]> ReviewedRegistry()
      {
        try
        {
          var assembly = typeof(Harmony).Assembly;
          if (assembly.GetName().Name != "0Harmony" || assembly.GetName().Version != new Version(2, 2, 2, 0) ||
              assembly.ManifestModule.ModuleVersionId != new Guid("25541468-9d34-4b13-85ae-719f6cce8c55")) return null;
          using (var input = File.OpenRead(assembly.Location))
          using (var sha = SHA256.Create())
            if (BitConverter.ToString(sha.ComputeHash(input)).Replace("-", "") !=
                "D04EC5B2590DD1BBB57F0F11DC417B1A5BEBBB36B1F97006D35F2D87C3A2A69F") return null;
          var type = assembly.GetType("HarmonyLib.HarmonySharedState", false);
          if (type == null) return null;
          var field = type.GetField("state", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
          var version = type.GetField("actualVersion", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
          if (field == null || !field.IsStatic || !field.IsInitOnly ||
              field.FieldType != typeof(Dictionary<MethodBase, byte[]>) || version == null ||
              !version.IsStatic || version.FieldType != typeof(int) || (int)version.GetValue(null) != 102) return null;
          return field.GetValue(null) as Dictionary<MethodBase, byte[]>;
        }
        catch { return null; }
      }

      private static bool Read(Dictionary<MethodBase, byte[]> table, MethodBase method, out byte[] value)
      {
        value = null;
        try { lock (table) table.TryGetValue(method, out value); return true; }
        catch { return false; }
      }

      // Called only with gate held. Invalidate any concurrent in-flight check.
      private void StrictFallback()
      {
        ++epoch;
        registry = null;
        snapshot = null;
        hasSnapshot = verdict = false;
      }

      internal bool Check()
      {
        Dictionary<MethodBase, byte[]> table;
        MethodBase method;
        byte[] before = null;
        long revision;
        lock (gate)
        {
          table = registry; method = target; revision = epoch;
          if (table != null && method != null)
          {
            if (!Read(table, method, out before)) { StrictFallback(); table = null; }
            else if (hasSnapshot && ReferenceEquals(before, snapshot)) return verdict;
          }
        }
        if (table == null || method == null)
        {
          try { return FullCompatible(); }
          catch { return false; }
        }
        bool result;
        // Never hold the registry or cache lock while Harmony takes its patch lock.
        try { result = FullCompatible(); }
        catch
        {
          lock (gate) if (epoch == revision) { snapshot = null; hasSnapshot = verdict = false; }
          return false;
        }
        lock (gate)
        {
          if (epoch != revision || !ReferenceEquals(registry, table) || !Equals(target, method)) return false;
          if (!Read(table, method, out var after)) { StrictFallback(); return false; }
          if (!ReferenceEquals(before, after))
          { snapshot = null; hasSnapshot = verdict = false; return false; }
          snapshot = after;
          verdict = result;
          hasSnapshot = true;
          return result;
        }
      }
    }

    private static void RequireField(Type type, string name, Type expected)
    {
      var field = AccessTools.Field(type, name);
      if (field == null || field.IsStatic || field.FieldType != expected)
        throw new MissingFieldException(type.FullName, name);
    }

    private static void Adjust(BeingLooksComp __instance, Facing.Type facing, bool vertical)
    {
      try
      {
        var state = __instance?.S;
        if (state == null || !bindings.TryGetValue(state, out var owner) || !owner.World.Matches(state) ||
            !Compatible())
        {
          if (state != null && bindings.TryGetValue(state, out var stale)) Cleanup(stale);
          return;
        }
        var species = __instance.Being?.Species?.Id;
        if (__instance.IsFailed || (species != "Lasat" && species != "Pauan" && species != "KelDor" && species != "Zabrak" && species != "Pantoran" && species != "Kyuzo" && species != "Chiss" && species != "Bothan") ||
            __instance.Looks == null || __instance.LooksDef == null || (!vertical && !__instance.LooksDef.HasHorizontal))
          return;
        var set = __instance.SpriteSetFor(facing, vertical);
        if (set == null || set.Offsets == null || set.Sprites == null)
          return;
        if (ownership.TryGetValue(set, out var previous))
        {
          if (ReferenceEquals(previous.Binding, owner)) return;
          var restored = Restore(set, previous);
          ownership.Remove(set);
          if (!restored)
          {
            ownership.Add(set, new FitOwner { Binding = owner, Fit = previous.Fit });
            owner.Tracked.Add(new WeakReference<AnimatedSpriteSet>(set));
            return;
          }
        }
        foreach (var part in __instance.Looks.Parts)
        {
          if (part == null || part.Type != LookPartTypeDef.Hat ||
              !LasatCapFitPolicy.TryDelta(species, part.SpriteId, vertical, (int)facing, out var x, out var y))
            continue;
          var index = part.Index;
          if (index < 0 || index >= set.Offsets.Length || index >= set.Sprites.Length || set.Sprites[index] == null)
            continue;
          var baseline = set.Offsets[index];
          var adjusted = baseline + new Vector2(x, y);
          var fit = new AppliedFit(index, baseline, adjusted);
          ownership.Add(set, new FitOwner { Binding = owner, Fit = fit });
          if (owner.Tracked.Count % 128 == 0)
            owner.Tracked.RemoveAll(reference => !reference.TryGetTarget(out _));
          owner.Tracked.Add(new WeakReference<AnimatedSpriteSet>(set));
          set.Offsets[index] = adjusted;
          break;
        }
      }
      catch (Exception error)
      {
        Warn(error.Message);
      }
    }

    public override void Unload() => Disarm();
    public override void OnDeactivate() => Disarm();
    private void Disarm()
    {
      var old = binding; binding = null;
      if (old == null) return;
      Cleanup(old);
    }
    private static void Cleanup(FitBinding old)
    {
      old.World.Disarm();
      foreach (var reference in old.Tracked)
      {
        if (!reference.TryGetTarget(out var set) || !ownership.TryGetValue(set, out var record) ||
            !ReferenceEquals(record.Binding, old)) continue;
        try
        {
          if (Restore(set, record)) ownership.Remove(set);
          else record.Binding = null; // Weak-key tombstone: preserve foreign edits without applying another delta.
        }
        catch (Exception error)
        {
          record.Binding = null;
          Warn(error.Message);
        }
      }
      old.Tracked.Clear();
    }
    private static bool Restore(AnimatedSpriteSet set, FitOwner owner)
    {
      var fit = owner.Fit;
      if (set.Offsets == null || fit.Index < 0 || fit.Index >= set.Offsets.Length) return false;
      var current = set.Offsets[fit.Index];
      if (current.x == fit.Adjusted.x && current.y == fit.Adjusted.y)
      { set.Offsets[fit.Index] = fit.Baseline; return true; }
      Warn("a later renderer changed a fitted offset; it was preserved during unload");
      return false;
    }
    private sealed class FitBinding
    {
      internal readonly WorldHookBinding World;
      internal readonly List<WeakReference<AnimatedSpriteSet>> Tracked = new List<WeakReference<AnimatedSpriteSet>>();
      internal FitBinding(GameState state) { World = new WorldHookBinding(state); }
    }
    private sealed class FitOwner { internal FitBinding Binding; internal AppliedFit Fit; }

    private static void Warn(string reason)
    {
      if (warned)
        return;
      warned = true;
      ProcessHookLifecycle.SafeWarn("[StarWarsOverhaul] Species-specific cap fitting unavailable or skipped; native appearance remains available. " + reason);
    }

    private sealed class AppliedFit
    {
      internal readonly int Index;
      internal readonly Vector2 Baseline;
      internal readonly Vector2 Adjusted;

      internal AppliedFit(int index, Vector2 baseline, Vector2 adjusted)
      {
        Index = index;
        Baseline = baseline;
        Adjusted = adjusted;
      }
    }
  }

  // Exact item/species ownership: these approved shifts are not helmet defaults.
  internal static class LasatCapFitPolicy
  {
    internal static bool TryDelta(string species, string sprite, bool vertical, int facing,
      out float x, out float y)
    {
      x = y = 0;
      if (species == "Kyuzo")
      {
        if (!vertical || facing != (int)Facing.Type.Down ||
            (sprite != "Beings/Hats/Human/BaseballCap01/BaseballCap01" &&
             sprite != "Beings/Hats/StarWarsOverhaul/Human/EmboHat/EmboHat"))
          return false;
        y = 10f / 256;
        return true;
      }
      if (species == "Chiss")
      {
        if (!vertical || facing != (int)Facing.Type.Down ||
            sprite != "Beings/Hats/Human/BaseballCap01/BaseballCap01")
          return false;
        y = 10f / 256;
        return true;
      }
      if (species == "Bothan")
      {
        if (!vertical || facing != (int)Facing.Type.Down ||
            sprite != "Beings/Hats/Human/BaseballCap01/BaseballCap01")
          return false;
        y = 8f / 256;
        return true;
      }
      if (sprite != "Beings/Hats/Human/BaseballCap01/BaseballCap01")
        return false;
      if (species == "Pauan")
      {
        if (!vertical || facing != (int)Facing.Type.Down)
          return false;
        y = 4f / 256;
        return true;
      }
      if (species == "KelDor")
      {
        if (vertical)
        {
          if (facing != (int)Facing.Type.Down)
            return false;
          y = 4f / 256;
          return true;
        }
        switch (facing)
        {
          case (int)Facing.Type.Down: y = -8f / 256; return true;
          case (int)Facing.Type.Left: x = -8f / 256; return true;
          case (int)Facing.Type.Right: x = 8f / 256; return true;
          default: return false;
        }
      }
      if (species == "Zabrak")
      {
        if (facing != (int)Facing.Type.Down)
          return false;
        y = (vertical ? 4f : -4f) / 256;
        return true;
      }
      if (species == "Pantoran")
      {
        if (facing != (int)Facing.Type.Down)
          return false;
        y = (vertical ? 4f : -4f) / 256;
        return true;
      }
      if (vertical || species != "Lasat")
        return false;
      switch (facing)
      {
        case (int)Facing.Type.Down: y = -10f / 256; return true;
        case (int)Facing.Type.Left: x = -20f / 256; return true;
        case (int)Facing.Type.Up: y = 10f / 256; return true;
        case (int)Facing.Type.Right: x = 20f / 256; return true;
        default: return false;
      }
    }
  }
}
