using System;
using Game.Systems.UIUX;
using Game.Utils;
using KL.Utils;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Systems.ConstructionSections
{
  public sealed partial class BuildMenuSectionsSys
  {
    private sealed partial class SectionPanel
    {
      private RectTransform returnHost, returnViewport;
      private TMP_Text returnText;
      private Lifetime returnLife;
      private ScrollRect.ScrollRectEvent returnEvent;
      private static bool reportedScrollLoss;

      private static void ScrollWarning(string reason)
      {
        if (reportedScrollLoss)
          return;
        reportedScrollLoss = true;
        ProcessHookLifecycle.SafeWarn("[ConstructionSections] My tabs: Scroll to editor unavailable. " + reason);
      }

      private RectTransform DraftViewport => draftScroll.viewport != null ? draftScroll.viewport :
        draftScroll.transform as RectTransform;

      private void AttachReturn()
      {
        try
        {
          if (!OwnScroll || DraftViewport == null ||
             !draftScroll.content.IsChildOf(DraftViewport) || DraftViewport == draftScroll.content)
          {
            ScrollWarning("No owning vertical Construction viewport.");
            return;
          }
          returnViewport = DraftViewport;
          returnLife = life.CreateChild("DraftReturn");
          returnHost = SectionControls.Create(returnViewport, "CS scroll to editor");
          returnHost.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
          returnHost.anchorMin = returnHost.anchorMax = returnHost.pivot = new Vector2(1, 0);
          returnHost.anchoredPosition = new Vector2(-22, 4);
          // Always measure the first caption, even at the default RectTransform width.
          returnHost.sizeDelta = Vector2.zero;
          returnText = SectionControls.Label(returnHost, style, T("draftBack", "↑ Scroll to editor"), BackToEditor, true);
          Tooltip.CreateFor(returnLife, menu, (RectTransform)returnText.transform.parent,
            T("draftBackTip", "Scroll to the top of My tabs. Your draft stays open and unsaved."));
          returnHost.gameObject.SetActive(false);
          returnEvent = draftScroll.onValueChanged;
          returnEvent.AddListener(ReturnScrolled);
        }
        catch (Exception error)
        {
          DetachReturn();
          ScrollWarning("Could not bind viewport controls. " + error.GetType().Name);
        }
      }

      private void DetachReturn()
      {
        try
        {
          returnEvent?.RemoveListener(ReturnScrolled);
        }
        catch (Exception e) { ScrollWarning("Scroll listener release: " + e.GetType().Name); }
        returnEvent = null;
        try
        {
          returnLife?.Dispose();
        }
        catch (Exception e) { ScrollWarning("Tooltip release: " + e.GetType().Name); }
        returnLife = null;
        try
        {
          SectionControls.Destroy(returnHost);
        }
        catch (Exception e) { ScrollWarning("Return control release: " + e.GetType().Name); }
        returnText = null;
        returnHost = returnViewport = null;
      }

      private void ReturnScrolled(Vector2 position) => SyncReturn();

      private void SyncReturn(bool restyle = false)
      {
        if (!editingDraft || returnHost == null)
          return;
        try
        {
          if (!Active || menu.CurrentTab != tab || !OwnScroll ||
             returnViewport == null || DraftViewport != returnViewport || !draftScroll.content.IsChildOf(returnViewport))
          {
            returnHost.gameObject.SetActive(false);
            if (Active && menu.CurrentTab == tab)
              ScrollWarning("Construction viewport ownership changed.");
            return;
          }
          if (restyle)
            NativeTheme.Control(returnText);
          var area = returnViewport.rect;
          float width = DraftScrollPolicy.Width(area.width);
          if (width < 80)
          {
            returnHost.gameObject.SetActive(false);
            return;
          }
          if (restyle || Mathf.Abs(width - returnHost.sizeDelta.x) > .1f)
          {
            var measured = returnText.GetPreferredValues(returnText.text, width - 12, 1000);
            returnHost.sizeDelta = new Vector2(width, Mathf.Max(30, Mathf.Ceil(measured.y) + 8));
          }
          float Y(float y) => returnViewport.InverseTransformPoint(toolbar.TransformPoint(new Vector3(0, y, 0))).y;
          bool show = DraftScrollPolicy.Show(draftScroll.content.rect.height, area.height,
            draftScroll.verticalNormalizedPosition, Y(toolbar.rect.yMax) - area.yMax,
            Mathf.Min(area.height, Y(toolbar.rect.yMin) - area.yMin), returnHost.sizeDelta.y);
          if (returnHost.gameObject.activeSelf != show)
            returnHost.gameObject.SetActive(show);
        }
        catch (Exception e)
        {
          if (returnHost != null)
            returnHost.gameObject.SetActive(false);
          ScrollWarning("Could not measure editor position. " + e.GetType().Name);
        }
      }
    }
  }
}
