using System;
namespace Game.Systems.ConstructionSections
{
  internal static class ThemeMath
  {
    internal static string Background(string field, Func<string, string> read, bool pinned,
      string panel, string heading, string selected, string button, string track, string ordinary = null)
    {
      if (field == "SelectedText")
        return Palette.Blend(read("Selected") ?? read("Tab"), selected);
      if (field == "TabText")
        return Palette.Blend(read("Tab"), ordinary ?? selected);
      if (field == "Name")
        return Palette.Blend(read("Button"), button, .58);
      if (field == "Handle")
        return Palette.Blend(read("Track") ?? track, panel);
      var fill = pinned ? read("Pinned") ?? read("Heading") : read("Heading");
      return Palette.Blend(fill ?? heading, panel);
    }
  }
}
