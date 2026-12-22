using System;
using System.IO;
using System.Text;
using Game.Systems.UIUX;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Systems.ConstructionSections
{
  internal static class TabRenderAudit
  {
    private static bool? enabled;
    private static readonly TabRenderBudget budget = new();
    private static string Hex(string value) => Palette.Hex(value) ?? "-";

    // Main thread only. No text content, custom aliases, object names or mod paths.
    internal static void Record(WTabButton button, string id, bool selected, string fill, string requestedText, string effectiveText)
    {
      if (enabled == false || button == null || (fill == null && requestedText == null))
        return;
      try
      {
        enabled ??= File.Exists(System.IO.Path.Combine(KL.Utils.Persist.PersistentPath("Mods"), "ConstructionSections", "TabRenderAudit.enabled"));
        if (enabled != true)
          return;
        int index = budget.Take(id, selected, fill, requestedText, effectiveText);
        if (index == 0)
          return;
        var report = new StringBuilder("[ConstructionSections] Tab render #").Append(index)
          .Append(selected ? " selected" : " idle").Append(" fill=").Append(Hex(fill))
          .Append(" ink=").Append(Hex(requestedText)).Append(" resolved=").Append(Hex(effectiveText))
          .Append(" path:type=graphic*renderer");
        int left = 48;
        void Visit(Transform node, string path, int depth)
        {
          if (--left < 0 || depth > 7 || report.Length > 680)
          {
            left = -1;
            return;
          }
          var graphic = node.GetComponent<Graphic>();
          if (graphic != null)
          {
            string kind = graphic == button.Text ? "label" :
              graphic.GetComponent<TabSurfaceLease>() != null ? "surface" :
              button.Button != null && graphic == button.Button.targetGraphic ? "target" :
              graphic is Image ? "image" : "other";
            report.Append(" ").Append(path).Append(":").Append(kind)
              .Append(graphic.isActiveAndEnabled ? "=" : "(off)=")
              .Append(Paint.Hex(graphic.color)).Append("*").Append(Paint.Hex(graphic.canvasRenderer.GetColor()));
          }
          for (int i = 0; i < node.childCount && left >= 0; i++)
            Visit(node.GetChild(i), path + "." + i, depth + 1);
        }
        Visit(button.Rect, "r", 0);
        if (left < 0)
          report.Append(" ...");
        ProcessHookLifecycle.SafeInfo(report.ToString());
      }
      catch (Exception error)
      {
        enabled = false;
        ProcessHookLifecycle.Failure("Tab render audit stopped", error);
      }
    }
  }
}
