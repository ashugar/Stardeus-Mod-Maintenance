using System;
using System.Collections.Generic;
using System.Linq;
using Game.Data;
using Game.Tools;
using Game.Systems.UIUX;

namespace Game.Systems.ConstructionSections
{
  // The editor keeps only names and IDs. No definition or save references escape a menu.
  internal sealed class PersonalCatalog
  {
    internal sealed class Choice
    {
      internal string Title, Category;
      internal string[] Ids;
    }
    internal readonly List<Choice> Choices = new();
    private readonly Dictionary<string, string> names = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Choice> byId = new(StringComparer.Ordinal);
    internal PersonalCatalog(IEnumerable<Def> eligible)
    {
      var defs = eligible.GroupBy(d => d.Id, StringComparer.Ordinal).Select(g => g.First()).ToList();
      foreach (var def in defs)
        names[def.Id] = def.NameT ?? def.Id;
      foreach (var category in defs.GroupBy(d => ToolPlaceTiles.MenuTabOf(d)))
        foreach (var entry in BuildMenuGroups.Collapse(category.ToList()))
        {
          var first = entry.Def ?? entry.Members[0];
          var item = new Choice
          {
            Category = ToolPlaceTiles.MenuTabOf(first),
            Title = first.NameT ?? first.Id,
            Ids = entry.Group == null ? new[] { first.Id } : entry.Members.Select(d => d.Id).ToArray()
          };
          Choices.Add(item);
          foreach (var id in item.Ids)
            byId.Add(id, item);
        }
    }

    // A grouped preview removes only the assigned members. Unavailable IDs remain editable.
    internal List<Choice> Preview(PersonalLayouts.Group group)
    {
      var result = new List<Choice>();
      if (group == null)
        return result;
      var included = new HashSet<string>(group.Ids, StringComparer.Ordinal);
      var used = new HashSet<Choice>();
      foreach (var id in group.Ids)
      {
        if (!byId.TryGetValue(id, out var item))
          result.Add(new Choice { Title = id, Ids = new[] { id } });
        else if (used.Add(item))
        {
          var assigned = item.Ids.Where(included.Contains).ToArray();
          result.Add(new Choice { Title = names[assigned[0]], Category = item.Category, Ids = assigned });
        }
      }
      return result;
    }

    internal static int Cycle(int current, int delta, int count) => count <= 0 ? 0 : (current + delta + count) % count;
    internal static int Pages(int count) => Math.Max(1, (count + 3) / 4);
  }

  internal sealed class StalePersonalLayoutException : InvalidOperationException
  {
    internal StalePersonalLayoutException() : base("Layouts changed. Reopen the editor.") { }
  }

  internal static class PersonalStore
  {
    internal const string Previous = "ConstructionSections.UI.PersonalPrevious.v1";
    internal static string Summary(PersonalLayouts draft, string prior)
    {
      // A definition is unique within a tab. Its section determines movement.
      Dictionary<(string, string), string> Membership(PersonalLayouts layout)
      {
        var map = new Dictionary<(string, string), string>();
        foreach (var page in layout.Pages)
          foreach (var group in page.Groups)
            foreach (var id in group.Ids)
              map.Add((page.Id, id), group.Id);
        return map;
      }
      var before = Membership(new PersonalLayouts(prior));
      var after = Membership(draft);
      int added = 0, moved = 0;
      foreach (var entry in after)
      {
        if (!before.TryGetValue(entry.Key, out var origin))
          added++;
        else if (origin != entry.Value)
          moved++;
      }
      var removed = before.Count - after.Count + added;
      return $"Tabs: {draft.Pages.Count} | Sections: {draft.Pages.Sum(p => p.Groups.Count)} | Definitions: {after.Count} | Added: {added} | Removed: {removed} | Moved: {moved}";
    }

    private static bool Known(string raw) => raw == null || raw == "v1" || raw.StartsWith("v1;", StringComparison.Ordinal);

    // A missing primary means a new book. Only recognizable, damaged v1 data
    // permits a recovery preview. Unknown schemas must never be downgraded.
    internal static PersonalLayouts OpenPreview(string original, string previous, out bool recovering)
    {
      recovering = false;
      if (!Known(original) || !Known(previous))
        throw new FormatException("Unsupported personal layout schema.");
      try
      {
        return new PersonalLayouts(original);
      }
      catch (FormatException) when (previous != null)
      {
        var fallback = new PersonalLayouts(previous);
        recovering = true;
        return fallback;
      }
    }

    internal static bool ApplyPreview(string original, string previous, PersonalLayouts draft, Func<string, string> read,
      Action<string, string> set, Action save, Action<string> log)
    {
      if (read(PersonalLayouts.Key) != original || read(Previous) != previous)
        throw new StalePersonalLayoutException();
      OpenPreview(original, previous, out bool recovering);
      if (!recovering)
        return CommitAndReport(original, draft, read, set, save, log);
      // Keep the known-good snapshot even if the player edits the preview.
      string value = draft.Save();
      _ = new PersonalLayouts(value);
      TabCommit.Write(value, () => read(PersonalLayouts.Key), v => set(PersonalLayouts.Key, v), save);
      log("[ConstructionSections] Personal layout recovery applied. Previous snapshot retained.");
      return true;
    }

    internal static bool CommitAndReport(string original, PersonalLayouts draft, Func<string, string> read,
      Action<string, string> set, Action save, Action<string> log)
    {
      var summary = Summary(draft, original);
      if (!Commit(original, draft, read, set, save))
        return false;
      // Equal totals can represent two separate moves. Use the bounded local sink directly.
      log("[ConstructionSections] Personal layouts saved · " + summary);
      return true;
    }

    internal static bool Commit(string original, PersonalLayouts draft, Func<string, string> read,
      Action<string, string> set, Action save)
    {
      if (read(PersonalLayouts.Key) != original)
        throw new StalePersonalLayoutException();
      var value = draft.Save();
      if (value == (original ?? "v1"))
        return false;
      var prior = read(Previous);
      try
      {
        set(Previous, original ?? "v1");
        if (read(Previous) != (original ?? "v1"))
          throw new InvalidOperationException("Layout backup readback failed");
        TabCommit.Write(value, () => read(PersonalLayouts.Key), v => set(PersonalLayouts.Key, v), save);
      }
      catch { set(Previous, prior); throw; }
      return true;
    }
  }
}
