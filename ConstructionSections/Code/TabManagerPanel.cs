using System;
using System.Linq;
using Game.Systems.UIUX;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Systems.ConstructionSections
{
  public sealed partial class BuildMenuSectionsSys
  {
    private sealed partial class SectionPanel
    {
      private const int ManagerBands = 3;
      private Button tabEntry, applyTabs;
      private RectTransform manager;
      private TabPreferences tabDraft;
      private string focusTab;
      private int tabReset;
      private WPopupData tabInput;
      private TMP_Text tabTitle, iconMode, moveLeft, moveRight, pinTab, hideTab, restoreTab, restoreTabs;

      private void OpenTabManager()
      {
        if (colorPager == null || colorPager.Preferences == null)
          return;
        var model = new TabPreferences(colorPager.Preferences.Save(), colorPager.Available);
        var ids = model.Order.ToList();
        if (ids.Count == 0)
          return;
        if (manager == null)
          BuildTabManager();
        tabDraft = model;
        focusTab = ids.Contains(tab) ? tab : ids[0];
        tabReset = 0;
        editing = false;
        editor.gameObject.SetActive(false);
        manager.gameObject.SetActive(true);
        toolbar.GetComponent<ConstructionSectionHeading>().Bands = ManagerBands;
        UpdateRows();
        ShowTab();
      }

      private void FinishTabs(bool apply)
      {
        if (apply && (colorPager == null || !colorPager.CommitTabs(tabDraft)))
        {
          if (Active && menu.CurrentTab == tab)
            tabTitle.text = T("tabsFailed", "Could not save tabs");
          return;
        }
        if (!apply && colorPager != null)
          try
          {
            colorPager.CancelTabs(lease);
          }
          catch (Exception error) { TabWarning(error); }
        tabDraft = null;
        if (!Active || menu.CurrentTab != tab)
          return;
        manager.gameObject.SetActive(false);
        toolbar.GetComponent<ConstructionSectionHeading>().Bands = 1;
        Mode(true);
      }

      // A tab-strip click changes the editing target, never the underlying content.
      private void PickTab(string id) => ActionSafe(() =>
      {
        if (tabDraft == null || colorPager == null || !tabDraft.Order.Contains(id) || tabDraft.Hidden(id))
          return;
        focusTab = id;
        tabReset = 0;
        ShowTab();
      });

      private void ShowTab()
      {
        var ids = tabDraft.Order.ToList();
        int i = ids.IndexOf(focusTab);
        bool pinned = tabDraft.Pinned(focusTab), hidden = tabDraft.Hidden(focusTab);
        string original = colorPager.OriginalTitle(focusTab) ?? focusTab;
        var alias = tabDraft.Alias(focusTab);
        tabTitle.text = (i + 1) + " / " + ids.Count + "  " + (pinned ? T("pinned", "[Pinned]") + " " : "") +
          (hidden ? T("hiddenTab", "[Hidden]") + " " : "") + (alias == null ? original : alias + " (" + original + ")");
        iconMode.text = tabDraft.IconMode switch
        {
          TabIconMode.Compact => T("iconsCompact", "Icons · Compact"),
          TabIconMode.Stacked => T("iconsStacked", "Icons · Stacked"),
          _ => T("iconsAuto", "Icons · Automatic")
        };
        pinTab.text = pinned ? T("unpin", "Unpin") : T("pin", "Pin");
        hideTab.text = hidden ? T("showTab", "Show") : T("hideTab", "Hide");
        hideTab.transform.parent.GetComponent<Button>().interactable = hidden || ids.Any(k => k != focusTab && !tabDraft.Hidden(k));
        moveLeft.transform.parent.GetComponent<Button>().interactable = i > 0 && tabDraft.Pinned(ids[i - 1]) == pinned;
        moveRight.transform.parent.GetComponent<Button>().interactable = i >= 0 && i + 1 < ids.Count && tabDraft.Pinned(ids[i + 1]) == pinned;
        restoreTab.text = tabReset == 1 ? T("confirmColors", "Confirm reset?") : T("resetTab", "Reset tab");
        restoreTabs.text = tabReset == 2 ? T("confirmColors", "Confirm reset?") : T("resetAll", "Reset all tabs");
        applyTabs.interactable = false;
        if (colorPager.PreviewTabs(lease, tabDraft, focusTab, PickTab))
          applyTabs.interactable = true;
        else
          tabTitle.text = T("tabPreviewFailed", "Preview unavailable. Cancel and reopen Tabs.");
      }

      private void BrowseTab(int delta)
      {
        var ids = tabDraft.Order.ToList();
        focusTab = ids[(ids.IndexOf(focusTab) + ids.Count + delta) % ids.Count];
      }

      private void ResetTabs(int kind)
      {
        if (tabReset != kind)
        {
          tabReset = kind;
          return;
        }
        if (kind == 1)
          tabDraft.Reset(focusTab);
        else
          tabDraft.ResetAll();
        tabReset = 0;
      }

      private void CloseTabInput()
      {
        if (tabDraft != null && colorPager != null)
          try
          {
            colorPager.CancelTabs(lease);
          }
          catch (Exception error) { TabWarning(error); }
        tabDraft = null;
        tabInput?.Despawn();
        tabInput = null;
      }

      private void RenameTab()
      {
        var model = tabDraft;
        var id = focusTab;
        var original = colorPager.OriginalTitle(id) ?? id;
        var alias = model.Alias(id);
        tabInput = WPopup.Create(false, null, T("renameTab", "Rename tab"), null)
          .WithInput(T("tabInput", "Up to 48 characters. Leave blank for the original name."), original, alias ?? original, value =>
          {
            if (!Active || menu.CurrentTab != tab || tabDraft != model || colorPager == null)
              return null;
            string next = (value ?? "").Trim();
            if (next == original)
              next = "";
            if (next != (alias ?? "") && !model.Rename(id, next))
              return T("badTabName", "Invalid tab name");
            ActionSafe(ShowTab);
            return null;
          }).WithAction(T("done", "Done"), null).WithAction2(T("cancel", "Cancel"), null).Spawn(true);
      }

      private void BuildTabManager()
      {
        manager = Layer(toolbar);
        var marker = toolbar.GetComponent<ConstructionSectionHeading>();
        TMP_Text Add(int band, float start, float end, string label, Action action, bool reset = false)
        {
          Action click = action == null ? null : () => ActionSafe(() =>
          {
            if (tabDraft == null || (colorPager == null && (band != 2 || reset)))
              return;
            if (!reset)
              tabReset = 0;
            action();
            if (tabDraft != null && Active && menu.CurrentTab == tab && band != 2)
              ShowTab();
            if (reset)
              ShowTab();
          });
          var text = SectionControls.Label(manager, style, label, click, true, start, end);
          marker.Cell(text, band);
          return text;
        }
        Add(0, 0, .2f, T("prev", "Previous"), () => BrowseTab(-1));
        tabTitle = Add(0, .2f, .57f, "", null);
        iconMode = Add(0, .57f, .8f, "", () => tabDraft.CycleIcons());
        Tooltip.CreateFor(life, menu, (RectTransform)iconMode.transform.parent,
          T("iconsTip", "All tabs. Automatic follows each mod. Compact puts icons beside labels. Stacked puts them above when space allows."));
        var titleCell = (RectTransform)tabTitle.transform.parent;
        titleCell.GetComponent<Image>().raycastTarget = true;
        Tooltip.CreateFor(life, menu, titleCell, T("tabPreviewTip", "Click a tab to edit it. The outline marks your target. Use Previous or Next to reach hidden tabs. Apply saves the preview. Cancel discards it."));
        Add(0, .8f, 1, T("next", "Next"), () => BrowseTab(1));
        moveLeft = Add(1, 0, .2f, T("moveLeft", "Move left"), () => tabDraft.Move(focusTab, -1));
        moveRight = Add(1, .2f, .4f, T("moveRight", "Move right"), () => tabDraft.Move(focusTab, 1));
        pinTab = Add(1, .4f, .6f, "", () => tabDraft.TogglePin(focusTab));
        hideTab = Add(1, .6f, .8f, "", () => tabDraft.ToggleHidden(focusTab));
        Add(1, .8f, 1, T("renameTab", "Rename tab"), RenameTab);
        restoreTab = Add(2, 0, .25f, "", () => ResetTabs(1), true);
        restoreTabs = Add(2, .25f, .5f, "", () => ResetTabs(2), true);
        applyTabs = Add(2, .5f, .75f, T("apply", "Apply"), () => FinishTabs(true)).transform.parent.GetComponent<Button>();
        Add(2, .75f, 1, T("cancel", "Cancel"), () => FinishTabs(false));
        marker.Bind();
      }
    }
  }
}
