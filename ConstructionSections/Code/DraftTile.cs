using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Systems.ConstructionSections
{
  public sealed partial class BuildMenuSectionsSys
  {
    private sealed partial class SectionPanel
    {
      // Plain graphics only. Core's pooled widgets bind construction callbacks.
      private TileView MakeDraftTile(RectTransform root, DraftProjection.Item item)
      {
        var rect = prefab == null ? null : prefab.transform as RectTransform;
        var width = rect == null ? 0 : LayoutUtility.GetPreferredWidth(rect);
        var height = rect == null ? 0 : LayoutUtility.GetPreferredHeight(rect);
        var metrics = root.gameObject.AddComponent<LayoutElement>();
        metrics.preferredWidth = width >= 48 ? width : 102;
        metrics.preferredHeight = height >= 40 ? height : 72;
        var face = root.gameObject.AddComponent<Image>();
        face.raycastTarget = false;
        face.color = NativeTheme.Heading;

        var icon = Paint.Layer(root, "Preview icon");
        icon.rectTransform.anchorMin = new Vector2(0, .30f);
        icon.rectTransform.offsetMin = new Vector2(3, 0);
        icon.rectTransform.offsetMax = new Vector2(-3, -2);
        icon.sprite = item.Def.PreviewSprite;
        icon.preserveAspect = true;
        icon.enabled = icon.sprite != null;

        TMP_Text Text(RectTransform parent, string caption)
        {
          var body = SectionControls.Create(parent, "Preview text");
          body.anchorMin = Vector2.zero;
          body.anchorMax = Vector2.one;
          body.offsetMin = new Vector2(2, 0);
          body.offsetMax = new Vector2(-2, 0);
          var label = body.gameObject.AddComponent<TextMeshProUGUI>();
          label.font = style.font;
          label.fontStyle = style.fontStyle;
          label.fontSize = Mathf.Clamp(style.fontSize * .6f, 10, 14);
          label.alignment = TextAlignmentOptions.Center;
          label.color = NativeTheme.ControlText;
          label.richText = false;
          label.raycastTarget = false;
          label.textWrappingMode = TextWrappingModes.Normal;
          label.overflowMode = TextOverflowModes.Ellipsis;
          label.text = caption;
          return label;
        }

        var name = Text(root, item.Def.NameT ?? item.Def.Id);
        name.rectTransform.anchorMax = new Vector2(1, .30f);
        if (item.Variants > 1)
        {
          var badge = Paint.Layer(root, "Preview variants");
          badge.color = NativeTheme.Panel;
          var corner = badge.rectTransform;
          corner.anchorMin = corner.anchorMax = corner.pivot = Vector2.one;
          corner.anchoredPosition = new Vector2(-2, -2);
          corner.sizeDelta = new Vector2(36, 18);
          Text(corner, "×" + item.Variants);
        }
        return new TileView { Rect = root, Label = name, Id = item.Id };
      }
    }
  }
}
