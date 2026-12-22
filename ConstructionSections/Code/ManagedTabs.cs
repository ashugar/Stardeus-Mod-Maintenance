using System;
using System.Collections.Generic;
using System.Linq;
using Game.Utils;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Systems.ConstructionSections
{
  internal sealed partial class TabPager
  {
    private Slot[] allSlots;
    private Dictionary<string, string> titles;
    private bool managed, filtered;
    private TMP_Text recovery;
    private TabHistory history;
    private float? resumeFraction;
    private Slot resume;
    private object editOwner;
    private string editFocus, shown;
    private Action<string> choose;
    private TabPreferences display;
    private float beforeUpper, beforeLower;
    private bool reportedReload;

    // The panel owns the mutable draft. The pager only renders an immutable snapshot.
    internal bool PreviewTabs(object owner, TabPreferences draft, string focus, Action<string> select)
    {
      if (!Active || owner == null || Preferences == null || draft == null || filtered ||
        (editOwner != null && !ReferenceEquals(owner, editOwner)) || !allSlots.All(Owns))
        return false;
      try
      {
        var value = draft.Save();
        if (editOwner == null)
        {
          beforeUpper = upper.Motion.Fraction;
          beforeLower = lower.Motion.Fraction;
          editOwner = owner;
          reportedReload = false;
          resume = null;
          resumeFraction = null;
        }
        editFocus = focus;
        choose = select;
        if (shown != value)
        {
          var snapshot = new TabPreferences(value, Available);
          ClearTints();
          Restore();
          ConfigureTabs(snapshot);
          shown = value;
        }
        if (!Active)
          return false;
        var width = Mathf.Min(menu.Rect.rect.width, row.rect.width);
        if (width < 1)
        {
          CancelTabs(owner);
          return false;
        }
        settle = 1;
        Measure(width);
        if (!Active || lease == null)
        {
          CancelTabs(owner);
          return false;
        }
        PaintTabs();
        return true;
      }
      catch (Exception e) { Fail(e); return false; }
    }

    private void EndPreview()
    {
      editOwner = null;
      editFocus = shown = null;
      choose = null;
      display = null;
    }
    internal void CancelTabs(object owner)
    {
      if (owner == null || !ReferenceEquals(owner, editOwner))
        return;
      EndPreview();
      if (Preferences == null || allSlots == null)
        return;
      try
      {
        ClearTints();
        Restore();
        upper.Motion.Reset(beforeUpper);
        lower.Motion.Reset(beforeLower);
        restorePosition = true;
        if (lifetime == null || lifetime.IsDisposed || !allSlots.All(Owns))
          return;
        ConfigureTabs(Preferences);
        LayoutRebuilder.MarkLayoutForRebuild(row);
      }
      catch (Exception e) { Fail(e); }
    }
    internal TabPreferences Preferences
    {
      get; private set;
    }
    internal IEnumerable<string> Available => allSlots.Select(s => s.Id);
    internal string OriginalTitle(string id) => titles != null && titles.TryGetValue(id, out var title) ? title : id;

    private void InitializeManagement(bool filtering, bool opening, string requested)
    {
      allSlots = slots;
      filtered = filtering;
      try
      {
        titles = allSlots.ToDictionary(s => s.Id, s => s.Button.Text.text, StringComparer.Ordinal);
        var raw = The.Prefs.GetStringAutoHash(TabPreferences.Key, null) ?? The.Prefs.GetStringAutoHash(TabPreferences.LegacyKey, null);
        var prefs = new TabPreferences(raw, Available);
        ConfigureTabs(prefs);
        history = TabHistory.Read(The.Prefs.GetStringAutoHash(TabHistory.Key, null) ?? The.Prefs.GetStringAutoHash(TabHistory.LegacyKey, null));
        if (history == null || filtering)
          return;
        upper.Motion.Reset(history.PinnedFraction);
        lower.Motion.Reset(history.Fraction);
        var saved = slots.FirstOrDefault(s => s.Id == history.Id);
        if (opening && (themes.ContainsKey(history.Id) || SourceSections.SupportsTab(history.Id)) &&
          history.Resume(requested, menu.CurrentTab, filtering, saved != null, themes.ContainsKey(history.Id)))
          resume = saved;
        if (resume != null || menu.CurrentTab == history.Id)
          resumeFraction = history.Fraction;
      }
      catch (Exception e)
      {
        slots = allSlots;
        ClearManagement();
        allSlots = slots;
        ProcessHookLifecycle.Failure("Tab preferences unavailable", e);
      }
    }

    private void ConfigureTabs(TabPreferences prefs)
    {
      var map = allSlots.ToDictionary(s => s.Id, StringComparer.Ordinal);
      slots = prefs.Order.Where(id => !prefs.Hidden(id)).Select(id => map[id]).ToArray();
      display = prefs;
      if (editOwner == null)
        Preferences = prefs;
      managed = slots.Length != allSlots.Length || !slots.SequenceEqual(allSlots) ||
        slots.Any(s => prefs.Alias(s.Id) != null);
      if (recovery != null)
        SectionControls.Destroy((RectTransform)recovery.transform.parent);
      recovery = null;
      if (editOwner == null && slots.Length < allSlots.Length)
      {
        // Recovery remains reachable even if every sectioned tab is hidden.
        recovery = SectionControls.Label(row, slots[0].Button.Text, PanelText.Get("recoverTabs", "Show all tabs"), () =>
        {
          if (!Active || editOwner != null || Preferences == null)
            return;
          var draft = new TabPreferences(Preferences.Save(), Available);
          draft.ShowAvailable();
          CommitTabs(draft);
        }, true);
        recovery.transform.parent.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        recovery.transform.parent.gameObject.SetActive(false);
      }
      settle = 2;
      measured = -1;
    }

    internal bool CommitTabs(TabPreferences draft)
    {
      if (!Active || draft == null || allSlots == null || !allSlots.All(Owns))
        return false;
      var parent = lifetime;
      TabPreferences next;
      try
      {
        var saved = draft.Save();
        next = new TabPreferences(saved, Available);
        PreferenceWrites.Text(TabPreferences.Key, saved);
      }
      catch (Exception e)
      {
        ProcessHookLifecycle.Failure("Tab Apply failed", e);
        return false;
      }
      // A successful save request ends the transaction even if Core replaced the UI.
      try
      {
        if (!ReferenceEquals(lifetime, parent))
          return true;
        EndPreview();
        Preferences = next;
        if (!Active || allSlots == null || !allSlots.All(Owns))
        {
          Release();
          return true;
        }
        ClearTints();
        Restore();
        resumeFraction = null;
        restorePosition = true;
        ConfigureTabs(next);
        LayoutRebuilder.MarkLayoutForRebuild(row);
        ProcessHookLifecycle.SafeInfo("[ConstructionSections] Tab settings applied, visible=" + slots.Length + ", hidden=" + (allSlots.Length - slots.Length) + ", global save requested.");
      }
      catch (Exception e) { Fail(e); }
      return true;
    }
    private bool ResumeView()
    {
      var saved = resume;
      resume = null;
      if (saved == null || filtered || menu.CurrentTab != "Floors" || !Owns(saved) ||
        saved.Button.Button == null || !saved.Button.Button.IsInteractable())
        return false;
      // Use the existing click path, including fresh shortcut eligibility checks.
      var fraction = resumeFraction;
      var parent = lifetime;
      saved.Button.Button.onClick.Invoke();
      if (Active && ReferenceEquals(lifetime, parent))
        resumeFraction = TabHistory.AfterClick(fraction, true, saved.Id, menu.CurrentTab, filtered);
      return true;
    }

    private void RememberView()
    {
      if (filtered || selected == null || menu == null || slots == null || Preferences == null)
        return;
      try
      {
        var id = menu.CurrentTab;
        if (id == null || !slots.Any(s => s.Id == id) || (!SourceSections.SupportsTab(id) && !themes.ContainsKey(id)))
          return;
        var value = new TabHistory(id, lower.Motion.Fraction, upper.Motion.Fraction).Save();
        if (The.Prefs.GetStringAutoHash(TabHistory.Key, null) == value)
          return;
        PreferenceWrites.Text(TabHistory.Key, value);
      }
      catch (Exception e) { ProcessHookLifecycle.Failure("Tab view save failed", e); }
    }
    private void ClearManagement()
    {
      if (recovery != null)
        SectionControls.Destroy((RectTransform)recovery.transform.parent);
      recovery = null;
      allSlots = null;
      titles = null;
      Preferences = null;
      EndPreview();
      restorePosition = false;
      managed = false;
      resume = null;
      history = null;
      resumeFraction = null;
    }
  }
}
