using System;
using System.Collections.Generic;
using System.Linq;
using Game.Data;
using Game.Utils;
using Game.Systems.UIUX;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Systems.ConstructionSections
{
  internal static class Paint
  {
    internal static ColorDraft Draft() => new ColorDraft(key =>
    {
      try
      {
        return The.Prefs.GetStringAutoHash(key, null);
      }
      catch (Exception) { return null; }
    });
    internal static Color ColorOf(string hex, float cap = 1)
    {
      Color result = new Color32(Palette.Channel(hex, 0), Palette.Channel(hex, 1),
        Palette.Channel(hex, 2), Palette.Channel(hex, 3));
      result.a = Mathf.Min(cap, result.a);
      return result;
    }
    internal static string Hex(Color color)
    {
      Color32 c = color;
      return $"{c.r:X2}{c.g:X2}{c.b:X2}{c.a:X2}";
    }
    internal static Color Ink(string text, string fill, Color original, Color basis, float cap = 1, string mode = "Automatic")
    {
      if (text == null && fill == null)
        return original;
      if (fill != null)
      {
        var tone = ColorOf(fill, cap);
        basis = Color.Lerp(basis, tone, tone.a);
      }
      return ColorOf(Palette.Foreground(text, Hex(original), Hex(basis), mode));
    }

    internal static Image Layer(RectTransform root, string name)
    {
      var rect = SectionControls.Create(root, name);
      rect.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
      rect.anchorMin = Vector2.zero;
      rect.anchorMax = Vector2.one;
      rect.offsetMin = rect.offsetMax = Vector2.zero;
      var image = rect.gameObject.AddComponent<Image>();
      image.raycastTarget = false;
      return image;
    }
  }

  // Reusable decoration. Never change the native sprite, tint, click target or theme.
  [DisallowMultipleComponent]
  internal sealed class TintLease : MonoBehaviour
  {
    private object token;
    private Image fill;
    private readonly Image[] edges = new Image[4];
    private TMP_Text label;
    private Color original, last;
    private bool changed;
    private WTabButton nativeTab;
    private bool activeWhenPainted;
    private void RestoreInk()
    {
      if (changed && label != null && label.color == last &&
        (nativeTab == null || nativeTab.IsOn == activeWhenPainted))
        label.color = original;
      changed = false;
      nativeTab = null;
    }

    internal static TintLease Set(RectTransform root, object owner, TMP_Text text, string background,
      string border, string ink, string mode, bool tab = false, bool selected = false)
    {
      var tint = root.GetComponent<TintLease>();
      if (background == null && border == null && ink == null)
      {
        if (tint != null)
          tint.Release(owner);
        return null;
      }
      if (tint == null)
        tint = root.gameObject.AddComponent<TintLease>();
      tint.Assign(root, owner, text, background, border, ink, mode, tab, selected);
      return tint;
    }

    private void Assign(RectTransform root, object owner, TMP_Text text, string background,
      string border, string ink, string mode, bool tab, bool selected)
    {
      if (token != owner || label != text)
      {
        Release(token);
        token = owner;
        label = text;
      }
      RestoreInk();
      float cap = tab ? 1f : .58f;
      if (background != null)
      {
        if (fill == null)
          fill = Paint.Layer(root, "CS tint");
        fill.rectTransform.SetAsFirstSibling();
        var inset = selected ? 3f : 1f;
        fill.rectTransform.offsetMin = Vector2.one * inset;
        fill.rectTransform.offsetMax = -Vector2.one * inset;
        fill.color = Paint.ColorOf(background, cap);
        fill.gameObject.SetActive(true);
      }
      else if (fill != null)
        fill.gameObject.SetActive(false);
      for (int i = 0; i < 4; i++)
      {
        if (border == null)
        {
          if (edges[i] != null)
            edges[i].gameObject.SetActive(false);
          continue;
        }
        if (edges[i] == null)
        {
          var image = edges[i] = Paint.Layer(root, "CS border");
          var edge = image.rectTransform;
          bool vertical = i < 2;
          float side = i % 2;
          edge.anchorMin = vertical ? new Vector2(side, 0) : new Vector2(0, side);
          edge.anchorMax = vertical ? new Vector2(side, 1) : new Vector2(1, side);
          edge.pivot = vertical ? new Vector2(side, .5f) : new Vector2(.5f, side);
          edge.anchoredPosition = Vector2.zero;
          edge.sizeDelta = vertical ? new Vector2(2, 0) : new Vector2(0, 2);
        }
        edges[i].color = Paint.ColorOf(border);
        edges[i].gameObject.SetActive(true);
      }
      if (label != null && (background != null || ink != null))
      {
        original = label.color;
        nativeTab = tab ? root.GetComponent<WTabButton>() : null;
        activeWhenPainted = selected;
        var basis = NativeTheme.Basis(tab, selected);
        last = Paint.Ink(ink, background, original, basis, cap, mode);
        label.color = last;
        changed = true;
      }
    }
    internal void Release(object owner)
    {
      if (token == null || owner != token)
        return;
      RestoreInk();
      label = null;
      token = null;
      if (fill != null)
        fill.gameObject.SetActive(false);
      foreach (var edge in edges)
      if (edge != null)
        edge.gameObject.SetActive(false);
    }
    private void OnDisable()
    {
      // A parent can temporarily hide the menu. PoolDeactivate disables the
      // button itself. Its lifetime callback also handles an inactive parent.
      if (!gameObject.activeSelf)
        Release(token);
    }
  }

  internal sealed partial class TabPager
  {
    private ColorDraft preview;
    private object previewOwner;
    private Dictionary<string, Dictionary<string, string>> themes;
    private object tintOwner;

    internal void Preview(object owner, ColorDraft draft)
    {
      if (slots == null || (draft == null && owner != previewOwner))
        return;
      previewOwner = draft == null ? null : owner;
      preview = draft;
      PaintTabs();
    }

    private void ClearTints()
    {
      if (slots != null)
        foreach (var slot in slots)
        {
          slot.Surface?.Clear();
          if (slot.Tint != null)
            slot.Tint.Release(tintOwner);
        }
    }

    internal TabPaint Face(ColorDraft colors, string id, bool on)
    {
      Dictionary<string, string> author = null;
      themes?.TryGetValue(id, out author);
      return new TabPaint(colors, id, author, on, NativeTheme.Default);
    }

    private void PaintTabs()
    {
      if (slots == null || themes == null)
        return;
      var colors = preview ?? Paint.Draft();
      foreach (var slot in slots)
      {
        if (!Owns(slot))
          continue;
        var on = slot.Button.IsOn;
        var face = Face(colors, slot.Id, on);
        if (face.Fill != null)
          (slot.Surface ??= new TabSurface()).Apply(slot.Button, face.Fill, on);
        else
          slot.Surface?.Clear();
        var ink = face.Requested != null || face.Fill != null ? face.Ink : null;
        slot.Tint = TintLease.Set(slot.Button.Rect, tintOwner, slot.Button.Text, null, null, ink, "Unrestricted", true, on);
        if (ink != null)
          TabRenderAudit.Record(slot.Button, slot.Id, on, face.Fill, face.Requested, face.Ink);
      }
      PaintLane(upper, colors);
      PaintLane(lower, colors);
    }
    private static void PaintLane(Lane lane, ColorDraft colors)
    {
      var track = lane.Track;
      var scrollbar = lane.Bar;
      var backdrop = lane.Backdrop;
      if (track == null || scrollbar == null)
        return;
      var trackColor = colors.Get(Palette.Global + "Track.");
      var handle = colors.Get(Palette.Global + "Handle.");
      var bg = trackColor == null ? NativeTheme.Track : Paint.ColorOf(trackColor);
      track.GetComponent<Image>().color = bg;
      var thumb = NativeTheme.Handle;
      if (backdrop != null)
        backdrop.GetComponent<Image>().color = NativeTheme.Panel;
      NativeTheme.Scroll(scrollbar, handle != null);
      scrollbar.targetGraphic.color = Paint.Ink(handle, handle == null ? trackColor : Paint.Hex(bg), thumb, NativeTheme.Panel, 1, colors.Mode);
    }
  }
}



