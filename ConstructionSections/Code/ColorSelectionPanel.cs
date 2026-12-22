using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Systems.ConstructionSections
{
  public sealed partial class BuildMenuSectionsSys
  {
    private sealed partial class SectionPanel
    {
      private readonly SectionSelection selection = new();
      private readonly Dictionary<SectionView, TMP_Text> checks = new();
      private readonly List<(Button button, bool singleValue)> editButtons = new();
      private TMP_Text previousTarget, nextTarget;
      private bool mixed;
      private bool sectionDefault;
      private int batchIndex = -1;
      private bool EditingChecks => (scope == 1 && !sectionDefault) || (scope == 2 && index == batchIndex);
      private bool EmptySelection => EditingChecks && selection.Count == 0;

      private static string ScopeName(int value) => value switch
      {
        0 => T("scopeTab", "Tab"),
        1 => T("scopeSection", "Section"),
        2 => T("scopeItem", "Building"),
        3 => T("scopeBar", "Scrollbar"),
        _ => throw new ArgumentOutOfRangeException(nameof(value))
      };
      private static string ScopeCaption(int value) => T("scopeLabel", "Scope") + " · " + ScopeName(value);
      private string TargetName(SectionView row, TileView tile)
      {
        if (scope == 0)
          return ColorTitle;
        if (scope == 3)
          return T("global", "All tabs");
        if (scope == 1 && sectionDefault)
          return T("sectionDefault", "All sections · default");
        if (EditingChecks && selection.Count != 1)
          return selection.Count + " " + T("selected", "selected") + (scope == 2 ? " / " + T("rowDefault", "Section default") : "");
        if (row == null)
          return T("buildingDefault", "All buildings · default");
        if (scope == 1)
          return row.State.Title;
        return row.State.Title + " / " + (tile == null ? T("rowDefault", "Section default") : tile.Label?.text ?? tile.Id);
      }
      private void JumpTarget()
      {
        if (scope == 1)
          sectionDefault = !sectionDefault;
        else if (scope == 2)
        {
          int visible = rows.Count(r => !HiddenRow(r));
          int tiles = targets.Count - 1 - visible - (batchIndex < 0 ? 0 : 1);
          index = ColorNavigation.Jump(index, visible, tiles, batchIndex >= 0);
        }
        else
          return;
        SelectColor();
      }

      private void BuildChecks()
      {
        foreach (var row in rows)
        {
          var box = SectionControls.Label(row.Header, style, "[ ]", () => ActionSafe(() =>
          {
            if (!coloring)
              return;
            var prior = Field;
            if (scope != 1)
            {
              bool keepChecks = EditingChecks;
              scope = 1;
              if (!keepChecks)
                selection.Clear();
              SetTargets();
              field = Math.Max(0, Array.IndexOf(Palette.Rows, prior));
            }
            if (sectionDefault)
              selection.Clear();
            sectionDefault = false;
            selection.Toggle(RowKey(row));
            SelectColor();
          }), true, 0, 0);
          ((RectTransform)box.transform.parent).offsetMax = new Vector2(47, -1);
          checks.Add(row, box);
          row.Marker.Bind();
        }
      }
      private void SyncChecks()
      {
        foreach (var pair in checks)
        {
          var title = (RectTransform)pair.Key.Label.transform.parent;
          title.offsetMin = new Vector2(coloring ? 49 : 1, 1);
          pair.Value.transform.parent.gameObject.SetActive(coloring);
          pair.Value.text = EditingChecks && selection.Includes(RowKey(pair.Key)) ? "[X]" : "[ ]";
        }
      }
      private void Navigate(int direction)
      {
        if (scope == 1)
        {
          sectionDefault = false;
          if (direction < 0)
            selection.All(rows.Where(row => !HiddenRow(row)).Select(RowKey));
          else
            selection.Clear();
        }
        else if (scope == 0 && colorPager != null)
        {
          var ids = colorPager.ColorTargets();
          if (ids.Length > 0)
          {
            int at = Array.IndexOf(ids, ColorId);
            SwitchColorTab(ids[at < 0 ? 0 : (at + ids.Length + direction) % ids.Length]);
            return;
          }
        }
        else
          index = (index + targets.Count + direction) % targets.Count;
        SelectColor();
      }
      private string Swatch(SectionView row, TileView tile) =>
        Palette.Effective(Field, key => Resolve(key, row, tile), NativeTheme.Default);

      private void UpdateSelection()
      {
        previousTarget.text = scope == 1 ? T("selectAll", "Select all") : T("prev", "Previous");
        nextTarget.text = scope == 1 ? T("clearSelection", "Clear selection") : T("next", "Next");
        bool canNavigate = scope == 0 ? colorPager != null && colorPager.ColorTargets().Length > 1 : scope == 1 || scope == 2 && targets.Count > 1;
        previousTarget.transform.parent.GetComponent<Button>().interactable = canNavigate;
        nextTarget.transform.parent.GetComponent<Button>().interactable = canNavigate;
        if (scope == 1)
          index = sectionDefault ? 0 : Math.Max(0, targets.FindIndex(x => x.row != null && selection.Includes(RowKey(x.row))));
        SyncChecks();
      }
    }
  }
}
