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

namespace Game.Systems.ConstructionSections
{
  public sealed partial class BuildMenuSectionsSys : GameSystem
  {
    private const string HarmonyId = "jleas.stardeus.constructionsections.renderer";
    private static FieldInfo contentField;
    private static FieldInfo lifetimeField;
    private static MethodInfo spawnButton;
    private static MethodInfo spawnGroup;
    private static void AuditRegistry(BuildBinding owner, GameState state)
    {
      if (owner.Audited)
        return;
      owner.Audited = true;
      try
      {
        ProcessHookLifecycle.Event("Registry", "First-menu snapshot. Later registration changes are excluded.", false);
        SectionApi.AuditRegistrations(state, (text, warning) => ProcessHookLifecycle.Event("Registry", text, warning));
      }
      catch (Exception error) { ReportFailure("Registry inspection", error); }
    }
    private static object declaration;
    private static MethodInfo entriesTarget;
    private static FieldInfo buildToolField, toolStateField;
    private static readonly ConditionalWeakTable<GameState, BuildBinding> bindings = new ConditionalWeakTable<GameState, BuildBinding>();
    private static WeakReference<BuildBinding> current;
    private static readonly ConditionalWeakTable<ConstructionSectionLayout, LayoutOwner> layoutOwners = new ConditionalWeakTable<ConstructionSectionLayout, LayoutOwner>();
    private BuildBinding binding;
    private RegistrationLifetime registrations;

    public override string Id => "ConstructionSectionsBuildMenuSections";
    public override bool SkipInSandbox => false;

    [SelfInit]
    private static void Register()
    {
      ProcessHookLifecycle.StartLog();
      GameSystems.Register("ConstructionSectionsBuildMenuSections", () => new BuildMenuSectionsSys());
    }

    protected override void OnInitialize()
    {
      try
      {
        // Establish registry ownership even when the renderer must yield.
        registrations = RegistrationLifetime.Begin(S);
        // Competing renderers are checked by patch ownership here and at render time.
        var type = typeof(BuildMenuWidget);
        contentField = RequireField(type, "content", typeof(WGroup));
        lifetimeField = RequireField(type, "tabLifetime", typeof(Lifetime));
        spawnButton = RequireMethod(type, "SpawnButton", typeof(WButtonIconText), typeof(int), typeof(Def));
        spawnGroup = RequireMethod(type, "SpawnGroupButton", typeof(int), typeof(string), typeof(List<Def>));
        var entries = RequireMethod(type, "SpawnEntries", typeof(WButtonIconText),
          typeof(int).MakeByRefType(), typeof(IReadOnlyList<Def>));
        entriesTarget = entries;
        var foreign = Harmony.GetPatchInfo(entries);
        if (foreign != null && foreign.Owners.Any(owner => owner != HarmonyId))
          throw new InvalidOperationException("another mod changes the build-entry renderer");
        buildToolField = RequireField(type, "buildTool", typeof(ToolPlaceTiles));
        toolStateField = RequireField(typeof(Tool), "S", typeof(GameState));

        if (!ProcessHookLifecycle.Ensure(ref declaration, "BuildMenuSections", HarmonyId,
            new MethodBase[] { entries },
            new[] { AccessTools.DeclaredMethod(typeof(BuildMenuSectionsSys), nameof(SpawnSections)) },
            new[] { true }))
        {
          Disarm();
          return;
        }
        if (binding != null && binding.World.Matches(S))
          return;
        Disarm();
        if (current != null && current.TryGetTarget(out var prior))
          Cleanup(prior);
        binding = new BuildBinding(S);
        bindings.Remove(S);
        bindings.Add(S, binding);
        current = new WeakReference<BuildBinding>(binding);
        Listen(binding, S);
        ObserveMenuOpening();
        EnableSearch(binding);
        ReportColorPreferences();
        JsonSections.Load(S);
        if (SectionApi.Tabs(S).Count > 0 || HasPersonalTabs())
          TabDeclared(S);
        ProcessHookLifecycle.SafeInfo("[ConstructionSections] BuildMenuSections world binding armed.");
      }
      catch (Exception error)
      {
        Disarm();
        Warn(error);
      }
    }

