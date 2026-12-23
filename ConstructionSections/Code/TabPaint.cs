using System;
using System.Collections.Generic;

namespace Game.Systems.ConstructionSections
{
  // Immutable appearance for one state. Keep requested bytes separate from the
  // estimated composited surface and any automatic contrast adjustment.
  internal sealed class TabPaint
  {
    // Distances in the tab root's local space, independent of TMP padding.
    internal const float IconSize = 18, IconInset = 6, IconGap = 4;
    internal const float IconCenter = IconInset + IconSize / 2;
    internal const float IconSpace = IconSize + IconGap;
    internal static bool FitsIcon(float width, float caption, float nativeWidth = 0) =>
      width >= Math.Max(nativeWidth, caption + 2 * IconInset) + IconSpace;

    internal const float StackSize = 36, StackBand = StackSize + 2 * IconGap;
    internal static (float width, bool icon, bool stacked) PlanIcon(float view, float plain,
      float caption, bool hasIcon, bool authorStack, TabIconMode mode, bool allowStack)
    {
      float stackedWidth = Math.Max(plain, StackSize + 2 * IconInset);
      if (hasIcon && allowStack && view >= stackedWidth &&
          (mode == TabIconMode.Stacked || (mode == TabIconMode.Automatic && authorStack)))
        return (stackedWidth, true, true);
      bool inline = hasIcon && FitsIcon(view, caption, plain);
      return (Math.Min(view, plain + (inline ? IconSpace : 0)), inline, false);
    }

    // Keep space for at least one building tile below the complete strip.
    internal static bool FitsRows(float available, float rows) => available >= rows + 80;

    // Moving an earlier sibling removes it from the list before insertion.
    internal static int BeforeLabel(int surfaceIndex, int labelIndex) =>
      surfaceIndex < labelIndex ? labelIndex - 1 : labelIndex;

    internal readonly string Fill, Requested, Surface, Ink;
    internal readonly double Ratio;
    internal readonly bool Adjusted;
    internal TabPaint(ColorDraft draft, string id, Dictionary<string, string> author, bool active, Func<string, string> theme)
    {
      string background = active ? "Selected" : "Tab";
      string text = active ? "SelectedText" : "TabText";
      string prefix = Palette.Tab(id);
      string Player(string key) => draft.Get(prefix + key + ".");
      string Author(string key) => Palette.At(author, key);
      Fill = Palette.Effective(background, Player) ?? Palette.Effective(background, Author);
      Requested = Palette.Effective(text, Player) ?? Palette.Effective(text, Author);
      Surface = Palette.Blend(Fill, theme(background));
      var original = theme(text);
      Ratio = Palette.Ratio(Requested ?? original, Surface);
      Ink = Requested == null && Fill == null ? original :
        Palette.Foreground(Requested, original, Surface, draft.Mode);
      Adjusted = Ink != (Requested ?? original);
    }
  }
}
