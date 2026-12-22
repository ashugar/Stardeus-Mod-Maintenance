using System;
using System.Collections.Generic;
using System.Linq;
using Game.Data;

namespace Game.Systems.ConstructionSections
{
  public static partial class SectionApi
  {
    public static bool SetTabPlacement(GameState state, string owner, string tabId,
      string insertBefore = null, string insertAfter = null) =>
      state != null && codeTabs.TryGetValue(state, out var tabs) &&
      tabs.TryGetValue((owner, tabId), out var tab) && Changed(state, tab.SetAnchor(insertBefore, insertAfter));
  }

  internal static class TabPlacement
  {
    // Anchor roots are actual visible native buttons, in their current sibling order.
    // Local @Id references form a forest. Unreachable cycles are appended in input order.
    internal static List<string> Plan(IEnumerable<string> native, IReadOnlyList<ShortcutTab> tabs, Action<string> warn)
    {
      var roots = native.ToList();
      var existing = new HashSet<string>(roots, StringComparer.Ordinal);
      var locals = tabs.Where(t => !t.Legacy).ToDictionary(t => (t.Owner, t.Id), t => t.Key);
      var links = new Dictionary<(string, bool), List<string>>();
      foreach (var tab in tabs)
      {
        var target = tab.Anchor;
        if (target == null)
        {
          roots.Add(tab.Key);
          continue;
        }
        if (tab.AnchorOwner != null)
        {
          if (!locals.TryGetValue((tab.AnchorOwner, target), out target) && tab.FallbackNative != null &&
            existing.Contains(tab.FallbackNative))
            target = tab.FallbackNative;
        }
        else if (target.StartsWith("@", StringComparison.Ordinal))
          locals.TryGetValue((tab.Owner, target.Substring(1)), out target);
        else if (!existing.Contains(target))
          target = null;
        if (target == null)
        {
          warn($"Shortcut {tab.Owner}/{tab.Id}: missing anchor {tab.Anchor}; appended.");
          roots.Add(tab.Key);
          continue;
        }
        var edge = (target, tab.Before);
        if (!links.TryGetValue(edge, out var list))
          links.Add(edge, list = new List<string>());
        list.Add(tab.Key);
      }
      var output = new List<string>();
      var work = new Stack<(string key, bool emit)>();
      void Push(List<string> children)
      {
        for (int i = children.Count - 1; i >= 0; i--)
          work.Push((children[i], false));
      }
      Push(roots);
      while (work.Count > 0)
      {
        var item = work.Pop();
        if (item.emit)
        {
          output.Add(item.key);
          continue;
        }
        if (links.TryGetValue((item.key, false), out var after))
          Push(after);
        work.Push((item.key, true));
        if (links.TryGetValue((item.key, true), out var before))
          Push(before);
      }
      var placed = new HashSet<string>(output, StringComparer.Ordinal);
      foreach (var tab in tabs)
        if (!placed.Contains(tab.Key))
        {
          warn($"Shortcut {tab.Owner}/{tab.Id}: cyclic anchor chain; appended.");
          output.Add(tab.Key);
        }
      return output;
    }
  }
}


