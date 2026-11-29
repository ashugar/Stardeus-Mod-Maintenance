using System;
using System.Collections.Generic;
using Game.Systems.UIUX;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Systems.StarWarsOverhaul
{
  [DisallowMultipleComponent]
  public sealed class FactionSectionHeading : MonoBehaviour
  {
  }

  // Implements the interfaces directly because Unity allows only one
  // LayoutGroup subclass on an object. The disabled native layout is retained.
  public sealed class FactionSectionLayout : MonoBehaviour, ILayoutGroup, ILayoutElement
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
      var x = 0f;
      var y = (float)padding.top;
      var rowHeight = 0f;
      var column = 0;
      foreach (var child in children)
      {
        var heading = child.GetComponent<FactionSectionHeading>() != null;
        var width = heading ? available : grid != null
          ? grid.cellSize.x : Mathf.Max(1, LayoutUtility.GetPreferredWidth(child));
        var height = heading ? Mathf.Max(26, LayoutUtility.GetPreferredHeight(child))
          : grid != null ? grid.cellSize.y : Mathf.Max(1, LayoutUtility.GetPreferredHeight(child));
        var reachedColumnLimit = grid != null
          && grid.constraint == GridLayoutGroup.Constraint.FixedColumnCount
          && column >= grid.constraintCount;
        if (x > 0 && (heading || reachedColumnLimit || x + width > available + .01f))
        {
          x = 0;
          y += rowHeight + spacing.y;
          rowHeight = 0;
          column = 0;
        }
        if (apply)
        {
          child.anchorMin = new Vector2(0, 1);
          child.anchorMax = new Vector2(0, 1);
          child.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
          child.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
          child.anchoredPosition = new Vector2(padding.left + x + width * child.pivot.x,
            -y - height * (1-child.pivot.y));
        }
        rowHeight = Mathf.Max(rowHeight, height);
        x += width + spacing.x;
        column++;
        if (heading)
        {
          x = 0;
          y += rowHeight + spacing.y;
          rowHeight = 0;
          column = 0;
        }
      }
      contentHeight = y + rowHeight + padding.bottom;
    }
  }
}