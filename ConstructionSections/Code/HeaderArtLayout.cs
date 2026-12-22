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

    internal static (float width, float height, float startU) Fit(
      float width, float height, float textEnd, int pixelsX, int pixelsY)
    {
      if (!(width > 0 && height >= 12 && textEnd >= 0 && pixelsX > 0 && pixelsY > 0))
        return default;
      float room = width - textEnd - Gap;
      float h = Math.Min(48, height);
      float scaled = h * pixelsX / pixelsY;
      float w = Math.Min(Math.Min(512, scaled), room);
      if (w < 12 || w < Math.Min(48, scaled * .5f))
        return default;
      return (w, h, 1 - w / scaled);
    }
  }
}
