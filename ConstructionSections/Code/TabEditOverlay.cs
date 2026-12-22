using System;
using Game.Systems.UIUX;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Systems.ConstructionSections
{
  // A temporary child button receives pointer and submit events. Wheel events
  // still bubble to the pager. The native listener list never changes.
  internal sealed class TabEditOverlay
  {
    private RectTransform target;
    private TabEditLease hit;
    private Action choose;
    private readonly Image[] lines = new Image[8];

    internal void Show(RectTransform tab, bool focused, Action select)
    {
      if (tab == null || !tab.gameObject.activeInHierarchy)
      {
        Clear();
        return;
      }
      if (target != tab || hit == null || !hit.Live)
      {
        Clear();
        var widget = tab.GetComponent<WTabButton>();
        if (widget == null || widget.Button == null)
          throw new InvalidOperationException("Missing native tab button");
        target = tab;
        var layer = Paint.Layer(tab, "CS tab editor");
        layer.color = Color.clear;
        layer.raycastTarget = true;
        hit = layer.gameObject.AddComponent<TabEditLease>();
        try
        {
          hit.Bind(widget.Button, layer, () => choose?.Invoke());
        }
        catch { Clear(); throw; }
      }
      choose = select;
      hit.transform.SetAsLastSibling();
      if (!focused && lines[0] == null)
        return;
      if (lines[0] == null)
      {
        for (int i = 0; i < 8; i++)
        {
          var line = Paint.Layer((RectTransform)hit.transform, "CS focus edge");
          lines[i] = line;
          int side = i % 4;
          float inset = i < 4 ? 0 : 2;
          float depth = inset + (i < 4 ? 2 : 1);
          var rect = line.rectTransform;
          rect.anchorMin = new Vector2(side == 1 ? 1 : 0, side == 3 ? 1 : 0);
          rect.anchorMax = new Vector2(side == 0 ? 0 : 1, side == 2 ? 0 : 1);
          rect.offsetMin = new Vector2(side == 1 ? -depth : inset, side == 3 ? -depth : inset);
          rect.offsetMax = new Vector2(side == 0 ? depth : -inset, side == 2 ? depth : -inset);
        }
      }
      var accent = NativeTheme.Basis(true, true);
      accent.a = 1;
      var edge = Palette.Ratio("FFFFFFFF", Paint.Hex(accent)) > Palette.Ratio("000000FF", Paint.Hex(accent)) ? Color.white : Color.black;
      for (int i = 0; i < lines.Length; i++)
      {
        lines[i].enabled = focused;
        if (focused)
          lines[i].color = i < 4 ? accent : edge;
      }
    }

    internal void Clear()
    {
      choose = null;
      target = null;
      if (hit != null)
        hit.Release();
      hit = null;
      Array.Clear(lines, 0, lines.Length);
    }
  }

  // Core can deactivate a pooled tab before the menu lifetime ends.
  internal sealed class TabEditLease : MonoBehaviour
  {
    private Button native, proxy;
    private bool wasEnabled;
    private Selectable.Transition transition;
    internal bool Live
    {
      get; private set;
    }

    internal void Bind(Button button, Image layer, Action select)
    {
      native = button;
      wasEnabled = native.enabled;
      transition = native.transition;
      Live = true;
      native.transition = Selectable.Transition.None;
      native.enabled = false;
      proxy = gameObject.AddComponent<Button>();
      proxy.targetGraphic = layer;
      proxy.transition = Selectable.Transition.None;
      proxy.onClick.AddListener(() => { if (Live) select(); });
    }

    private void OnDisable() => Release();

    internal void Release()
    {
      if (!Live)
        return;
      Live = false;
      if (native != null)
      {
        if (native.transition == Selectable.Transition.None)
          native.transition = transition;
        if (wasEnabled && !native.enabled)
          native.enabled = true;
      }
      native = null;
      if (proxy != null)
        proxy.enabled = false;
      foreach (var graphic in GetComponentsInChildren<Image>(true))
        graphic.enabled = false;
      Destroy(gameObject);
    }
  }
}
