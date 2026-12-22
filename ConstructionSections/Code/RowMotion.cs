using System;
namespace Game.Systems.ConstructionSections
{
  // One independent position per row. Preserve the fraction through temporary empty rows.
  internal sealed class RowMotion
  {
    internal TabStrip Strip
    {
      get; private set;
    }
    internal float Offset
    {
      get; private set;
    }
    internal float Target
    {
      get; private set;
    }
    internal float Fraction
    {
      get; private set;
    }
    internal void Reset(float fraction)
    {
      Strip = null;
      Offset = Target = 0;
      Fraction = fraction >= 0 && fraction <= 1 ? fraction : 0;
    }
    internal void Measure(TabStrip strip, int reveal)
    {
      Strip = strip;
      Offset = Target = strip.Reveal(strip.Drag(Fraction), reveal);
      if (strip.Limit > 0)
        Fraction = strip.Fraction(Offset);
    }
    internal void Wheel(float delta) => Target = Strip.Wheel(Target, delta);
    internal void Drag(float normalized) => Set(Strip.Drag(normalized));
    internal void Set(float value)
    {
      Target = Strip.Clamp(value);
      Advance(1);
    }
    internal void Advance(float factor)
    {
      Offset = Strip.Clamp(Offset + (Target - Offset) * factor);
      if (Math.Abs(Offset - Target) < .1f)
        Offset = Target;
      if (Strip.Limit > 0)
        Fraction = Strip.Fraction(Offset);
    }
  }
}