    // Core increments GameId when the new-game iterator starts, after initialization.
    private void Listen(BuildBinding expected, GameState state)
    {
      expected.Listener = loaded =>
      {
        if (!ReferenceEquals(loaded, state) || !ReferenceEquals(S, state) ||
            !ReferenceEquals(binding, expected) || current == null ||
            !current.TryGetTarget(out var active) || !ReferenceEquals(active, expected) ||
            ProcessHookLifecycle.RestartRequired || expected.World.Matches(state))
          return;
        try
        {
          if (!ProcessHookLifecycle.Compatible(entriesTarget, HarmonyId))
            return;
          SectionApi.InvalidateTabs(state);
          expected.World.Disarm();
          RestoreLayouts(expected);
          expected.ReleasePager();
          expected.World = new WorldHookBinding(state);
          ProcessHookLifecycle.SafeInfo("[ConstructionSections] BuildMenuSections refreshed after load.");
        }
        catch (Exception ex) { Disarm(); Warn(ex); }
      };
      state.Sig.AfterLoadState.AddListener(expected.Listener);
    }

    public override void Unload() => ReleaseWorld();
    public override void OnDeactivate() => ReleaseWorld();
    private void ReleaseWorld()
    {
      // Both deactivation and unload can run. Detach the ticket first so cleanup
      // cannot release the same world twice, even if a callback re-enters.
      var ticket = registrations;
      registrations = null;
      try
      {
        Disarm();
      }
      finally
      {
        try
        {
          ticket?.End();
        }
        finally { if (ticket != null) ProcessHookLifecycle.FinishWorld(); }
      }
    }
    private void Disarm()
    {
      var old = binding;
      binding = null;
      if (old == null)
        return;
      Cleanup(old);
    }
    private static void Cleanup(BuildBinding old)
    {
      try
      {
        old.Disarm();
      }
      finally { RestoreLayouts(old); }
    }
    private static void RestoreLayouts(BuildBinding old)
    {
      try
      {
        foreach (var reference in old.Layouts)
          if (reference.TryGetTarget(out var layout) && layout != null)
            try
            {
              RestoreOwned(layout, old);
            }
            catch (Exception error) { Warn(error); }
      }
      finally { old.Layouts.Clear(); }
    }
    internal static IconAssets AssetsFor(GameState state) =>
      state != null && bindings.TryGetValue(state, out var active) && active.World.IsEligible
        ? active.Icons : null;

    internal static ScrollRect TabScroll(BuildMenuWidget menu)
    {
      var host = (WGroup)contentField?.GetValue(menu);
      // Core calls Show and binds the tabs before activating the menu.
      if (host == null || host.Container == null)
        return null;
      var scroll = host.Container.GetComponentInParent<ScrollRect>(true);
      if (scroll == null || scroll.content == null)
        return null;
      return scroll.content == host.Container || host.Container.IsChildOf(scroll.content) ? scroll : null;
    }

    // Authorize artwork only for the actual shortcut spawned in this menu generation.
    internal static Texture2D TabIcon(GameState state, string id, WTabButton button, out bool stacked)
    {
      stacked = false;
      if (state == null || !bindings.TryGetValue(state, out var binding) ||
          !binding.Decorated.TryGetValue(id, out var entry) ||
          !entry.Button.TryGetTarget(out var actual) || !ReferenceEquals(actual, button))
        return null;
      stacked = entry.Stacked;
      return IconAssets.Resolve(state, entry.Icon);
    }

