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
      private void BindColorTip(TMP_Text label, string key, string fallback)
      {
        // Core locates tips from the top raycast hit. The ratio cell has no button.
        var cell = (RectTransform)label.transform.parent;
        cell.GetComponent<Image>().raycastTarget = true;
        Tooltip.CreateFor(life, menu, cell, T(key, fallback));
      }
      private void BindPreviewTips()
      {
        foreach (var label in new[] { idleStatus, idleFace })
          BindColorTip(label, "previewTip", "Shows how this tab looks when another Construction tab is selected.");
        foreach (var label in new[] { activeStatus, activeFace })
          BindColorTip(label, "selectedPreviewTip", "Shows how this tab looks when it is selected in Construction.");
      }
      private void BindColorTips(TMP_Text contrastLabel, TMP_Text contrastHint, TMP_Text scopeLabel)
      {
        BindColorTip(contrastLabel, "contrastTip", "Click to cycle modes. Advisory keeps your color and warns about low contrast. Automatic can show black or white for readability. Unrestricted keeps your color without warnings. Your chosen color is preserved.");
        BindColorTip(contrastHint, "ratioTip", "Estimates contrast between the foreground and its background. Higher values are easier to read. Below 4.5 to 1, Advisory warns and Automatic adjusts the display. Opacity and theme affect the estimate.");
        BindColorTip(scopeLabel, "scopeTip", "Open the scope menu to choose Tab, Section, Building or Scrollbar. The property arrows stay within that scope.");
      }
    }
  }
}
