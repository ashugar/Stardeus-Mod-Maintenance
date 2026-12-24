using System;
using System.Collections.Generic;
using System.Linq;
using Game.Systems.UIUX;
using Game.Utils;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace Game.Systems.ConstructionSections
{
  // PoolDeactivate disables the button before Core clears spawnedTabs. Return
  // its geometry then, even if Rebuild never calls Show on an inactive menu.
  [DisallowMultipleComponent]
  internal sealed class TabGeometry : MonoBehaviour
  {
    private RectTransform rect;
    private Vector2 min, max, size, position;
    private object token;
    private Vector3 scale;
    private Button blocked;
    private bool interactable;
    private TMPro.TMP_Text caption;
    private string original, applied;
    private RawImage emblem;
    private TMPro.TMP_Text iconLabel;
    private Vector4 baseMargin, shiftedMargin;

    private TMPro.HorizontalAlignmentOptions originalAlignment;
    private TMPro.VerticalAlignmentOptions originalVertical;
    private bool stackedIcon;
    internal void Decorate(TMPro.TMP_Text label, Texture2D texture, bool stacked)
    {
      if (texture == null || label == null)
      {
        ClearIcon();
        return;
      }
      if (iconLabel != label || emblem == null)
      {
        ClearIcon();
        iconLabel = label;
        baseMargin = label.margin;
        originalAlignment = label.horizontalAlignment;
        originalVertical = label.verticalAlignment;
        label.horizontalAlignment = TMPro.HorizontalAlignmentOptions.Center;

        var layer = new GameObject("CS tab icon", typeof(RectTransform), typeof(LayoutElement), typeof(RawImage));
        layer.layer = label.gameObject.layer;
        layer.GetComponent<LayoutElement>().ignoreLayout = true;
        emblem = layer.GetComponent<RawImage>();
        emblem.raycastTarget = false;
        // The selected tab can move its nested label. Anchor to the background instead.
        emblem.rectTransform.SetParent(rect, false);
      }
      // Balanced margins translate the caption without changing its measured size.
      float shift = stacked ? TabPaint.StackBand / 2 : TabPaint.IconSpace / 2;
      shiftedMargin = baseMargin + (stacked ? new Vector4(0, shift, 0, -shift) : new Vector4(shift, 0, -shift, 0));
      label.margin = shiftedMargin;
      if (stacked)
        label.verticalAlignment = TMPro.VerticalAlignmentOptions.Middle;
      else if (stackedIcon && label.verticalAlignment == TMPro.VerticalAlignmentOptions.Middle)
        label.verticalAlignment = originalVertical;
      stackedIcon = stacked;
      emblem.rectTransform.anchorMin = emblem.rectTransform.anchorMax =
        stacked ? new Vector2(.5f, 1) : new Vector2(0, .5f);
      emblem.texture = texture;
      var dims = new Vector2(texture.width, texture.height);
      emblem.rectTransform.sizeDelta = dims * ((stacked ? TabPaint.StackSize : TabPaint.IconSize) / Mathf.Max(dims.x, dims.y));
      emblem.rectTransform.anchoredPosition = stacked
        ? new Vector2(0, -TabPaint.StackBand / 2) : new Vector2(TabPaint.IconCenter, 0);
    }

    private void ClearIcon()
    {
      if (iconLabel != null && iconLabel.margin == shiftedMargin)
        iconLabel.margin = baseMargin;
      if (iconLabel != null && iconLabel.horizontalAlignment == TMPro.HorizontalAlignmentOptions.Center)
        iconLabel.horizontalAlignment = originalAlignment;
      if (stackedIcon && iconLabel != null && iconLabel.verticalAlignment == TMPro.VerticalAlignmentOptions.Middle)
        iconLabel.verticalAlignment = originalVertical;
      stackedIcon = false;
      iconLabel = null;
      if (emblem != null)
      {
        emblem.texture = null;
        // Unity forbids reparenting while the pooled button is deactivating.
        // Hide the graphic even if the button is reused before deferred destruction.
        emblem.enabled = false;
        UnityEngine.Object.Destroy(emblem.gameObject);
        emblem = null;
      }
    }
    internal void Display(TMPro.TMP_Text label, string title, bool hidden)
    {
      rect.localScale = hidden ? Vector3.zero : scale;
      if (hidden)
      {
        blocked = rect.GetComponent<Button>();
        if (blocked != null)
        {
          interactable = blocked.interactable;
          blocked.interactable = false;
        }
      }
      if (title == null || label == null)
        return;
      caption = label;
      original = label.text;
      applied = title;
      label.text = title;
    }

    internal void RememberGeometry(RectTransform target, object owner)
    {
      if (token == owner)
        return;
      Restore(token);
      rect = target;
      scale = rect.localScale;
      min = rect.anchorMin;
      max = rect.anchorMax;
      size = rect.sizeDelta;
      position = rect.anchoredPosition;
      token = owner;
    }

    internal void Restore(object owner)
    {
      if (token == null || token != owner)
        return;
      token = null;
      ClearIcon();
      if (rect == null)
        return;
      if (caption != null && caption.text == applied)
        caption.text = original;
      caption = null;
      if (blocked != null && !blocked.interactable)
        blocked.interactable = interactable;
      blocked = null;
      rect.localScale = scale;
      rect.anchorMin = min;
      rect.anchorMax = max;
      rect.sizeDelta = size;
      rect.anchoredPosition = position;
      rect = null;
    }

    private void OnDisable() => Restore(token);
  }

  internal sealed partial class TabPager : MonoBehaviour, IScrollHandler, ILayoutElement
  {
    private sealed class Slot
    {
      internal TintLease Tint;
      internal TabSurface Surface;
      internal TabEditOverlay Overlay;
      internal string Id;
      internal WTabButton Button;
      internal TabGeometry Geometry;
      internal Texture2D Icon;

      internal bool ShowIcon, AuthorStacked, Stacked;
    }

    private const float BarHeight = 14;
    private BuildMenuWidget menu;
    private Dictionary<string, WTabButton> buttons;
    private RectTransform row;
    private readonly Lane upper = new(), lower = new();
    private LayoutGroup native;
    private RectMask2D clip;
    private Slot[] slots;
    private bool restorePosition;
    private int settle;
    private float measured, measuredRow, height, measuredSpace;
    private ScrollRect scroll;

    // The sum stays stable when the taller strip shrinks the viewport.
    private float TabSpace()
    {
      if (scroll == null)
        return 0;
      var view = scroll.viewport != null ? scroll.viewport : (RectTransform)scroll.transform;
      float scale = Mathf.Abs(row.lossyScale.y);
      return scale > 0 ? row.rect.height + view.rect.height * Mathf.Abs(view.lossyScale.y) / scale : 0;
    }
    private string selected;
    private Lifetime lifetime;
    private bool warned;
    private object lease;

    // Report only the occupied rows and scrollbars. Core owns the window and its width.
    public float minWidth => -1;
    public float maxWidth => float.PositiveInfinity;
    public float preferredWidth => -1;
    public float flexibleWidth => -1;
    public float minHeight => lease == null ? -1 : height;
    public float maxHeight => float.PositiveInfinity;
    public float preferredHeight => minHeight;
    public float flexibleHeight => -1;
    public int layoutPriority => lease == null ? -1 : 100;
    public void CalculateLayoutInputHorizontal()
    {
    }
    public void CalculateLayoutInputVertical()
    {
    }

    internal void Bind(BuildMenuWidget widget, Dictionary<string, WTabButton> current, Lifetime parent, Game.Data.GameState state, bool filtering, bool opening, string requested)
    {
      if (ReferenceEquals(parent, lifetime) && menu == widget && slots != null)
      {
        if (editOwner != null && !filtering && menu.CurrentTab == selected && !reportedReload)
        {
          reportedReload = true;
          ProcessHookLifecycle.SafeInfo("[ConstructionSections] Same-tab content refresh observed during tab editing.");
        }
        filtered = filtering;
        resume = null;
        resumeFraction = null;
        return;
      }
      Release();
      row = (RectTransform)transform;
      menu = widget;
      buttons = current;
      lifetime = parent;
      themeSource = The.SysSig;
      themeSource?.UIThemeReloaded.AddListener(RefreshTheme);
      parent.OnDispose(() => { if (this != null && ReferenceEquals(parent, lifetime)) Release(); });
      slots = buttons.Where(p => p.Value != null && p.Value.Rect.parent == row && p.Value.gameObject.activeSelf)
        .OrderBy(p => p.Value.Rect.GetSiblingIndex())
        .Select(p => new Slot { Id = p.Key, Button = p.Value }).ToArray();
      foreach (var slot in slots)
        slot.Icon = BuildMenuSectionsSys.TabIcon(state, slot.Id, slot.Button, out slot.AuthorStacked);
      if (slots.Any(s => s.Icon != null))
        scroll = BuildMenuSectionsSys.TabScroll(widget);
      tintOwner = new object();
      themes = SectionApi.Tabs(state).ToDictionary(t => t.Key, t => t.Colors);
      InitializeManagement(filtering, opening, requested);
      selected = null;
      settle = 2;
    }

    private bool Active => slots != null && slots.Length > 0 && menu != null &&
      lifetime != null && !lifetime.IsDisposed && isActiveAndEnabled;

    private bool Owns(Slot s) => s.Button != null && s.Button.Rect.parent == row &&
      s.Button.gameObject.activeSelf && !s.Button.IsDisposed &&
      buttons.TryGetValue(s.Id, out var current) && current == s.Button;


    private sealed class Lane
    {
      internal RectTransform Track, Backdrop, Recovery;
      internal Scrollbar Bar;
      internal readonly RowMotion Motion = new();
      internal Slot[] Items = Array.Empty<Slot>();
      internal float Top, Bottom, Height;
      internal bool Stacked;
      internal float Occupied(TabStrip strip) =>
        Items.Length == 0 ? 0 : Height + (strip.Limit > 0 ? BarHeight : 0);
      internal bool Owns(Transform child) => child == Track || child == Backdrop;
      internal void Hide()
      {
        if (Track != null)
          Track.gameObject.SetActive(false);
        if (Backdrop != null)
          Backdrop.gameObject.SetActive(false);
        if (Recovery != null)
          Recovery.gameObject.SetActive(false);
        Recovery = null;
        Items = Array.Empty<Slot>();
        Motion.Reset(Motion.Fraction);
      }
      internal void Dispose()
      {
        Hide();
        SectionControls.Destroy(Track);
        SectionControls.Destroy(Backdrop);
        Track = Backdrop = null;
        Bar = null;
        Motion.Reset(0);
      }
    }

    private void Restore()
    {
      measured = -1;
      upper.Hide();
      lower.Hide();
      if (lease == null)
        return;
      foreach (var slot in allSlots ?? slots)
      {
        slot.Overlay?.Clear();
        if (slot.Geometry != null)
          slot.Geometry.Restore(lease);
      }
      lease = null;
      if (clip != null)
        clip.enabled = false;
      if (native != null)
        native.enabled = true;
      native = null;
      if (row != null)
        LayoutRebuilder.MarkLayoutForRebuild(row);
    }

    private SysSig themeSource;
    private void RefreshTheme()
    {
      settle = 2;
      if (helpLabel != null)
        NativeTheme.Control(helpLabel);
    }
    internal void Release()
    {
      DropSearchHelp();
      Restore();
      if (themeSource != null)
        themeSource.UIThemeReloaded.RemoveListener(RefreshTheme);
      themeSource = null;
      ClearTints();
      themes = null;
      preview = null;
      previewOwner = null;
      tintOwner = null;
      ClearManagement();
      scroll = null;
      slots = null;
      menu = null;
      buttons = null;
      lifetime = null;
      upper.Dispose();
      lower.Dispose();
    }
    private void OnDisable()
    {
      if (editOwner == null)
        RememberView();
      ClearTints();
      Restore();
      settle = 2;
    }
    private void Fail(Exception ex)
    {
      Release();
      if (warned)
        return;
      warned = true;
      ProcessHookLifecycle.Failure("Native tab row fallback", ex);
    }
    private void LateUpdate()
    {
      if (!Active)
        return;
      try
      {
        PositionSearchHelp();
        if (ResumeView())
          return;
        float width = Mathf.Min(menu.Rect.rect.width, row.rect.width);
        if (width < 1)
          return;
        // Retry a missing viewport during the existing active layout passes only.
        if (settle > 0 && scroll == null && slots.Any(s => s.Icon != null))
          scroll = BuildMenuSectionsSys.TabScroll(menu);
        if (settle > 0 || Mathf.Abs(TabSpace() - measuredSpace) > .5f ||
            Mathf.Abs(width - measured) > .5f || Mathf.Abs(row.rect.width - measuredRow) > .5f || selected != menu.CurrentTab)
        {
          if (settle > 0)
            settle--;
          Measure(width);
          PaintTabs();
        }
        else
        {
          Animate(upper);
          Animate(lower);
        }
      }
      catch (Exception ex) { Fail(ex); }
    }

    private void Measure(float width)
    {
      var layout = native != null ? native : row.GetComponent<LayoutGroup>();
      if (!(layout is WrapLayoutGroup || layout is HorizontalLayoutGroup) || (lease == null && !layout.enabled))
        throw new InvalidOperationException("Unsupported tab layout");
      float gap = layout is WrapLayoutGroup wrap ? wrap.spacingX : ((HorizontalLayoutGroup)layout).spacing;
      float view = width - layout.padding.horizontal;
      // A transient zero-width layout must never uncover native click targets.
      if (view < 1)
      {
        if (editOwner == null)
          Restore();
        return;
      }
      if (!allSlots.All(Owns))
      {
        Release();
        return;
      }
      measuredRow = row.rect.width;
      selected = menu.CurrentTab;
      var settings = display ?? Preferences;
      int pins = settings == null ? 0 : slots.Count(s => settings.Pinned(s.Id));
      upper.Items = slots.Take(pins).ToArray();
      lower.Items = slots.Skip(pins).ToArray();
      measuredSpace = TabSpace();
      bool allowStack = measuredSpace > 0;
      bool decorated = false;
      TabStrip Plan(Lane lane, bool recover)
      {
        lane.Height = 24;
        lane.Stacked = false;
        var widths = new float[lane.Items.Length + (recover ? 1 : 0)];
        if (recover)
        {
          lane.Recovery = (RectTransform)recovery.transform.parent;
          widths[lane.Items.Length] = Mathf.Max(84, recovery.GetPreferredValues(recovery.text).x + 20);
        }
        for (int i = 0; i < lane.Items.Length; i++)
        {
          var s = lane.Items[i];
          var text = s.Button.Text;
          var alias = settings?.Alias(s.Id);
          var label = alias ?? text.text;
          var captionWidth = text.GetPreferredValues(label).x;
          var plain = Mathf.Ceil(Mathf.Max(alias == null ? LayoutUtility.GetPreferredWidth(s.Button.Rect) : 0,
            captionWidth + 2 * TabPaint.IconInset));
          (widths[i], s.ShowIcon, s.Stacked) = TabPaint.PlanIcon(view, plain, captionWidth,
            s.Icon != null, s.AuthorStacked, settings?.IconMode ?? TabIconMode.Automatic, allowStack);
          decorated |= s.ShowIcon;
          lane.Stacked |= s.Stacked;
          lane.Height = Mathf.Max(lane.Height, Mathf.Ceil(LayoutUtility.GetPreferredHeight(s.Button.Rect)));
        }
        if (lane.Stacked)
          lane.Height += TabPaint.StackBand;
        return new TabStrip(widths, view, gap);
      }
      var first = Plan(upper, recovery != null && lower.Items.Length == 0);
      var second = Plan(lower, recovery != null && lower.Items.Length > 0);
      float rows = layout.padding.vertical + upper.Occupied(first) + lower.Occupied(second) +
        (pins > 0 && lower.Items.Length > 0 ? 3 : 0);
      if ((upper.Stacked || lower.Stacked) && !TabPaint.FitsRows(measuredSpace, rows))
      {
        // Compact widths can change overflow and therefore scrollbar height.
        allowStack = decorated = false;
        first = Plan(upper, recovery != null && lower.Items.Length == 0);
        second = Plan(lower, recovery != null && lower.Items.Length > 0);
      }
      // Return geometry to Core when ordinary tabs fit. Pinned rows and
      // editor previews still need our layout even when neither row scrolls.
      if (pins == 0 && second.Limit == 0 && !decorated && !managed && editOwner == null)
      {
        Restore();
        measured = width;
        return;
      }
      if (lease == null)
      {
        foreach (Transform child in row)
          if (!upper.Owns(child) && !lower.Owns(child) && child != upper.Recovery && child != lower.Recovery &&
             child.gameObject.activeSelf && !allSlots.Any(s => s.Button.Rect == child))
            throw new InvalidOperationException("Unrecognized active tab child");
        if (clip == null)
        {
          if (row.GetComponent<RectMask2D>() != null)
            throw new InvalidOperationException("Foreign tab mask");
          clip = row.gameObject.AddComponent<RectMask2D>();
        }
        lease = new object();
        native = layout;
        foreach (var s in allSlots)
        {
          var rect = s.Button.Rect;
          s.Geometry = rect.GetComponent<TabGeometry>() ?? rect.gameObject.AddComponent<TabGeometry>();
          s.Geometry.RememberGeometry(rect, lease);
          s.Geometry.Display(s.Button.Text, settings?.Alias(s.Id), settings?.Hidden(s.Id) == true);
        }
        native.enabled = false;
        clip.enabled = true;
      }
      measured = width;
      clip.padding = new Vector4(layout.padding.left, 0, layout.padding.right + Mathf.Max(0, measuredRow - width), 0);
      var reveal = editOwner != null ? editFocus : restorePosition || (resumeFraction.HasValue && selected == history?.Id) ? null : selected;
      float y = layout.padding.top;
      if (upper.Items.Length != 0)
        y = Arrange(upper, first, y, upper.Height, reveal);
      if (lower.Items.Length != 0)
        y = Arrange(lower, second, y + (pins > 0 ? 3 : 0), lower.Height, reveal);
      height = y + layout.padding.bottom;
      if (settle == 0)
      {
        resumeFraction = null;
        restorePosition = false;
      }
      LayoutRebuilder.MarkLayoutForRebuild(row);
    }

    private float Arrange(Lane lane, TabStrip strip, float top, float size, string reveal)
    {
      if (lane.Track == null)
        CreateTrack(lane);
      lane.Top = top;
      lane.Bottom = top + size + (strip.Limit > 0 ? BarHeight : 0);
      lane.Motion.Measure(strip, Array.FindIndex(lane.Items, s => s.Id == reveal));
      for (int i = 0; i < lane.Items.Length; i++)
      {
        var s = lane.Items[i];
        var rect = s.Button.Rect;
        rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
        rect.sizeDelta = new Vector2(strip.Widths[i], size);
        s.Geometry.Decorate(s.Button.Text, s.ShowIcon ? s.Icon : null, s.Stacked);
        if (editOwner != null)
        {
          var owner = editOwner;
          (s.Overlay ??= new TabEditOverlay()).Show(rect, s.Id == editFocus, () =>
          {
            if (!Active || !ReferenceEquals(owner, editOwner) || !Owns(s))
              return;
            var content = menu.CurrentTab;
            choose?.Invoke(s.Id);
            if (!reportedReload && (!Active || !ReferenceEquals(owner, editOwner) || menu.CurrentTab != content))
            {
              reportedReload = true;
              ProcessHookLifecycle.SafeWarn("[ConstructionSections] Tab editing selection lost its content or layout binding.");
            }
          });
        }
      }
      if (lane.Recovery != null)
      {
        var cell = lane.Recovery;
        cell.gameObject.SetActive(true);
        cell.pivot = cell.anchorMin = cell.anchorMax = new Vector2(0, 1);
        cell.sizeDelta = new Vector2(strip.Widths[lane.Items.Length], size);
        NativeTheme.Control(recovery);
      }
      lane.Backdrop.SetAsFirstSibling();
      lane.Backdrop.anchoredPosition = new Vector2(native.padding.left, -top);
      lane.Backdrop.sizeDelta = new Vector2(strip.View, size);
      lane.Backdrop.gameObject.SetActive(true);
      lane.Track.anchoredPosition = new Vector2(native.padding.left, -top - size);
      lane.Track.sizeDelta = new Vector2(strip.View, BarHeight);
      // Each row scrolls independently. A zero limit means every tab fits.
      lane.Track.gameObject.SetActive(strip.Limit > 0);
      lane.Bar.size = strip.Thumb;
      Position(lane);
      return lane.Bottom;
    }

    private void CreateTrack(Lane lane)
    {
      var back = lane.Backdrop = SectionControls.Create(row, "Construction tab background");
      back.pivot = back.anchorMin = back.anchorMax = new Vector2(0, 1);
      back.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
      back.gameObject.AddComponent<Image>().color = NativeTheme.Panel;
      var track = lane.Track = SectionControls.Create(row, "Construction tab scrollbar");
      track.pivot = track.anchorMin = track.anchorMax = new Vector2(0, 1);
      track.gameObject.AddComponent<Image>().color = NativeTheme.Track;
      var area = SectionControls.Create(track, "Sliding area");
      area.anchorMin = Vector2.zero;
      area.anchorMax = Vector2.one;
      area.offsetMin = new Vector2(2, 2);
      area.offsetMax = new Vector2(-2, -2);
      var handle = SectionControls.Create(area, "Handle");
      handle.sizeDelta = Vector2.zero;
      var image = handle.gameObject.AddComponent<Image>();
      image.color = NativeTheme.Handle;
      lane.Bar = track.gameObject.AddComponent<Scrollbar>();
      lane.Bar.direction = Scrollbar.Direction.LeftToRight;
      lane.Bar.numberOfSteps = 0;
      lane.Bar.targetGraphic = image;
      lane.Bar.handleRect = handle;
      lane.Bar.onValueChanged.AddListener(value =>
      {
        if (!Active || lane.Motion.Strip == null)
          return;
        try
        {
          lane.Motion.Drag(value);
          Position(lane);
        }
        catch (Exception ex) { Fail(ex); }
      });
    }

    public void OnScroll(PointerEventData data)
    {
      if (!Active || data.used)
        return;
      if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(row, data.position, data.enterEventCamera, out var point))
        return;
      float y = row.rect.yMax - point.y;
      var lane = upper.Items.Length > 0 && y >= upper.Top && y <= upper.Bottom ? upper : lower;
      if (y < lane.Top || y > lane.Bottom || lane.Motion.Strip == null || lane.Motion.Strip.Limit <= 0 || data.scrollDelta.y == 0)
        return;
      lane.Motion.Wheel(data.scrollDelta.y);
      data.Use();
    }
    private void Animate(Lane lane)
    {
      if (lane.Motion.Strip == null || lane.Motion.Target == lane.Motion.Offset)
        return;
      lane.Motion.Advance(1 - Mathf.Exp(-22 * Time.unscaledDeltaTime));
      Position(lane);
    }
    private void Position(Lane lane)
    {
      var strip = lane.Motion.Strip;
      for (int i = 0; i < lane.Items.Length; i++)
      {
        var s = lane.Items[i];
        if (!Owns(s))
          throw new InvalidOperationException("Tab ownership changed");
        var rect = s.Button.Rect;
        rect.anchoredPosition = new Vector2(native.padding.left + strip.Starts[i] - lane.Motion.Offset + rect.pivot.x * rect.sizeDelta.x,
          -lane.Top - (1 - rect.pivot.y) * rect.sizeDelta.y);
      }
      if (lane.Recovery != null)
        lane.Recovery.anchoredPosition = new Vector2(native.padding.left + strip.Starts[lane.Items.Length] - lane.Motion.Offset, -lane.Top);
      lane.Bar.SetValueWithoutNotify(lane.Motion.Fraction);
    }
  }
}