    private sealed class BuildBinding
    {
      internal readonly IconAssets Icons = new();
      internal readonly Dictionary<string, (WeakReference<WTabButton> Button, IconSpec Icon, bool Stacked)> Decorated = new();
      internal WeakReference<TabPager> Pager;
      internal void ForgetMenu()
      {
        Decorated.Clear();
        if (source.TryGetTarget(out var state))
          SectionApi.ForgetObservation(state);
      }
      internal bool TabHookRequested, AdvancedSearch, Audited;
      internal readonly List<ShortcutTab> PersonalTabs = new();
      internal ShortcutTab Opening;
      internal List<Def> OpeningItems;
      internal WorldHookBinding World;
      internal readonly List<WeakReference<ConstructionSectionLayout>> Layouts = new List<WeakReference<ConstructionSectionLayout>>();
      internal KL.Signals.Signal1<GameState>.SignalListener Listener;
      readonly WeakReference<GameState> source;
      internal BuildBinding(GameState state)
      {
        World = new WorldHookBinding(state);
        source = new WeakReference<GameState>(state);
      }
      internal void ReleasePager()
      {
        try
        {
          if (Pager != null && Pager.TryGetTarget(out var pager) && pager != null)
            pager.Release();
        }
        catch (Exception ex) { ReportFailure("Tab pager cleanup", ex); }
        Pager = null;
        Decorated.Clear();
        Icons.Clear();
      }
      internal void Disarm()
      {
        World.Disarm();
        PersonalTabs.Clear();
        ReleasePager();
        if (source.TryGetTarget(out var state))
        {
          // A late unload from a replaced system must leave the new binding intact.
          if (bindings.TryGetValue(state, out var active) && ReferenceEquals(active, this))
          {
            bindings.Remove(state);
            JsonSections.Clear(state);
          }
          if (Listener != null)
            state.Sig?.AfterLoadState?.RemoveListener(Listener);
        }
        Listener = null;
      }
    }
    private sealed class LayoutOwner
    {
      internal BuildBinding Binding; internal object Lease; internal Lifetime Life;
    }
    private static void RestoreOwned(ConstructionSectionLayout layout, BuildBinding owner, object lease = null)
    {
      if (!layoutOwners.TryGetValue(layout, out var record) || !ReferenceEquals(record.Binding, owner) ||
          (lease != null && !ReferenceEquals(record.Lease, lease)))
        return;
      layoutOwners.Remove(layout);
      try
      {
        if (record.Life != null && !record.Life.IsDisposed)
          record.Life.Dispose();
      }
      finally { layout.Restore(); }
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

    // On demand only. This describes hook readiness, never the last rendered tab.
    internal static RendererStatus Status(GameState state)
    {
      if (ProcessHookLifecycle.RestartRequired)
        return RendererStatus.RestartRequired;
      if (state == null || entriesTarget == null)
        return RendererStatus.Inactive;
      try
      {
        var info = Harmony.GetPatchInfo(entriesTarget);
        if (info != null && info.Owners.Any(id => id != HarmonyId))
          return RendererStatus.Conflict;
        if (!bindings.TryGetValue(state, out var owner) || !owner.World.Matches(state))
          return RendererStatus.Inactive;
        var prefix = AccessTools.DeclaredMethod(typeof(BuildMenuSectionsSys), nameof(SpawnSections));
        return info != null && info.Prefixes.Any(p => p.owner == HarmonyId && p.PatchMethod == prefix)
          ? RendererStatus.Ready : RendererStatus.MissingHook;
      }
      catch (Exception) { return RendererStatus.Unavailable; }
    }

    private static object openingDeclaration;
    private sealed class OpeningRequest
    {
      internal string Requested;
    }
    private static readonly ConditionalWeakTable<BuildMenuWidget, OpeningRequest> openings = new();
    private static void ObserveMenuOpening()
    {
      try
      {
        if (!TabNavigationGuard.Check(typeof(BuildMenuWidget), typeof(Def), typeof(ToolPlaceTiles)))
          throw new InvalidOperationException("Core navigation changed, automatic tab restoration disabled");
        var show = RequireMethod(typeof(BuildMenuWidget), "Show", Type.EmptyTypes);
        if (show.IsStatic || show.IsGenericMethod)
          return;
        var observe = AccessTools.DeclaredMethod(typeof(BuildMenuSectionsSys), nameof(BeforeShow));
        RequireField(typeof(BuildMenuWidget), "filter", typeof(string));
        var after = AccessTools.DeclaredMethod(typeof(BuildMenuSectionsSys), nameof(AfterShow));
        ProcessHookLifecycle.Ensure(ref openingDeclaration, "TabHistory", HarmonyId + ".history",
          new MethodBase[] { show, show }, new[] { observe, after }, new[] { true, false });
      }
      catch (Exception e) { TabWarning(e); }
    }
    // Read only. ShowFor assigns the requested tab before entering Show.
    private static void BeforeShow(BuildMenuWidget __instance)
    {
      openings.Remove(__instance);
      if (current != null && current.TryGetTarget(out var owner) && owner.World.IsEligible)
        openings.Add(__instance, new OpeningRequest { Requested = __instance.CurrentTab });
    }
    // Short queries and developer tools skip SpawnEntries entirely.
    private static void AfterShow(BuildMenuWidget __instance, string ___filter)
    {
      if (!openings.TryGetValue(__instance, out _))
        return;
      try
      {
        var tool = buildToolField?.GetValue(__instance);
        if (tool == null || !(toolStateField?.GetValue(tool) is GameState state) ||
          !bindings.TryGetValue(state, out var owner) || !owner.World.Matches(state) ||
          !ProcessHookLifecycle.Compatible(entriesTarget, HarmonyId))
          return;
        PreparePager(__instance, owner, state, !string.IsNullOrWhiteSpace(___filter));
      }
      catch (Exception e) { TabWarning(e); }
      finally { openings.Remove(__instance); }
    }
    private static FieldInfo menuLifeField, searchInputField;
    private static void PreparePager(BuildMenuWidget menu, BuildBinding owner, GameState state, bool filtering)
    {
      try
      {
        var type = typeof(BuildMenuWidget);
        rowField ??= RequireField(type, "wTabRow", typeof(WTabRow));
        buttonsField ??= RequireField(type, "spawnedTabs", typeof(Dictionary<string, WTabButton>));
        menuLifeField ??= RequireField(type, "lifetime", typeof(Lifetime));
        var parent = (Lifetime)menuLifeField.GetValue(menu);
        var row = (WTabRow)rowField.GetValue(menu);
        var buttons = (Dictionary<string, WTabButton>)buttonsField.GetValue(menu);
        if (parent == null || parent.IsDisposed || row == null || row.Container == null || buttons.Count < 1)
          return;
        var pager = row.Container.GetComponent<TabPager>() ?? row.Container.gameObject.AddComponent<TabPager>();
        openings.TryGetValue(menu, out var request);
        openings.Remove(menu);
        pager.Bind(menu, buttons, parent, state, filtering, request != null, request?.Requested);
        owner.Pager = new WeakReference<TabPager>(pager);
        try
        {
          if (SearchReady(owner, state))
          {
            searchInputField ??= RequireField(type, "wSearch", typeof(WInput));
            pager.BindSearchHelp((WInput)searchInputField.GetValue(menu));
          }
          else
            pager.DropSearchHelp();
        }
        catch (Exception e) { pager.DropSearchHelp(); ReportFailure("Search help unavailable", e); }
      }
      catch (Exception e) { ReportFailure("Tab paging unavailable", e); }
    }

    private static bool SpawnSections(BuildMenuWidget __instance, WButtonIconText itemPrefab,
        ref int idx, ref IReadOnlyList<Def> defs, string ___filter)
    {
      BuildBinding owner;
      GameState state;
      try
      {
        var tool = buildToolField?.GetValue(__instance);
        state = tool == null ? null : toolStateField?.GetValue(tool) as GameState;
        if (state == null || !bindings.TryGetValue(state, out owner) || !owner.World.Matches(state) ||
            !ProcessHookLifecycle.Compatible(entriesTarget, HarmonyId))
        {
          // A tab can render before AfterLoadState. Restore its layout without
          // unregistering the listener needed to finish the transition.
          if (state != null && bindings.TryGetValue(state, out var stale))
            RestoreLayouts(stale);
          return true;
        }
      }
      catch (Exception error) { Warn(error); return true; }
      AuditRegistry(owner, state);
      PreparePager(__instance, owner, state, !string.IsNullOrWhiteSpace(___filter));
      object lease = null;
      Lifetime childLife = null;
      Lifetime outerLife = null;
      var originalIndex = idx;
      ConstructionSectionLayout layout = null;
      try
      {
        var host = (WGroup)contentField.GetValue(__instance);
        if (host == null || host.Container == null || defs == null)
          throw new InvalidOperationException("missing build content");
        var priorLayout = host.Container.GetComponent<ConstructionSectionLayout>();
        var shortcut = ReferenceEquals(owner.OpeningItems, defs) && owner.Opening?.Key == __instance.CurrentTab
          ? owner.Opening : null;
        if (!string.IsNullOrWhiteSpace(___filter) || (shortcut == null && !SourceSections.Native(__instance.CurrentTab, defs)))
        {
          if (priorLayout != null)
            RestoreOwned(priorLayout, owner);
          if (!string.IsNullOrWhiteSpace(___filter))
            FilterSearch(__instance, owner, state, ___filter, ref defs);
          return true;
        }
        var entries = defs.ToList();
        outerLife = (Lifetime)lifetimeField.GetValue(__instance);
        if (outerLife == null || outerLife.IsDisposed)
          throw new InvalidOperationException("missing active build-tab lifetime");
        var headerPrefab = ResourceLibrary.FindPrefab<WText>(UIPrefabId.WText_HeaderSeparator);
        if (headerPrefab == null || itemPrefab == null)
          throw new InvalidOperationException("missing native build-entry prefab");
        var groups = SourceSections.Sections(state, entries, shortcut).ToList();
        layout = priorLayout ?? host.Container.gameObject.AddComponent<ConstructionSectionLayout>();
        if (layoutOwners.TryGetValue(layout, out var previous))
          RestoreOwned(layout, previous.Binding);
        lease = new object();
        var record = new LayoutOwner { Binding = owner, Lease = lease };
        layoutOwners.Add(layout, record);
        owner.Layouts.RemoveAll(reference => !reference.TryGetTarget(out _));
        if (!owner.Layouts.Any(reference => reference.TryGetTarget(out var known) && ReferenceEquals(known, layout)))
          owner.Layouts.Add(new WeakReference<ConstructionSectionLayout>(layout));
        layout.Configure();
        childLife = outerLife.CreateChild("ConstructionSections");
        record.Life = childLife;
        var leasedLayout = layout;
        var leasedOwner = owner;
        var leasedToken = lease;
        childLife.OnDispose(() => RestoreOwned(leasedLayout, leasedOwner, leasedToken));
        var panel = new SectionPanel(__instance, itemPrefab, host.Container, layout, childLife, lease);
        panel.SetAppearance(owner.Pager, shortcut);
        panel.Populate(headerPrefab.Text, groups, ref idx, state);
        LayoutRebuilder.MarkLayoutForRebuild(host.Container);
        return false;
      }
      catch (Exception error)
      {
        childLife?.Dispose();
        idx = originalIndex;
        if (layout != null)
          RestoreOwned(layout, owner, lease);
        Warn(error.GetBaseException());
        return true;
      }
      finally
      {
        if (outerLife != null)
          lifetimeField.SetValue(__instance, outerLife);
      }
    }

    private static void Warn(Exception error) =>
      ReportFailure("Construction layout fallback", error);
  }
}