using System;
using System.Collections.Generic;

namespace Game.Systems.ConstructionSections
{
  internal sealed class TabRenderBudget
  {
    private readonly Dictionary<string, int> ids = new(StringComparer.Ordinal);
    private readonly HashSet<(int, bool, string, string, string)> seen = new();
    internal int Take(string id, bool selected, string fill, string ink, string resolved)
    {
      if (seen.Count >= 64 || string.IsNullOrEmpty(id) || id.Length > 512 || (fill == null && ink == null))
        return 0;
      if (!ids.TryGetValue(id, out int index))
        ids.Add(id, index = ids.Count + 1);
      return seen.Add((index, selected, fill, ink, resolved)) ? index : 0;
    }
  }
}
