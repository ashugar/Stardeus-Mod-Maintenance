using System;
namespace Game.Systems.ConstructionSections
{
  // Property navigation and target navigation are independent. No labels are used as keys.
  internal static class ColorNavigation
  {
    internal static string[] Fields(int scope) => scope switch
    {
      0 => Palette.Tabs,
      1 => Palette.Rows,
      2 => Palette.Tiles,
      3 => Palette.Bar,
      _ => throw new ArgumentOutOfRangeException(nameof(scope))
    };

    internal static bool MixedSources(System.Collections.Generic.IEnumerable<string> overrides)
    {
      bool inherited = false, explicitValue = false;
      foreach (var value in overrides)
      {
        if (value == null)
          inherited = true;
        else
          explicitValue = true;
        if (inherited && explicitValue)
          return true;
      }
      return false;
    }

    internal static int Step(int scope, int index, int direction)
    {
      int n = Fields(scope).Length;
      return (index + n + direction) % n;
    }

    // Building targets start with the tab default, then each row default,
    // then the visible tiles. A transferred checkbox batch can follow the tiles.
    internal static int Jump(int index, int rows, int tiles, bool batch)
    {
      int firstTile = 1 + rows, end = firstTile + tiles;
      if (index == 0 && rows > 0)
        return 1;
      if (index < firstTile && tiles > 0)
        return firstTile;
      return batch && index < end ? end : 0;
    }

    internal static string Key(int scope, string field, string tab, string row, string item)
    {
      if (Array.IndexOf(Fields(scope), field) < 0)
        throw new ArgumentException(nameof(field));
      string prefix = scope switch
      {
        0 => tab,
        1 => row ?? tab,
        2 => item == null ? row ?? tab : Palette.Item(row ?? throw new ArgumentNullException(nameof(row)), item),
        _ => Palette.Global
      };
      return prefix + field + ".";
    }
  }
}
