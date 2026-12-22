using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Systems.ConstructionSections
{
  internal sealed partial class TabPager
  {
    internal bool ColorPicking(object owner) => ReferenceEquals(owner, editOwner) && Active && lease != null;
    internal string[] ColorTargets() => slots?.Select(s => s.Id).ToArray() ?? Array.Empty<string>();
    internal string ColorTitle(string id) => Preferences?.Alias(id) ?? OriginalTitle(id);
    internal bool SelectColorTab(object owner, string id, Action<string> pick)
    {
      if (Preferences == null || !Active)
        return false;
      if (ColorPicking(owner) && editFocus == id)
        return true;
      return PreviewTabs(owner, Preferences, id, pick);
    }
  }

  public sealed partial class BuildMenuSectionsSys
  {
    private sealed partial class SectionPanel
    {
      private string colorId;
      private bool colorPicking;
      private TMP_Text idleStatus, activeStatus, idleFace, activeFace;
      private bool IsTabField => scope == 0 && Palette.Tabs.Contains(Field);
      private string ColorId => colorId ?? tab;
      private string ColorTitle => colorPager != null ? colorPager.ColorTitle(ColorId) : ColorId;

      private TabPaint TabSample(bool active) => colorPager != null ?
        colorPager.Face(draft, ColorId, active) : new TabPaint(draft, tab, tabDefaults, active, NativeTheme.Default);

      private string TabValue()
      {
        var face = TabSample(Field == "Selected" || Field == "SelectedText");
        return (Field == "Tab" || Field == "Selected" ? face.Fill : face.Requested) ?? NativeTheme.Default(Field);
      }
      private void PickColorTab(string id) => ActionSafe(() =>
      {
        if (!coloring || colorPager == null || !colorPager.ColorTargets().Contains(id))
          return;
        SwitchColorTab(id);
      });

      private void SwitchColorTab(string id)
      {
        int property = IsTabField ? field : 0;
        scope = 0;
        selection.Clear();
        colorId = id;
        SetTargets();
        field = property;
        SelectColor();
      }
      private void BuildTabSamples()
      {
        idleStatus = Cell(8, 0, 4, "", null);
        idleFace = Cell(8, 1, 4, "", null);
        activeStatus = Cell(8, 2, 4, "", null);
        activeFace = Cell(8, 3, 4, "", null);
        NativeTheme.Sample(idleFace);
        NativeTheme.Sample(activeFace);
      }

      private void DisplayTabSamples()
      {
        bool show = IsTabField;
        toolbar.GetComponent<ConstructionSectionHeading>().Bands = show ? BandCount : BandCount - 1;
        void Sample(bool active, TMP_Text status, TMP_Text sample)
        {
          status.transform.parent.gameObject.SetActive(show);
          sample.transform.parent.gameObject.SetActive(show);
          if (!show)
            return;
          var face = TabSample(active);
          sample.transform.parent.GetComponent<Image>().color = Paint.ColorOf(face.Surface);
          sample.color = Paint.ColorOf(face.Ink);
          sample.text = ColorTitle;
          var state = active ? T("sampleOn", "Selected preview") : T("sampleOff", "Preview");
          if (draft.Mode != "Unrestricted")
          {
            state += " ~" + face.Ratio.ToString("F2") + ":1";
            if (face.Adjusted)
              state += " / " + T("adjusted", "Auto") + " #" + face.Ink;
            else if (face.Ratio < 4.5)
              state += " / " + T("low", "Low contrast");
          }
          status.text = state;
        }
        Sample(false, idleStatus, idleFace);
        Sample(true, activeStatus, activeFace);
      }
      private void EndColorTargets()
      {
        colorPicking = false;
        colorId = null;
        if (colorPager == null)
          return;
        colorPager.CancelTabs(lease);
        colorPager.Preview(lease, null);
      }
    }
  }
}
