using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Game.Systems.ConstructionSections
{
  // Parse only complete opt-in expressions. Native text normalization belongs to Core.
  internal sealed class SearchQuery
  {
    private readonly List<string> mods = new(), ids = new(), materials = new(), tabs = new(), sections = new();
    private bool requirePinned, requireHidden;
    internal string Text
    {
      get; private set;
    }
    internal bool NeedsContext => tabs.Count != 0 || sections.Count != 0 || requirePinned || requireHidden;
    internal bool NeedsMaterial => materials.Count != 0;

    private static string Compact(string value) => string.IsNullOrEmpty(value) ? "" :
      new string(value.Where(c => !char.IsWhiteSpace(c)).ToArray());

    internal static SearchQuery Parse(string raw)
    {
      if (string.IsNullOrWhiteSpace(raw) || raw.IndexOf(':') < 0)
        return null;
      var query = new SearchQuery();
      var free = new List<string>();
      int at = 0;
      while (at < raw.Length)
      {
        if (char.IsWhiteSpace(raw[at]))
        {
          at++;
          continue;
        }
        int start = at;
        while (at < raw.Length && raw[at] != ':' && raw[at] != '"' && !char.IsWhiteSpace(raw[at]))
          at++;
        string key = null;
        if (at < raw.Length && raw[at] == ':')
        {
          key = raw.Substring(start, at - start).ToLowerInvariant();
          at++;
          start = at;
          if (at == raw.Length || char.IsWhiteSpace(raw[at]))
            return null;
        }
        else if (at < raw.Length && raw[at] == '"' && at != start)
          return null;

        string value;
        if (at < raw.Length && raw[at] == '"')
        {
          at++;
          var quoted = new StringBuilder();
          while (at < raw.Length && raw[at] != '"')
          {
            if (raw[at] == '\\' && at + 1 < raw.Length && (raw[at + 1] == '"' || raw[at + 1] == '\\'))
              at++;
            quoted.Append(raw[at++]);
          }
          if (at == raw.Length)
            return null;
          at++;
          if (at < raw.Length && !char.IsWhiteSpace(raw[at]))
            return null;
          value = quoted.ToString().Trim();
        }
        else
        {
          while (at < raw.Length && !char.IsWhiteSpace(raw[at]))
          {
            if (raw[at] == '"' || raw[at] == ':')
              return null;
            at++;
          }
          value = raw.Substring(start, at - start);
        }
        if (value.Length == 0)
          return null;
        switch (key)
        {
          case null:
            free.Add(value);
            break;
          case "id":
            query.ids.Add(value);
            break;
          case "mod":
            query.mods.Add(Compact(value));
            break;
          case "material":
            query.materials.Add(Compact(value));
            break;
          case "tab":
            query.tabs.Add(Compact(value));
            break;
          case "section":
            query.sections.Add(Compact(value));
            break;
          case "is":
            if (value.Equals("pinned", StringComparison.OrdinalIgnoreCase))
              query.requirePinned = true;
            else if (value.Equals("hidden", StringComparison.OrdinalIgnoreCase))
              query.requireHidden = true;
            else
              return null;
            break;
          default:
            return null;
        }
      }
      if (query.ids.Count == 0 && query.mods.Count == 0 && !query.NeedsContext && !query.NeedsMaterial)
        return null;
      query.Text = string.Join(" ", free);
      return query;
    }

    private static bool Contains(string candidate, string needle) =>
      Compact(candidate).IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0;

    private static bool AllMatch(List<string> terms, IEnumerable<string> candidates)
    {
      if (terms.Count == 0)
        return true;
      if (candidates == null)
        return false;
      var values = candidates as ICollection<string> ?? candidates.ToArray();
      return terms.All(term => values.Any(value => Contains(value, term)));
    }

    internal bool MatchDefinition(string id, string modId, string modName, IEnumerable<string> materials)
    {
      if (ids.Count != 0)
      {
        if (string.IsNullOrEmpty(id))
          return false;
        string shortId = id.Substring(id.LastIndexOf('/') + 1);
        foreach (var term in ids)
          if (!id.Equals(term, StringComparison.OrdinalIgnoreCase) &&
             !shortId.Equals(term, StringComparison.OrdinalIgnoreCase))
            return false;
      }
      foreach (var term in mods)
        if (!Contains(modId, term) && !Contains(modName, term))
          return false;
      return AllMatch(this.materials, materials);
    }

    internal bool MatchTab(IEnumerable<string> labels) => AllMatch(tabs, labels);

    internal bool MatchContext(IEnumerable<string> tabs, IEnumerable<string> sections, bool pinned, bool hidden) =>
      (!requirePinned || pinned) && (!requireHidden || hidden) &&
      AllMatch(this.tabs, tabs) && AllMatch(this.sections, sections);
  }
}
