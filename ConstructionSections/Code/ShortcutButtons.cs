using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Game.Constants;
using Game.Data;
using Game.Systems.UIUX;
using Game.Tools;
using Game.UI;
using Game.Utils;
using HarmonyLib;
using KL.Pool;
using KL.Utils;

namespace Game.Systems.ConstructionSections
{
  public sealed partial class BuildMenuSectionsSys
  {
    private static MethodInfo appendTabs;
    private static bool tabsArmed;
    private static object tabDeclaration;
    private static MethodInfo buildTabs, loadTab;
    private static FieldInfo categoriesField, buttonsField, rowField;
    private static void Report(string message, bool warning = false,
      [System.Runtime.CompilerServices.CallerMemberName] string area = "General") =>
      ProcessHookLifecycle.Event(area, message, warning);

    private static void ReportFailure(string operation, Exception error) =>
      ProcessHookLifecycle.Failure(operation, error);

    private static void TabWarning(Exception error) =>
      ReportFailure("Shortcut tab unavailable", error);

    internal static RendererStatus ShortcutStatus(GameState state)
    {
      var common = Status(state);
      if (common != RendererStatus.Ready)
        return common;
      try
      {
        if (!bindings.TryGetValue(state, out var binding) || !binding.TabHookRequested)
          return RendererStatus.Inactive;
        if (buildTabs == null || loadTab == null || appendTabs == null)
          return RendererStatus.Unavailable;
        var build = Harmony.GetPatchInfo(buildTabs);
        var load = Harmony.GetPatchInfo(loadTab);
        return ShortcutPolicy.Readiness(build, load, appendTabs, tabsArmed);
      }
      catch (Exception) { return RendererStatus.Unavailable; }
    }

    private static void CheckTabs(bool installed)
    {
      var conflict = ShortcutPolicy.Conflict(Harmony.GetPatchInfo(buildTabs), Harmony.GetPatchInfo(loadTab),
        appendTabs, installed, out var guest);
      if (conflict != null)
      {
        Report("Shortcut hook conflict: " + conflict, true);
        throw new InvalidOperationException(conflict);
      }
      if (guest)
        Report("BuildTabs transpiler recognized: " + ShortcutPolicy.GuestOwner +
        " (GuestDeck.GuestResearchBuildMenu.Tabs). Checking native unlocks separately.");
    }
    internal static void TabDeclared(GameState state)
    {
      if (!bindings.TryGetValue(state, out var binding) || !binding.World.Active ||
          binding.TabHookRequested || current == null || !current.TryGetTarget(out var live) ||
          !ReferenceEquals(binding, live))
        return;
      binding.TabHookRequested = true;
      EnsureTabs();
    }

    private static void EnsureTabs()
    {
      try
      {
        tabsArmed = false;
        var type = typeof(BuildMenuWidget);
        buildTabs = RequireMethod(type, "BuildTabs");
        loadTab = RequireMethod(type, "LoadTab", typeof(string), typeof(List<Def>));
        categoriesField = RequireField(type, "cats", typeof(Dictionary<string, List<Def>>));
        buttonsField = RequireField(type, "spawnedTabs", typeof(Dictionary<string, WTabButton>));
        rowField = RequireField(type, "wTabRow", typeof(WTabRow));
        if (buildTabs.IsStatic || loadTab.IsStatic || buildTabs.IsGenericMethod || loadTab.IsGenericMethod)
          throw new InvalidOperationException("unsupported BuildTabs or LoadTab signature");
        appendTabs = RequireMethod(typeof(BuildMenuSectionsSys), nameof(AppendTabs), typeof(BuildMenuWidget));
        CheckTabs(false);
        if (!ProcessHookLifecycle.Ensure(ref tabDeclaration, "ShortcutTabs", ShortcutPolicy.Owner,
          new MethodBase[] { buildTabs }, new[] { appendTabs }, new[] { false }))
          throw new InvalidOperationException("ShortcutTabs registration refused by framework");
        CheckTabs(true);
        tabsArmed = true;
      }
      catch (Exception ex) { TabWarning(ex); }
    }

    private static GameState TabState(BuildMenuWidget menu, out ToolPlaceTiles tool)
    {
      tool = null;
      if (!tabsArmed || menu == null)
        return null;
      CheckTabs(true);
      tool = buildToolField.GetValue(menu) as ToolPlaceTiles;
      var state = tool == null ? null : toolStateField.GetValue(tool) as GameState;
      var status = Status(state);
      if (status != RendererStatus.Ready)
      {
        Report($"Shortcut renderer not ready: {status}.");
        return null;
      }
      return state;
    }

