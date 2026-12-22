using System;
using System.Collections.Generic;
using Game.Systems.UIUX;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Game.Systems.ConstructionSections
{
  [DisallowMultipleComponent]
  public sealed class ConstructionSectionHeading : MonoBehaviour
  {
    internal int Rank = -1, Items;
    internal RectTransform ColorArea;
    internal int Bands = 1;
    private List<(TMP_Text text, int band)> cells;
    private float[] heights;
    internal void Cell(TMP_Text text, int band)
    {
      cells ??= new List<(TMP_Text, int)>();
      cells.Add((text, band));
    }
    private float MeasureBands(float width)
    {
      if (heights == null || heights.Length != Bands)
        heights = new float[Bands];
      for (int i = 0; i < Bands; i++)
        heights[i] = 28;
      foreach (var cell in cells)
      {
        if (!cell.text.gameObject.activeInHierarchy)
          continue;
        var rect = (RectTransform)cell.text.transform.parent;
        float w = Mathf.Max(1, width * (rect.anchorMax.x - rect.anchorMin.x) - 10);
        heights[cell.band] = Mathf.Max(heights[cell.band], Mathf.Ceil(cell.text.GetPreferredValues(cell.text.text, w, 10000).y) + 6);
      }
      float total = 0;
      for (int i = 0; i < Bands; i++)
        total += heights[i];
      foreach (var cell in cells)
      {
        if (!cell.text.gameObject.activeInHierarchy)
          continue;
        var rect = (RectTransform)cell.text.transform.parent;
        float top = 0;
        for (int i = 0; i < cell.band; i++)
          top += heights[i];
        var lo = new Vector2(rect.anchorMin.x, 1 - (top + heights[cell.band]) / total);
        var hi = new Vector2(rect.anchorMax.x, 1 - top / total);
        if (rect.anchorMin != lo)
          rect.anchorMin = lo;
        if (rect.anchorMax != hi)
          rect.anchorMax = hi;
      }
      return total;
    }
    private TMP_Text[] labels;
    internal void Bind() => labels = GetComponentsInChildren<TMP_Text>(true);
    internal float Height(float width)
    {
      if (labels == null || labels.Length == 0)
        return 28;
      if (Bands > 1 && cells != null)
        return MeasureBands(width);
      float height = 28;

      foreach (var label in labels)
        if (label != null && label.gameObject.activeInHierarchy)
        {
          var cell = (RectTransform)label.transform.parent;
          // The text rect includes horizontal insets and any reserved insignia space.
          var column = Mathf.Max(1, width * (cell.anchorMax.x - cell.anchorMin.x) + cell.sizeDelta.x
            + label.rectTransform.sizeDelta.x);
          height = Mathf.Max(height, Mathf.Ceil(label.GetPreferredValues(label.text, column, 10000).y) + 6);
        }
      return height * Bands;
    }
  }

  // Implements the interfaces directly because Unity allows only one
  // LayoutGroup subclass on an object. The disabled native layout is retained.
  public sealed class ConstructionSectionLayout : MonoBehaviour, ILayoutGroup, ILayoutElement
  {
    private LayoutGroup original;
    private GridLayoutGroup grid;
    private WrapLayoutGroup wrap;
    private RectTransform rect;
    private float contentHeight;
    private readonly List<RectTransform> children = new List<RectTransform>();
    public float minWidth => 0;
    public float maxWidth => float.PositiveInfinity;
    public float preferredWidth => rect != null ? rect.rect.width : 0;
    public float flexibleWidth => -1;
    public float minHeight => contentHeight;
    public float maxHeight => float.PositiveInfinity;
    public float preferredHeight => contentHeight;
    public float flexibleHeight => -1;
    public int layoutPriority => 1;

    public void Configure()
    {
      if (original == null)
      {
        LayoutGroup found = null;
        foreach (var candidate in GetComponents<LayoutGroup>())
        {
          if (!candidate.enabled)
            continue;
          if (found != null)
            throw new InvalidOperationException("multiple active build-menu layouts");
          found = candidate;
        }
        var foundGrid = found as GridLayoutGroup;
        var foundWrap = found as WrapLayoutGroup;
        if (foundGrid == null && foundWrap == null)
          throw new InvalidOperationException("unrecognized build-menu layout");
        if (foundGrid != null && (foundGrid.startAxis != GridLayoutGroup.Axis.Horizontal
            || foundGrid.startCorner != GridLayoutGroup.Corner.UpperLeft
            || foundGrid.constraint == GridLayoutGroup.Constraint.FixedRowCount))
          throw new InvalidOperationException("unrecognized grid direction");
        rect = GetComponent<RectTransform>();
        if (rect == null)
          throw new InvalidOperationException("missing build-menu rectangle");
        original = found;
        grid = foundGrid;
        wrap = foundWrap;
      }
      original.enabled = false;
      enabled = true;
      LayoutRebuilder.MarkLayoutForRebuild(rect);
    }

    public void Restore()
    {
      enabled = false;
      if (original != null)
        original.enabled = true;
      if (rect != null)
        LayoutRebuilder.MarkLayoutForRebuild(rect);
    }

    private void OnDisable()
    {
      if (original != null)
        original.enabled = true;
    }

    private void OnRectTransformDimensionsChange()
    {
      if (enabled && rect != null)
        LayoutRebuilder.MarkLayoutForRebuild(rect);
    }

    private void OnTransformChildrenChanged()
    {
      if (enabled && rect != null)
        LayoutRebuilder.MarkLayoutForRebuild(rect);
    }

    private readonly List<RectTransform> ordered = new();
    private readonly List<(int rank, int start, int length)> blocks = new();

    // Reorder only the visual copy. The native pool retains its sibling positions.
    private void ApplyOrder()
    {
      blocks.Clear();
      int end = -1;
      for (int i = 0; i < children.Count; i++)
      {
        var marker = children[i].GetComponent<ConstructionSectionHeading>();
        if (marker == null || marker.Rank < 0)
          continue;
        if (end >= 0 && end != i)
          return;
        end = i + 1 + marker.Items;
        if (end > children.Count)
          return;
        blocks.Add((marker.Rank, i, 1 + marker.Items));
      }
      LayoutActions.Arrange(children, blocks, ordered);
    }

    public void CalculateLayoutInputHorizontal()
    {
      children.Clear();
      foreach (Transform transform in transform)
      {
        var child = transform as RectTransform;
        if (child == null || !child.gameObject.activeInHierarchy)
          continue;
        var ignore = child.GetComponent<LayoutElement>();
        if (ignore == null || !ignore.ignoreLayout)
          children.Add(child);
      }
      ApplyOrder();
    }

    public void CalculateLayoutInputVertical() => Arrange(false);
    public void SetLayoutHorizontal() => Arrange(true);
    public void SetLayoutVertical() => Arrange(true);

    private void Arrange(bool apply)
    {
      if (original == null || rect == null)
        return;
      var padding = original.padding;
      var available = Mathf.Max(1, rect.rect.width - padding.horizontal);
      var spacing = grid != null ? grid.spacing : new Vector2(wrap.spacingX, wrap.spacingY);
      var flow = new SectionFlow(available, spacing.x, spacing.y,
        grid != null && grid.constraint == GridLayoutGroup.Constraint.FixedColumnCount ? grid.constraintCount : 0);
      RectTransform band = null;
      float top = 0;
      void FinishBand(float bottom)
      {
        if (band != null)
        {
          float h = Mathf.Max(0, bottom - top);
          if (Mathf.Abs(band.sizeDelta.y - h) > .01f)
            band.sizeDelta = new Vector2(0, h);
        }
      }
      foreach (var child in children)
      {
        var marker = child.GetComponent<ConstructionSectionHeading>();
        var heading = marker != null;
        var width = heading ? available : grid != null
          ? grid.cellSize.x : Mathf.Max(1, LayoutUtility.GetPreferredWidth(child));
        var height = heading ? marker.Height(available)
          : grid != null ? grid.cellSize.y : Mathf.Max(1, LayoutUtility.GetPreferredHeight(child));
        var (x, y) = flow.Place(width, height, heading);
        if (apply)
        {
          if (heading)
          {
            FinishBand(y - spacing.y);
            band = marker.ColorArea;
            top = y + height;
          }
          child.anchorMin = new Vector2(0, 1);
          child.anchorMax = new Vector2(0, 1);
          child.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
          child.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
          child.anchoredPosition = new Vector2(padding.left + x + width * child.pivot.x,
            -padding.top - y - height * (1 - child.pivot.y));
        }
      }
      if (apply)
        FinishBand(flow.Height);
      contentHeight = padding.vertical + flow.Height;
    }
  }
}




