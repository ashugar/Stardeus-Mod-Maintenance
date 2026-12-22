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
      // Fade just the leading edge. All vertices stay inside the button.
      void Edge(float fraction, float alpha)
      {
        float x = left + fraction * fit.width;
        float u = Mathf.Lerp(fit.startU, 1, fraction);
        Color ink = color;
        ink.a *= alpha;
        mesh.AddVert(new Vector3(x, bottom, 0), ink, new Vector2(u, 0));
        mesh.AddVert(new Vector3(x, bottom + fit.height, 0), ink, new Vector2(u, 1));
      }
      Edge(0, 0);
      Edge(Mathf.Min(.35f, 72 / fit.width), 1);
      Edge(1, 1);
      mesh.AddTriangle(0, 1, 2);
      mesh.AddTriangle(2, 1, 3);
      mesh.AddTriangle(2, 3, 4);
      mesh.AddTriangle(4, 3, 5);
    }
  }
}
