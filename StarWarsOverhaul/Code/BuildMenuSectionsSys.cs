using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Game.Constants;
using Game.Data;
using Game.Systems.UIUX;
using Game.Tools;
using Game.UI;
using Game.Utils;
using HarmonyLib;
using KL.Utils;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Systems.StarWarsOverhaul
{
  public sealed class BuildMenuSectionsSys : GameSystem
  {
    private const string HarmonyId = "jleas.stardeus.starwarsoverhaul.buildsections";
    private static FieldInfo contentField;
    private static FieldInfo lifetimeField;
    private static MethodInfo spawnButton;
    private static MethodInfo spawnGroup;
    private static bool warned;
    private static object declaration;
    private static MethodInfo entriesTarget;
    private static FieldInfo buildToolField, toolStateField;
    private static readonly ConditionalWeakTable<GameState, BuildBinding> bindings = new ConditionalWeakTable<GameState, BuildBinding>();
    private static WeakReference<BuildBinding> current;
    private static readonly ConditionalWeakTable<FactionSectionLayout, LayoutOwner> layoutOwners = new ConditionalWeakTable<FactionSectionLayout, LayoutOwner>();
    private BuildBinding binding;

    public override string Id => "StarWarsOverhaulBuildMenuSections";
    public override bool SkipInSandbox => false;

    [SelfInit]
    private static void Register() =>
      GameSystems.Register("StarWarsOverhaulBuildMenuSections", () => new BuildMenuSectionsSys());

    protected override void OnInitialize()
    {
      try
      {
        var type = typeof(BuildMenuWidget);
        contentField = RequireField(type, "content", typeof(WGroup));
        lifetimeField = RequireField(type, "tabLifetime", typeof(Lifetime));
        spawnButton = RequireMethod(type, "SpawnButton", typeof(WButtonIconText), typeof(int), typeof(Def));
        spawnGroup = RequireMethod(type, "SpawnGroupButton", typeof(int), typeof(string), typeof(List<Def>));
        var entries = RequireMethod(type, "SpawnEntries", typeof(WButtonIconText),
          typeof(int).MakeByRefType(), typeof(IReadOnlyList<Def>));
        var foreign = Harmony.GetPatchInfo(entries);
        if (foreign != null && foreign.Owners.Any(owner => owner != HarmonyId))
          throw new InvalidOperationException("another mod changes the build-entry renderer");
        buildToolField = RequireField(type, "buildTool", typeof(ToolPlaceTiles));
        toolStateField = RequireField(typeof(Tool), "S", typeof(GameState));
        entriesTarget = entries;
        var visibility = AccessTools.DeclaredMethod(typeof(ToolPlaceTiles), "CanShowInBuildMenu",
          new[] { typeof(Def) });
        if (visibility == null || visibility.ReturnType != typeof(bool))
          throw new MissingMethodException("ToolPlaceTiles.CanShowInBuildMenu");
        if (!ProcessHookLifecycle.Ensure(ref declaration, "BuildMenuSections", HarmonyId,
            new MethodBase[] { entries, visibility },
            new[] { AccessTools.DeclaredMethod(typeof(BuildMenuSectionsSys), nameof(SpawnSections)),
              AccessTools.DeclaredMethod(typeof(BuildMenuSectionsSys), nameof(HideEmblems)) }, new[] { true, false })) { Disarm(); return; }
        if (binding != null && binding.World.Matches(S)) return;
        Disarm();
        if (current != null && current.TryGetTarget(out var prior)) Cleanup(prior);
        binding = new BuildBinding(S);
        bindings.Remove(S);
        bindings.Add(S, binding);
        current = new WeakReference<BuildBinding>(binding);
        ProcessHookLifecycle.SafeInfo("[StarWarsOverhaul] BuildMenuSections world binding armed.");
      }
      catch (Exception error)
      {
        Disarm();
        Warn(error);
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
    private static void Cleanup(BuildBinding old)
    {
      old.Disarm();
      try
      {
        foreach (var reference in old.Layouts)
          if (reference.TryGetTarget(out var layout) && layout != null)
            try { RestoreOwned(layout, old); } catch (Exception error) { Warn(error); }
      }
      finally { old.Layouts.Clear(); }
    }
    private sealed class BuildBinding
    {
      internal readonly WorldHookBinding World;
      internal readonly List<WeakReference<FactionSectionLayout>> Layouts = new List<WeakReference<FactionSectionLayout>>();
      internal BuildBinding(GameState state) { World = new WorldHookBinding(state); }
      internal void Disarm() => World.Disarm();
    }
    private sealed class LayoutOwner { internal BuildBinding Binding; internal object Lease; }
    private static void RestoreOwned(FactionSectionLayout layout, BuildBinding owner, object lease = null)
    {
      if (!layoutOwners.TryGetValue(layout, out var record) || !ReferenceEquals(record.Binding, owner) ||
          (lease != null && !ReferenceEquals(record.Lease, lease))) return;
      layoutOwners.Remove(layout); layout.Restore();
    }

    private static FieldInfo RequireField(Type type, string name, Type expected)
    {
      var field = AccessTools.DeclaredField(type, name);
      if (field == null || field.FieldType != expected)
        throw new MissingFieldException(type.FullName, name);
      return field;
    }

    private static MethodInfo RequireMethod(Type type, string name, params Type[] args)
    {
      var method = AccessTools.DeclaredMethod(type, name, args);
      if (method == null || method.ReturnType != typeof(void))
        throw new MissingMethodException(type.FullName, name);
      return method;
    }

    private static void HideEmblems(Def def, ref bool __result)
    {
      if (!ProcessHookLifecycle.RestartRequired && current != null && current.TryGetTarget(out var owner) &&
          owner.World.IsEligible && ProcessHookLifecycle.Compatible(entriesTarget, HarmonyId) &&
          def != null && FactionIdentity.IsEmblem(def.Id))
        __result = false;
    }
    private static bool SpawnSections(BuildMenuWidget __instance, WButtonIconText itemPrefab,
        ref int idx, IReadOnlyList<Def> defs)
    {
      BuildBinding owner;
      try
      {
        var tool = buildToolField?.GetValue(__instance);
        var state = tool == null ? null : toolStateField?.GetValue(tool) as GameState;
        if (state == null || !bindings.TryGetValue(state, out owner) || !owner.World.Matches(state) ||
            !ProcessHookLifecycle.Compatible(entriesTarget, HarmonyId))
        {
          if (state != null && bindings.TryGetValue(state, out var stale)) Cleanup(stale);
          return true;
        }
      }
      catch (Exception error) { Warn(error); return true; }
      object lease = null;
      Lifetime childLife = null;
      Lifetime outerLife = null;
      var originalIndex = idx;
      FactionSectionLayout layout = null;
      try
      {
        var host = (WGroup)contentField.GetValue(__instance);
        if (host == null || host.Container == null || defs == null)
          throw new InvalidOperationException("missing build content");
        var priorLayout = host.Container.GetComponent<FactionSectionLayout>();
        var entries = defs.Where(def => def != null && !FactionIdentity.IsEmblem(def.Id)).ToList();
        if (!entries.Any(def => FactionIdentity.Section(def.Id) != 0))
        {
          if (priorLayout != null) RestoreOwned(priorLayout, owner);
          return true;
        }
        outerLife = (Lifetime)lifetimeField.GetValue(__instance);
        if (outerLife == null || outerLife.IsDisposed)
          throw new InvalidOperationException("missing active build-tab lifetime");
        var headerPrefab = ResourceLibrary.FindPrefab<WText>(UIPrefabId.WText_HeaderSeparator);
        if (headerPrefab == null || itemPrefab == null)
          throw new InvalidOperationException("missing native build-entry prefab");
        var groups = new List<BuildMenuGroups.Entry>[7];
        for (var section = 0; section < groups.Length; section++)
          groups[section] = BuildMenuGroups.Collapse(entries.Where(def => FactionIdentity.Section(def.Id) == section).ToList());

        layout = priorLayout ?? host.Container.gameObject.AddComponent<FactionSectionLayout>();
        if (layoutOwners.TryGetValue(layout, out var previous)) RestoreOwned(layout, previous.Binding);
        lease = new object();
        layoutOwners.Add(layout, new LayoutOwner { Binding = owner, Lease = lease });
        owner.Layouts.RemoveAll(reference => !reference.TryGetTarget(out _));
        if (!owner.Layouts.Any(reference => reference.TryGetTarget(out var known) && ReferenceEquals(known, layout)))
          owner.Layouts.Add(new WeakReference<FactionSectionLayout>(layout));
        layout.Configure();
        childLife = outerLife.CreateChild("SWOBuildSections");
        var leasedLayout = layout; var leasedOwner = owner; var leasedToken = lease;
        childLife.OnDispose(() => RestoreOwned(leasedLayout, leasedOwner, leasedToken));
        lifetimeField.SetValue(__instance, childLife);
        for (var section = 0; section < groups.Length; section++)
        {
          if (groups[section].Count == 0)
            continue;
          if (section != 0)
          {
            var title = section == 1 ? "Imperial" : section == 2 ? "Gungan" : section == 3 ? "SithOrder" : section == 4 ? "Kaminoan" : section == 5 ? "Naboo" : "Genosian";
            var key = "StarWarsOverhaul.BuildMenu." + title;
            var text = UISpawn.Widget(childLife, headerPrefab, host.Container, idx++);
            text.SetText(key.TOrNull() ?? (section == 1 ? "Galactic Empire" : section == 3 ? "Sith Order" : title));
            if (text.GetComponent<FactionSectionHeading>() == null)
              text.gameObject.AddComponent<FactionSectionHeading>();
            foreach (var graphic in text.GetComponentsInChildren<Graphic>(true))
              graphic.raycastTarget = false;
          }
          foreach (var entry in groups[section])
          {
            if (entry.Group == null)
              spawnButton.Invoke(__instance, new object[] { itemPrefab, idx++, entry.Def });
            else
              spawnGroup.Invoke(__instance, new object[] { idx++, entry.Group, entry.Members });
          }
        }
        LayoutRebuilder.MarkLayoutForRebuild(host.Container);
        return false;
      }
      catch (Exception error)
      {
        childLife?.Dispose();
        idx = originalIndex;
        if (layout != null) RestoreOwned(layout, owner, lease);
        Warn(error.GetBaseException());
        return true;
      }
      finally
      {
        if (outerLife != null)
          lifetimeField.SetValue(__instance, outerLife);
      }
    }

    private static void Warn(Exception error)
    {
      if (warned)
        return;
      warned = true;
      ProcessHookLifecycle.SafeWarn("Star Wars Overhaul kept the Core build-menu layout: " + error.Message);
    }
  }
}