using System;
using System.Collections.Generic;
using System.Linq;
using Game.Systems.UIUX;
using Game.Utils;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Systems.ConstructionSections
{
  public sealed partial class BuildMenuSectionsSys
  {
    private sealed partial class SectionPanel
    {
      private const int BandCount = 9;
      private TMP_Text contrastLabel, contrastHint, colorApply;
      private bool coloring, confirmClear;
      private RectTransform picker;
      private TMP_Text targetLabel, fieldLabel, hexLabel, componentLabel, resetLabel, scopeLabel;
      private readonly TMP_Text[] digits = new TMP_Text[8];
      private string hex, clipboard;
      private bool starter, mixedSources;
      private IEnumerable<(string Key, string Color)> VisibleColors() =>
        rows.Where(row => !HiddenRow(row)).Select(row => (RowKey(row), Swatch(row, null)));

      private void LoadSwatch()
      {
        var (r, t) = targets[index];
        var value = IsTabField ? TabValue() : EmptySelection ? null : Swatch(r, t);
        mixed = EditingChecks && selection.Count > 1 && SectionSelection.Mixed(
          rows.Where(x => selection.Includes(RowKey(x))).Select(x => Swatch(x, null)));
        mixedSources = !mixed && EditingChecks && selection.Count > 1 &&
          ColorNavigation.MixedSources(rows.Where(x => selection.Includes(RowKey(x))).Select(x => draft.Get(RowKey(x) + Field + ".")));
        starter = value == null;
        hex = value ?? SectionSelection.Starter;
      }
      private int scope, index, field, cursor, component;
      private readonly List<(SectionView row, TileView tile)> targets = new();
      private string Field => ColorNavigation.Fields(scope)[field];
      private string CurrentKey
      {
        get
        {
          var (row, tile) = targets[index];
          return ColorNavigation.Key(scope, Field, IsTabField ? Palette.Tab(ColorId) : tabPrefix,
            row == null ? null : RowKey(row), tile?.Id);
        }
      }
      private void ChangeProperty(int direction)
      {
        field = ColorNavigation.Step(scope, field, direction);
        SelectColor();
      }
      private void OpenColors()
      {
        if (picker == null)
          BuildColors();
        colorApply.text = T("apply", "Apply");
        coloring = true;
        editing = false;
        editor.gameObject.SetActive(false);
        picker.gameObject.SetActive(true);
        toolbar.GetComponent<ConstructionSectionHeading>().Bands = BandCount;
        Scope(0);
        UpdateRows();
      }

      private void CloseColors(bool apply)
      {
        if (apply)
        {
          if (!CommitColorPreferences(draft, out bool incomplete))
          {
            if (Active && menu.CurrentTab == tab && colorApply != null)
              colorApply.text = incomplete ? T("colorPartial", "Rollback incomplete · retry") : T("contentsFailed", "Save failed · retry");
            return;
          }
        }
        else
          draft.Cancel();
        if (!Active || menu.CurrentTab != tab)
          return;
        coloring = false;
        selection.Clear();
        SyncChecks();
        targets.Clear();
        picker.gameObject.SetActive(false);
        toolbar.GetComponent<ConstructionSectionHeading>().Bands = 1;
        EndColorTargets();
        Mode(true);
      }

      private void Scope(int choice)
      {
        if (choice < 0 || choice > 3)
          return;
        bool carry = scope == 1 && !sectionDefault && selection.Count > 0 && choice == 2;
        colorId = null;
        scope = choice;
        sectionDefault = choice == 1;
        if (!carry)
          selection.Clear();
        SetTargets();
        SelectColor();
      }
      private void SetTargets()
      {
        targets.Clear();
        field = index = 0;
        batchIndex = -1;
        targets.Add((null, null));
        if (scope == 1 || scope == 2)
          foreach (var r in rows)
          if (!HiddenRow(r))
            targets.Add((r, null));
        if (scope != 2)
          return;
        foreach (var r in rows)
        foreach (var tile in r.Tiles)
          targets.Add((r, tile));
        if (selection.Count > 0)
        {
          var first = rows.FirstOrDefault(r => selection.Includes(RowKey(r)));
          if (first == null)
          {
            selection.Clear();
            return;
          }
          if (selection.Count == 1)
            index = targets.FindIndex(x => x.row == first);
          else
          {
            index = batchIndex = targets.Count;
            targets.Add((first, null));
          }
        }
      }
      private void SelectColor()
      {
        if (scope != 0)
          colorId = null;
        if (EmptySelection)
          selection.SelectIfMixed(VisibleColors());
        UpdateSelection();
        colorPicking = colorPager != null && colorPager.SelectColorTab(lease, ColorId, PickColorTab);
        cursor = component = 0;
        var (row, tile) = targets[index];
        scopeLabel.text = ScopeCaption(scope) + " ▼";
        UpdateScopeDropdown();
        targetLabel.text = TargetName(row, tile);
        targetLabel.transform.parent.GetComponent<Button>().interactable = scope == 1 || scope == 2;
        fieldLabel.text = T("color" + Field, Field);
        LoadSwatch();
        DisplayColor();
      }
      private void DisplayColor()
      {
        confirmClear = false;
        resetLabel.text = T("resetColors", "Reset all colors");
        foreach (var entry in editButtons)
          entry.button.interactable = !EmptySelection && !(mixed && entry.singleValue);
        bool blank = EmptySelection || mixed;
        hexLabel.text = EmptySelection ? "—" : mixed ? T("mixed", "Mixed") : (starter ? T("starter", "Starter") + " " : mixedSources ? T("mixedSources", "Mixed sources") + " " : draft.Get(CurrentKey) == null ? T("inherit", "Inherited") + " " : "") + "#" + hex;
        var sample = hexLabel.transform.parent.GetComponent<Image>();
        sample.color = blank ? NativeTheme.Panel : Paint.ColorOf(hex);
        hexLabel.color = blank ? NativeTheme.ControlText : Paint.Ink(null, hex, Color.white, NativeTheme.Panel);
        contrastLabel.text = T("contrast", "Contrast") + " / " + T("mode" + draft.Mode, draft.Mode);
        DisplayTabSamples();
        contrastHint.text = IsTabField && colorPicking && colorPager != null && colorPager.ColorPicking(lease)
          ? T("pickTab", "Click a tab to edit its colors") : "";
        if (!IsTabField && !blank && !starter && draft.Mode != "Unrestricted" && (Field == "Text" || Field == "Count" || Field == "TabText" || Field == "Name" || Field == "Handle"))
        {
          var (row, tile) = targets[index];
          string Background(SectionView target) => NativeTheme.Background(Field,
            key => Resolve(key, target, tile), target != null && unique && choices.Pinned(target.State.Token));
          var back = Background(row);
          var ratio = Palette.Ratio(hex, back);
          if (EditingChecks && selection.Count > 1)
            foreach (var other in rows)
            {
              if (other == row || !selection.Includes(RowKey(other)))
                continue;
              var candidate = Background(other);
              var otherRatio = Palette.Ratio(hex, candidate);
              if (otherRatio < ratio)
              {
                ratio = otherRatio;
                back = candidate;
              }
            }
          contrastHint.text = "~" + ratio.ToString("F2") + ":1";
          if (ratio < 4.5)
            contrastHint.text += " / " + (draft.Mode == "Automatic" ?
            T("adjusted", "Auto") + " #" + Palette.Foreground(hex, null, back, draft.Mode) : T("low", "Low contrast"));
        }
        var label = "RGBA"[component].ToString();
        var shown = mixed ? SectionSelection.CommonDigits(
          VisibleColors().Where(x => selection.Includes(x.Key)).Select(x => x.Color)) : hex;
        bool differs = shown[component * 2] == '—' || shown[component * 2 + 1] == '—';
        componentLabel.text = EmptySelection ? "—" : label + (differs ? " —" : " " + Palette.Channel(shown, component));
        for (int i = 0; i < 8; i++)
        {
          var digit = EmptySelection ? "—" : shown[i].ToString();
          digits[i].text = !EmptySelection && i == cursor ? "[" + digit + "]" : digit;
        }
      }
      private void EditComponent(Func<string, string> change, bool advance = false)
      {
        if (EmptySelection) return;
        if (EditingChecks)
          selection.Transform(draft, Field, VisibleColors(), change);
        else
          draft.Put(CurrentKey, change(hex));
        if (advance)
        {
          cursor = (cursor + 1) % 8;
          component = cursor / 2;
        }
        RefreshPreview();
      }

      private void Preview(string value)
      {
        if (EmptySelection)
          return;
        if (EditingChecks)
          selection.Edit(draft, Field, value);
        else
          draft.Put(CurrentKey, value);
        RefreshPreview();
      }

      private void RefreshPreview()
      {
        LoadSwatch();
        DisplayColor();
        UpdateRows();
        if (colorPager != null)
          colorPager.Preview(lease, draft);
      }

      private TMP_Text Cell(int band, int col, int total, string label, Action onClick)
      {
        Action click = onClick == null ? null : () => ActionSafe(() =>
        {
          if (!coloring)
            return;
          if (band != 6 || col != 3)
          {
            confirmClear = false;
            resetLabel.text = T("resetColors", "Reset all colors");
          }
          onClick();
        });
        var text = SectionControls.Label(picker, style, label, click, true, (float)col / total, (float)(col + 1) / total);
        var rect = (RectTransform)text.transform.parent;
        if (band >= 2 && band <= 5 || band == 6 && col <= 2)
          editButtons.Add((rect.GetComponent<Button>(), band == 6 && col == 0));
        toolbar.GetComponent<ConstructionSectionHeading>().Cell(text, band);
        rect.anchorMin = new Vector2(rect.anchorMin.x, 1 - (float)(band + 1) / BandCount);
        rect.anchorMax = new Vector2(rect.anchorMax.x, 1 - (float)band / BandCount);
        return text;
      }

      private void BuildColors()
      {
        picker = Layer(toolbar);
        BuildChecks();
        contrastLabel = Cell(7, 0, 2, "", () =>
        {
          draft.CycleMode();
          DisplayColor();
          UpdateRows();
          if (colorPager != null)
            colorPager.Preview(lease, draft);
        });
        contrastHint = Cell(7, 1, 2, "", null);
        scopeLabel = Cell(0, 0, 4, "", () => Scope((scope + 1) % 4));
        previousTarget = Cell(0, 1, 4, "", () => Navigate(-1));
        targetLabel = Cell(0, 2, 4, "", JumpTarget);
        BindColorTip(targetLabel, "targetTip", "Choose a default or edit individual targets.");
        nextTarget = Cell(0, 3, 4, "", () => Navigate(1));
        BindColorTips(contrastLabel, contrastHint, scopeLabel);
        BuildScopeDropdown();
        BuildTabSamples();
        BindPreviewTips();
        Cell(1, 0, 4, "<", () => ChangeProperty(-1));
        fieldLabel = Cell(1, 1, 4, "", () => ChangeProperty(1));
        Cell(1, 2, 4, ">", () => ChangeProperty(1));
        hexLabel = Cell(1, 3, 4, "", null);
        NativeTheme.Sample(hexLabel);
        for (int i = 0; i < 8; i++)
        {
          int ix = i;
          string preset = Palette.Presets[ix];
          var swatch = Cell(2, i, 8, "", () => Preview(preset));
          NativeTheme.Sample(swatch);
          swatch.transform.parent.GetComponent<Image>().color = Paint.ColorOf(preset);
          digits[i] = Cell(3, i, 8, "", () => { cursor = ix; component = ix / 2; DisplayColor(); });
        }
        for (int i = 0; i < 16; i++)
        {
          int ix = i;
          Cell(4, i, 16, "0123456789ABCDEF"[i].ToString(), () =>
          {
            EditComponent(value => Palette.Digit(value, cursor, ix), true);
          });
        }
        componentLabel = Cell(5, 0, 5, "", () => { component = (component + 1) % 4; cursor = component * 2; DisplayColor(); });
        int pos = 1;
        foreach (int delta in new[] { -16, -1, 1, 16 })
          Cell(5, pos++, 5, (delta > 0 ? "+" : "") + delta, () => EditComponent(value => Palette.Step(value, component, delta)));
        Cell(6, 0, 6, T("copy", "Copy"), () => clipboard = hex);
        Cell(6, 1, 6, T("paste", "Paste"), () => { if (clipboard != null) Preview(clipboard); });
        Cell(6, 2, 6, T("defaultColor", "Inherit"), () => Preview(null));
        resetLabel = Cell(6, 3, 6, "", () =>
        {
          if (!confirmClear)
          {
            confirmClear = true;
            resetLabel.text = T("confirmColors", "Confirm reset?");
            return;
          }
          draft.Reset(Palette.Root);
          SelectColor();
          UpdateRows();
          if (colorPager != null)
            colorPager.Preview(lease, draft);
        });
        colorApply = Cell(6, 4, 6, T("apply", "Apply"), () => CloseColors(true));
        EditorTip(colorApply, "colorSaveTip", "Apply saves the color draft. On failure, retry here. If rollback is incomplete, verify colors after reopening.");
        Cell(6, 5, 6, T("cancel", "Cancel"), () => CloseColors(false));
        toolbar.GetComponent<ConstructionSectionHeading>().Bind();
      }
    }
  }
}

