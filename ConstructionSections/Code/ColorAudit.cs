using System;
using System.Collections.Generic;

namespace Game.Systems.ConstructionSections
{
  internal static class ColorAudit
  {
    internal static string Outcome(int changes, int writes, int removed, bool reset) =>
      "[ConstructionSections] Color preferences (including mode) apply: writes=" + writes +
      ", removed=" + removed + ", resetAll=" + reset + (changes == 0 ? ", unchanged, save skipped." :
        ", in-memory changes verified, global save requested.");

    internal static bool Matches(IDictionary<string, string> values, string key, string value, string cached) =>
      values != null && values.TryGetValue(key, out var stored) && stored == value && cached == value;
    internal static bool Cleared(IEnumerable<string> keys, string prefix)
    {
      foreach (var key in keys)
      if (key.StartsWith(prefix, StringComparison.Ordinal))
        return false;
      return true;
    }
    internal static (int valid, int invalid) Count(IEnumerable<KeyValuePair<string, string>> values)
    {
      int valid = 0, invalid = 0;
      if (values != null)
      foreach (var pair in values)
      {
        if (pair.Key == Palette.ModeKey || !pair.Key.StartsWith(Palette.Root, StringComparison.Ordinal))
          continue;
        if (Palette.Hex(pair.Value) == null)
          invalid++;
        else
          valid++;
      }
      return (valid, invalid);
    }
  }
}
