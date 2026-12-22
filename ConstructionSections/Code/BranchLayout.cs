using System;
using System.Collections.Generic;

namespace Game.Systems.ConstructionSections
{
  // Only real, eligible leaves enter this projection. A heading is a separate
  // layout block with no tiles of its own, even when its total is nonzero.
  internal sealed class BranchLayout
  {
    private readonly Dictionary<string, string> parent = new(StringComparer.Ordinal);
    private readonly Dictionary<string, HashSet<string>> children = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> totals = new(StringComparer.Ordinal);
    private readonly HashSet<string> roots = new(StringComparer.Ordinal);
    private readonly string pins;

    internal BranchLayout(IEnumerable<(string token, string group, int count)> leaves, string pins)
    {
      this.pins = pins;
      foreach (var (token, group, count) in leaves)
      {
        if (group != null)
          parent.Add(token, group);
        if (count == 0)
          continue;
        roots.Add(group ?? token);
        if (group == null)
          continue;
        if (!children.TryGetValue(group, out var set))
          children.Add(group, set = new HashSet<string>(StringComparer.Ordinal));
        set.Add(token);
        totals.TryGetValue(group, out int previous);
        totals[group] = previous + count;
      }
    }

    internal int Total(string token) => totals.TryGetValue(token, out var n) ? n : 0;

    internal HashSet<string> Siblings(string token) =>
      parent.TryGetValue(token, out var group)
        ? children.TryGetValue(group, out var set) ? set : new HashSet<string>()
        : roots;

    internal bool Only(string token)
    {
      var set = Siblings(token);
      return token != pins && set.Contains(token) && set.Count == (set.Contains(pins) ? 2 : 1);
    }

    internal List<string> Display(PlayerLayout layout)
    {
      var order = new List<string>();
      foreach (var root in layout.Display(roots, pins))
      {
        order.Add(root);
        if (children.TryGetValue(root, out var set))
          order.AddRange(layout.Visible(set));
      }
      return order;
    }
  }
}
