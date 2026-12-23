using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Systems.ConstructionSections
{
  // The native Image remains the button target. This graphic owns no texture
  // or material and is destroyed with the heading rather than pooled by Core.
  internal sealed class HeaderArtwork : RawImage
  {
    private float textEnd;
    internal static HeaderArtwork Create(TMP_Text label, Texture2D asset)
    {
      var area = SectionControls.Create(label.transform.parent, "CS heading art");
      area.anchorMin = Vector2.zero;
      area.anchorMax = Vector2.one;
      area.offsetMin = area.offsetMax = Vector2.zero;
      area.SetAsFirstSibling();
      var image = area.gameObject.AddComponent<HeaderArtwork>();
      image.raycastTarget = false;
      image.texture = asset;
      return image;
    }

    internal void PaintLabel(TMP_Text label, Color surface, bool hidden)
    {
      enabled = !hidden && surface.a > 0;
      if (!enabled)
        return;
      float end = label.rectTransform.offsetMin.x + Mathf.Ceil(label.GetPreferredValues(label.text).x);
      if (textEnd != end)
      {
        textEnd = end;
        SetVerticesDirty();
      }
      var tint = Color.Lerp(Color.white, surface, .22f);
      tint.a = .62f * Mathf.Clamp01(surface.a);
      color = tint;
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
      mesh.Clear();
      if (texture == null || textEnd <= 0)
        return;
      var box = rectTransform.rect;
      var fit = HeaderArtLayout.Fit(box.width, box.height, textEnd, texture.width, texture.height);
      if (fit.width <= 0)
        return;
      float bottom = box.center.y - fit.height / 2;
      float left = box.xMax - fit.width;
      float fade = Mathf.Min(.35f * fit.width, 72);
      void Edge(float offset, float u)
      {
        float x = left + offset;
        Color ink = color;
        ink.a *= Mathf.Min(1, offset / fade);
        int i = mesh.currentVertCount;
        mesh.AddVert(new Vector3(x, bottom, 0), ink, new Vector2(u, 0));
        mesh.AddVert(new Vector3(x, bottom + fit.height, 0), ink, new Vector2(u, 1));
        if (i == 0)
          return;
        mesh.AddTriangle(i - 2, i - 1, i);
        mesh.AddTriangle(i, i - 1, i + 1);
      }

      float tiles = fit.width / fit.tileWidth;
      Edge(0, HeaderArtLayout.U(tiles));
      // Split at each reflection and once where the leading fade ends.
      float previous = 0;
      for (int i = Mathf.CeilToInt(tiles) - 1; i >= 0; i--)
      {
        float offset = fit.width - i * fit.tileWidth;
        if (previous < fade && fade < offset)
          Edge(fade, HeaderArtLayout.U((fit.width - fade) / fit.tileWidth));
        Edge(offset, HeaderArtLayout.U(i));
        previous = offset;
      }
    }
  }
}
