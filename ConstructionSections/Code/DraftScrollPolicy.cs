using System;

namespace Game.Systems.ConstructionSections
{
  internal static class DraftScrollPolicy
  {
    internal static float Width(float viewportWidth) => Math.Max(0, Math.Min(212, viewportWidth - 30));

    // Absorb subpixel motion and elastic overscroll at the top.
    internal static bool Show(float content, float viewport, float normalized, float clipped, float free, float height)
    {
      return viewport > 0 && content - viewport > 1 && content < float.PositiveInfinity &&
        normalized > float.NegativeInfinity && normalized < 1 && (1 - normalized) * (content - viewport) > 1 &&
        clipped > 1 && clipped < float.PositiveInfinity && height > 0 && free >= height + 8;
    }
  }
}
