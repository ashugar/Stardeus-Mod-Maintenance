using Game.Systems.UIUX;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Systems.ConstructionSections
{
  // One owner per pager slot. Core controls the themed button, active overlay,
  // selection shift, and TMP label. The tint only composites below the label.
  internal sealed class TabSurface
  {
    private TabSurfaceLease layer;
    private bool warned;

    internal void Apply(WTabButton button, string rgba, bool selected)
    {
      if (rgba == null || button == null)
      {
        Clear();
        return;
      }
      var root = button.Rect;
      var label = button.Text == null ? null : button.Text.rectTransform;
      var parent = label == null ? null : label.parent as RectTransform;
      if (root == null || parent == null || label == root || !label.IsChildOf(root))
      {
        Clear();
        if (!warned)
        {
          warned = true;
          ProcessHookLifecycle.SafeWarn("[ConstructionSections] Unrecognized tab label hierarchy. Keeping native background.");
        }
        return;
      }
      if (layer == null || layer.Retired || layer.transform.parent != parent)
      {
        Clear();
        var fill = Paint.Layer(parent, "CS tab surface");
        layer = fill.gameObject.AddComponent<TabSurfaceLease>();
        layer.Initialize(fill);
      }
      layer.Show(root, label, parent, Paint.ColorOf(rgba), selected);
    }

    internal void Clear()
    {
      if (layer != null)
        layer.Release();
      layer = null;
    }
  }

  // A tab can be returned to the pool before the enclosing lifetime ends.
  // OnDisable retires this particular image so no old owner can recolor a reuse.
  internal sealed class TabSurfaceLease : MonoBehaviour
  {
    private Image fill;
    private RectTransform root, parent, rect;
    private Vector2 inset;
    private bool retired;

    internal void Initialize(Image image)
    {
      fill = image;
      rect = image.rectTransform;
    }

    internal void Show(RectTransform tab, RectTransform label, RectTransform host, Color color, bool selected)
    {
      if (retired)
        return;
      root = tab;
      parent = host;
      // Preserve a native hover rim and a wider active-state rim.
      inset = Vector2.one * (selected ? 3 : 1);
      int at = rect.GetSiblingIndex(), before = label.GetSiblingIndex();
      int target = TabPaint.BeforeLabel(at, before);
      if (at != target)
        rect.SetSiblingIndex(target);
      fill.color = color;
      RefreshBounds();
    }

    private void LateUpdate()
    {
      if (parent != root && !retired)
        RefreshBounds();
    }

    private void RefreshBounds()
    {
      if (root == null || parent == null || rect == null)
        return;
      Vector2 lo = inset, hi = -inset;
      if (parent != root)
      {
        // Native layout and selected padding can move a nested label container.
        // Anchor in its coordinates without moving the label or its ancestors.
        if (root.localScale.x == 0 || root.localScale.y == 0)
          return;
        Vector2 min = parent.InverseTransformPoint(root.TransformPoint(root.rect.min));
        Vector2 max = parent.InverseTransformPoint(root.TransformPoint(root.rect.max));
        lo += min - parent.rect.min;
        hi += max - parent.rect.max;
      }
      if (rect.offsetMin != lo)
        rect.offsetMin = lo;
      if (rect.offsetMax != hi)
        rect.offsetMax = hi;
    }

    internal bool Retired => retired;
    private void OnDisable() => Release();

    internal void Release()
    {
      if (retired)
        return;
      retired = true;
      if (fill != null)
        fill.enabled = false;
      root = parent = null;
      Destroy(gameObject);
    }
  }
}