    private static bool HasPersonalTabs()
    {
      try
      {
        return !string.IsNullOrEmpty(The.Prefs.GetStringAutoHash(PersonalLayouts.Key, null));
      }
      catch (Exception ex) { ReportFailure("Player layout read", ex); return false; }
    }

    private sealed partial class SectionPanel
    {
      private bool PersonalReady()
      {
        if (!Active || menu.CurrentTab != tab)
          return false;
        try
        {
          var tool = buildToolField.GetValue(menu) as ToolPlaceTiles;
          var state = tool == null ? null : toolStateField.GetValue(tool) as GameState;
          if (state == null || Status(state) != RendererStatus.Ready)
            return false;
          if (!PersonalRefresh.Check(typeof(BuildMenuWidget)))
          {
            Report("My tabs unavailable: BuildMenuWidget.Rebuild contract changed.", true);
            return false;
          }
          TabDeclared(state);
          return ReferenceEquals(state, TabState(menu, out _));
        }
        catch (Exception ex) { TabWarning(ex); return false; }
      }

      private List<Def> PersonalEligible()
      {
        var result = new List<Def>();
        if (!Active || menu.CurrentTab != tab || TabState(menu, out var tool) == null)
          return result;
        var cats = (Dictionary<string, List<Def>>)categoriesField.GetValue(menu);
        var buttons = (Dictionary<string, WTabButton>)buttonsField.GetValue(menu);
        var unlocked = ShortcutTab.Eligible(tool.UnlockedParams, The.Defs.TryGet);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var pair in cats)
        {
          if (!SourceSections.SupportsTab(pair.Key) || !buttons.ContainsKey(pair.Key))
            continue;
          foreach (var def in pair.Value)
            if (def != null && ToolPlaceTiles.MenuTabOf(def) == pair.Key &&
               unlocked.TryGetValue(def.Id, out var eligible) && ReferenceEquals(def, eligible) && seen.Add(def.Id))
              result.Add(def);
        }
        return result;
      }
    }

