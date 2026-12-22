using System;
using Game.Systems.UIUX;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Systems.ConstructionSections
{
  internal static class NativeTheme
  {
    private static UIThemeButton ButtonStyle(string id) => The.UITheme?.GetButton(id, "ConstructionSections");
    private static UIThemeScrollbar Bar => The.UITheme?.GetScrollbar("Default", "ConstructionSections");
    internal static Color Panel => The.UITheme?.GetColor("PanelContent", "ConstructionSections") ?? new Color(.17f, .14f, .32f);
    internal static Color ControlText => ButtonStyle("Panel")?.Text?.Color ?? Color.white;
    internal static Color HeadingText => ButtonStyle("Content")?.Text?.Color ?? ControlText;
    internal static Color Track => Bar?.ImageScroll?.Color ?? new Color(0, 0, 0, .5f);
    internal static Color Handle => Bar?.ImageHandle?.Color ?? Color.white;
    private static Color Face(string id)
    {
      var b = ButtonStyle(id);
      return (b?.Image?.Color ?? Color.white) * (b?.Selectable?.Normal ?? Panel);
    }
    internal static Color Heading => Face("Content");
    internal static Color Basis(bool tab, bool selected)
    {
      var c = Face(tab ? (selected ? "Tab_Active" : "Tab") : "Panel");
      return Color.Lerp(Panel, c, c.a);
    }
    internal static string Default(string field) => field switch
    {
      "Heading" or "Pinned" => Paint.Hex(Heading),
      "Text" or "Count" => Paint.Hex(HeadingText),
      "Track" => Paint.Hex(Track),
      "Handle" => Paint.Hex(Handle),
      "Tab" => Paint.Hex(Basis(true, false)),
      "Selected" => Paint.Hex(Basis(true, true)),
      "TabText" => Paint.Hex(ButtonStyle("Tab")?.Text?.Color ?? ControlText),
      "SelectedText" => Paint.Hex(ButtonStyle("Tab_Active")?.Text?.Color ?? ControlText),
      "Name" => Paint.Hex(ControlText),
      _ => null
    };
    internal static string Background(string field, Func<string, string> read, bool pinned) =>
      ThemeMath.Background(field, read, pinned, Paint.Hex(Panel), Paint.Hex(Heading), Paint.Hex(Basis(true, true)),
        Paint.Hex(Basis(false, false)), Paint.Hex(Track), Paint.Hex(Basis(true, false)));

    internal static void PaintHeading(Image image, string requested)
    {
      var button = image.GetComponent<UnityEngine.UI.Button>();
      var style = ButtonStyle("Content");
      if (requested == null && button != null && style?.Selectable != null)
      {
        image.color = style.Image?.Color ?? Color.white;
        style.Selectable.ApplyTo(button, The.UITheme.SelectableFadeTime);
        return;
      }
      if (button != null)
        button.colors = ColorBlock.defaultColorBlock;
      image.color = requested == null ? Heading : Paint.ColorOf(requested);
    }
    internal static void Sample(TMP_Text label)
    {
      var parent = label.transform.parent;
      parent.name = "CS sample";
      var button = parent.GetComponent<Button>();
      if (button != null)
        button.colors = ColorBlock.defaultColorBlock;
      parent.GetComponent<Image>().canvasRenderer.SetColor(Color.white);
    }
    internal static void Control(TMP_Text label)
    {
      var parent = label.transform.parent;
      if (parent.name != "Section control")
        return;
      var style = ButtonStyle("Panel");
      var button = parent.GetComponent<Button>();
      parent.GetComponent<Image>().color = button == null ? Face("Panel") : style?.Image?.Color ?? Color.white;
      if (button != null)
        style?.Selectable?.ApplyTo(button, The.UITheme.SelectableFadeTime);
      label.color = ControlText;
    }
    internal static void Scroll(Scrollbar scrollbar, bool custom)
    {
      if (custom)
        scrollbar.colors = ColorBlock.defaultColorBlock;
      else
        Bar?.Selectable?.ApplyTo(scrollbar, The.UITheme.SelectableFadeTime);
    }
  }
}

