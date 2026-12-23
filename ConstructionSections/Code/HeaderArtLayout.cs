using System;

namespace Game.Systems.ConstructionSections
{
  // Fit a right-aligned decoration into the unused part of the heading.
  // Keep the subject on the right when cropping a panoramic source.
  internal static class HeaderArtLayout
  {
    internal const string HiddenKey = "ConstructionSections.UI.HideHeaderArtwork.v1";
    internal const float Gap = 14;
    // Only count new owner/path pairs. Reusing an icon as art is free.
    internal static bool CanCache(bool artwork, int total, int artCount) =>
      artwork ? artCount < 32 : total - artCount < 128;

    internal static (float width, float height, float tileWidth) Fit(
      float width, float height, float textEnd, int pixelsX, int pixelsY)
    {
      if (!(width > 0 && height >= 12 && textEnd >= 0 && pixelsX > 0 && pixelsY > 0))
        return default;
      float room = width - textEnd - Gap;
      float h = Math.Min(48, height);
      float scaled = h * pixelsX / pixelsY;
      if (scaled < 12 || room < 12 || room < Math.Min(48, scaled * .5f))
        return default;
      // Bound mesh complexity even on extremely wide canvases.
      return (room, h, Math.Max(scaled, room / 256));
    }

    // Distance in tiles from the fixed right edge. Reflect every other
    // copy so adjacent samples agree without changing shared texture state.
    internal static float U(float distance)
    {
      int tile = (int)distance;
      float part = distance - tile;
      return tile % 2 == 0 ? 1 - part : part;
    }
  }
}