    // Core owns spawnedTabs, selection, pooled disposal, and the actual build action.
    // Keep cats untouched so searches never include a second copy of a shortcut.
    private static void AppendTabs(BuildMenuWidget __instance)
    {
      try
      {
        if (current != null && current.TryGetTarget(out var active))
          active.ForgetMenu();
        var state = TabState(__instance, out var tool);
        if (state == null || !bindings.TryGetValue(state, out var binding))
          return;
        AuditRegistry(binding, state);
        var tabs = SectionApi.Tabs(state).ToList();
        // Button delegates hold weak references. Own personal tabs only for the
        // current menu generation, separately from public registrations.
        binding.PersonalTabs.Clear();
        try
        {
          var saved = The.Prefs.GetStringAutoHash(PersonalLayouts.Key, null);
          if (!string.IsNullOrEmpty(saved))
            binding.PersonalTabs.AddRange(new PersonalLayouts(saved).Render());
        }
        catch (Exception ex) { ReportFailure("Player tabs unavailable", ex); }
        tabs.AddRange(binding.PersonalTabs);
        if (tabs.Count == 0)
          return;
        var categories = (Dictionary<string, List<Def>>)categoriesField.GetValue(__instance);
        var buttons = (Dictionary<string, WTabButton>)buttonsField.GetValue(__instance);
        var row = (WTabRow)rowField.GetValue(__instance);
        var prefab = ResourceLibrary.FindPrefab<WTabButton>(UIPrefabId.WTabButton_Narrow);
        if (row == null || row.Container == null || prefab == null)
          throw new InvalidOperationException("missing native tab row or narrow tab prefab");
        var unlocked = ShortcutTab.Eligible(tool.UnlockedParams, The.Defs.TryGet);
        var used = new HashSet<string>(categories.Keys.Concat(buttons.Keys), StringComparer.OrdinalIgnoreCase);
        var labels = new HashSet<string>(used, StringComparer.OrdinalIgnoreCase);
        foreach (var nativeButton in buttons.Values)
          if (nativeButton != null && nativeButton.Text != null && !string.IsNullOrWhiteSpace(nativeButton.Text.text))
            labels.Add(nativeButton.Text.text.Trim());
        var nativeKeys = new HashSet<string>(buttons.Keys, StringComparer.Ordinal);
        var observation = SectionApi.BeginMenu(state);
        var added = new List<ShortcutTab>();
        foreach (var tab in tabs)
        {
          bool personal = binding.PersonalTabs.Contains(tab);
          var title = SectionApi.TabLabel(tab);
          if (used.Contains(tab.Key))
          {
            if (!personal)
              observation.Tabs[tab] = new TabObservation { Result = TabStatus.NameConflict };
            TabWarning(new InvalidOperationException("tab name already in use: " + (personal ? tab.Id : title)));
            continue;
          }
          var choices = tab.Visible(categories, nativeKeys.Contains, unlocked);
          if (!personal)
            observation.Record(tab, choices.Count == 0 ? TabStatus.NoEligibleChoices : TabStatus.ButtonAdded,
            categories, nativeKeys, unlocked, choices);
          if (choices.Count == 0)
          {
            if (!personal)
              Report($"Shortcut {tab.Id} omitted: no revealed, unlocked choices.");
            continue;
          }
          var display = PanelText.Unique(title, personal ? PanelText.Get("personal", "My tabs") : tab.Owner, tab.Id, labels);
          if (!personal && display != title)
            Report($"Disambiguated tab {tab.Owner}/{tab.Id}: {title} -> {display}");
          var button = PrefabPool.Spawn(prefab, row.Container);
          try
          {
            // Pooled buttons must not keep an old menu or its tab registry alive.
            var weakMenu = new WeakReference<BuildMenuWidget>(__instance);
            var weakTab = new WeakReference<ShortcutTab>(tab);
            button.Load(display, () =>
            {
              if (weakMenu.TryGetTarget(out var menu) && weakTab.TryGetTarget(out var liveTab))
                OpenShortcut(menu, liveTab, button);
            }, null);
            button.Rect.SetAsLastSibling();
            buttons.Add(tab.Key, button);
            added.Add(tab);
            if (!personal && tab.Icon != null)
              binding.Decorated[tab.Key] = (new WeakReference<WTabButton>(button), tab.Icon, tab.StackedIcon);
            labels.Add(display);
            labels.Add(tab.Key);
            used.Add(tab.Key);
            if (!personal)
              Report($"Shortcut {tab.Id} button added with {choices.Count} eligible definitions.");
          }
          catch
          {
            if (button != null)
              PrefabPool.Despawn(button.gameObject);
            throw;
          }
        }
        if (added.Any(t => t.Anchor != null))
        {
          var ours = new HashSet<string>(added.Select(t => t.Key), StringComparer.Ordinal);
          var native = buttons.Where(p => !ours.Contains(p.Key))
            .OrderBy(p => p.Value.Rect.GetSiblingIndex()).Select(p => p.Key);
          var order = TabPlacement.Plan(native, added, message => Report(message, true));
          // Move only our buttons. Preserve relative order of Core, developer and other mod tabs.
          for (int i = order.Count - 1; i >= 0; i--)
          {
            if (!ours.Contains(order[i]))
              continue;
            var rect = buttons[order[i]].Rect;
            if (i == order.Count - 1)
            {
              rect.SetAsLastSibling();
              continue;
            }
            var next = buttons[order[i + 1]].Rect.GetSiblingIndex();
            rect.SetSiblingIndex(rect.GetSiblingIndex() < next ? next - 1 : next);
          }
        }
        if (binding.PersonalTabs.Count > 0)
          Report("Personal tabs visible: " + added.Count(binding.PersonalTabs.Contains) + " of " + binding.PersonalTabs.Count + " configured with buildings.");
        observation.Complete = true;
      }
      catch (Exception ex) { TabWarning(ex); }
    }

    private static void OpenShortcut(BuildMenuWidget menu, ShortcutTab tab, WTabButton button)
    {
      try
      {
        var state = TabState(menu, out var tool);
        if (state == null || !bindings.TryGetValue(state, out var binding) ||
            binding.Opening != null || (!binding.PersonalTabs.Contains(tab) && !SectionApi.Tabs(state).Contains(tab)))
          return;
        var buttons = (Dictionary<string, WTabButton>)buttonsField.GetValue(menu);
        if (!buttons.TryGetValue(tab.Key, out var currentButton) || currentButton != button)
          return;
        var categories = (Dictionary<string, List<Def>>)categoriesField.GetValue(menu);
        var unlocked = ShortcutTab.Eligible(tool.UnlockedParams, The.Defs.TryGet);
        var items = tab.Visible(categories, buttons.ContainsKey, unlocked);
        if (items.Count == 0)
        {
          Report($"Shortcut {tab.Id} click ignored: no remaining eligible choices.");
          return;
        }
        binding.Opening = tab;
        binding.OpeningItems = items;
        try
        {
          loadTab.Invoke(menu, new object[] { tab.Key, items });
          Report($"Shortcut {tab.Id} LoadTab returned with {items.Count} eligible definitions.");
        }
        finally { binding.OpeningItems = null; binding.Opening = null; }
      }
      catch (Exception ex) { TabWarning(ex); }
    }
  }
}



