using System;

namespace Game.Systems.ConstructionSections
{
  // Computes only content-local positions and preferred height. The window belongs to Core.
  internal struct SectionFlow
  {
    private readonly float available, gapX, gapY;
    private readonly int limit;
    private float x, y, tallest;
    private int column;
    internal SectionFlow(float width, float spacingX, float spacingY, int columns)
    {
      available = width;
      gapX = spacingX;
      gapY = spacingY;
      limit = columns;
      x = y = tallest = 0;
      column = 0;
    }
    internal float Height => y + tallest;
    private void NextRow()
    {
      y += tallest + gapY;
      x = tallest = 0;
      column = 0;
    }

    internal (float x, float y) Place(float width, float height, bool heading)
    {
      if (column > 0 && (heading || (limit > 0 && column >= limit) || x + width > available + .01f))
        NextRow();
      var point = (x, y);
      tallest = Math.Max(tallest, height);
      x += width + gapX;
      column++;
      if (heading)
        NextRow();
      return point;
    }
  }
}
