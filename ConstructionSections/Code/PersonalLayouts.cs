using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Game.Systems.ConstructionSections
{
  internal sealed class PersonalLayouts
  {
    internal const string Key = "ConstructionSections.UI.Personal.v1";
    internal const string Owner = "ConstructionSections.Personal";
    internal sealed class Page
    {
      internal string Id, Name;
      internal readonly List<Group> Groups = new();
    }
    internal sealed class Group
    {
      internal string Id, Name;
      internal readonly List<string> Ids = new();
    }
    internal readonly List<Page> Pages = new();
    private static readonly UTF8Encoding Codec = new(false, true);
    private static string Fresh() => Guid.NewGuid().ToString("N");
    private static string Encode(string text) => Convert.ToBase64String(Codec.GetBytes(text));
    private static string Decode(string field)
    {
      var text = Codec.GetString(Convert.FromBase64String(field));
      if (Encode(text) != field)
        throw new FormatException();
      return text;
    }
    private static bool IdOK(string id)
    {
      if (string.IsNullOrWhiteSpace(id) || id.Any(char.IsControl))
        return false;
      try
      {
        Codec.GetByteCount(id);
        return true;
      }
      catch (EncoderFallbackException) { return false; }
    }
    private static bool Allowed(string name, IEnumerable<string> others) =>
      IdOK(name) && name.Length <= 48 && !name.Any(c => c == '<' || c == '>' || c == '\u2028' || c == '\u2029' ||
        (c >= '\u202a' && c <= '\u202e') || (c >= '\u2066' && c <= '\u2069')) &&
      !others.Contains(name, StringComparer.OrdinalIgnoreCase);

    internal Page AddPage(string name, Page copy = null)
    {
      name = name?.Trim();
      if ((copy != null && !Pages.Contains(copy)) || !Allowed(name, Pages.Select(p => p.Name)))
        return null;
      var page = new Page { Id = Fresh(), Name = name };
      if (copy != null)
        foreach (var source in copy.Groups)
        {
          var group = new Group { Id = Fresh(), Name = source.Name };
          group.Ids.AddRange(source.Ids);
          page.Groups.Add(group);
        }
      Pages.Add(page);
      return page;
    }
    internal Group AddGroup(Page page, string name)
    {
      name = name?.Trim();
      if (!Pages.Contains(page) ||
          !Allowed(name, page.Groups.Select(g => g.Name)))
        return null;
      // New groups start empty. A definition can occupy only one group per page.
      var group = new Group { Id = Fresh(), Name = name };
      page.Groups.Add(group);
      return group;
    }
    internal bool CopyGroup(Page from, Group source, Page destination, out Group copy)
    {
      copy = null;
      if (from == destination || !Pages.Contains(from) || !from.Groups.Contains(source) ||
         !Pages.Contains(destination) || destination.Groups.SelectMany(g => g.Ids).Intersect(source.Ids).Any())
        return false;
      copy = AddGroup(destination, source.Name);
      if (copy == null)
        return false;
      copy.Ids.AddRange(source.Ids);
      return true;
    }

    internal bool Rename(Page page, Group group, string name)
    {
      if (!Pages.Contains(page))
        return false;
      name = name?.Trim();
      if (group == null)
      {
        if (!Allowed(name, Pages.Where(p => p != page).Select(p => p.Name)))
          return false;
        page.Name = name;
      }
      else
      {
        if (!page.Groups.Contains(group) || !Allowed(name, page.Groups.Where(g => g != group).Select(g => g.Name)))
          return false;
        group.Name = name;
      }
      return true;
    }
    internal void Delete(Page page, Group group)
    {
      if (!Pages.Contains(page))
        return;
      if (group == null)
        Pages.Remove(page);
      else
        page.Groups.Remove(group);
    }
    internal bool Assign(Page page, Group group, IEnumerable<string> ids)
    {
      if (!Pages.Contains(page) || !page.Groups.Contains(group) || ids == null)
        return false;
      var batch = ids.Distinct(StringComparer.Ordinal).ToList();
      if (batch.Count == 0 || !batch.All(IdOK))
        return false;
      var moved = new HashSet<string>(batch, StringComparer.Ordinal);
      foreach (var other in page.Groups)
        if (other != group)
          other.Ids.RemoveAll(moved.Contains);
      var existing = new HashSet<string>(group.Ids, StringComparer.Ordinal);
      foreach (var id in batch)
      if (existing.Add(id))
        group.Ids.Add(id);
      return true;
    }
    internal void Remove(Group group, IEnumerable<string> ids)
    {
      if (ids == null || !Pages.Any(p => p.Groups.Contains(group)))
        return;
      group.Ids.RemoveAll(new HashSet<string>(ids, StringComparer.Ordinal).Contains);
    }

    // Ordered records contain no Core settings delimiters or raw player text.
    internal string Save()
    {
      var result = new StringBuilder("v1");
      foreach (var page in Pages)
      {
        result.Append(";P.").Append(page.Id).Append('.').Append(Encode(page.Name));
        foreach (var group in page.Groups)
        {
          result.Append(";G.").Append(group.Id).Append('.').Append(Encode(group.Name));
          foreach (var id in group.Ids)
            result.Append('.').Append(Encode(id));
        }
      }
      return result.ToString();
    }
    internal PersonalLayouts(string saved)
    {
      if (saved == null)
        return;
      try
      {
        var records = saved.Split(';');
        if (records[0] != "v1")
          throw new FormatException();
        var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        Page page = null;
        foreach (var record in records.Skip(1))
        {
          var fields = record.Split('.');
          if (fields.Length < 3 || !Guid.TryParseExact(fields[1], "N", out var key) ||
            key.ToString("N") != fields[1] || !keys.Add(fields[1]))
            throw new FormatException();
          var name = Decode(fields[2]);
          if (name != name.Trim())
            throw new FormatException();
          if (fields[0] == "P" && fields.Length == 3)
          {
            page = AddPage(name) ?? throw new FormatException();
            page.Id = fields[1];
            seen.Clear();
          }
          else if (fields[0] == "G" && page != null)
          {
            var group = AddGroup(page, name) ?? throw new FormatException();
            group.Id = fields[1];
            foreach (var field in fields.Skip(3))
            {
              var id = Decode(field);
              if (!IdOK(id) || !seen.Add(id))
                throw new FormatException();
              group.Ids.Add(id);
            }
          }
          else
            throw new FormatException();
        }
      }
      catch (DecoderFallbackException ex) { throw new FormatException("Invalid personal layout encoding", ex); }
    }

    internal List<ShortcutTab> Render()
    {
      var tabs = new List<ShortcutTab>();
      foreach (var page in Pages)
      {
        var entries = new Dictionary<string, SectionApi.Section>(StringComparer.Ordinal);
        int order = 0;
        foreach (var group in page.Groups)
        {
          var section = new SectionApi.Section { Owner = Owner, Id = group.Id, Fallback = group.Name, Order = order++ };
          SectionApi.SetSort(section, IconSort.DefinitionOrder, group.Ids);
          foreach (var id in group.Ids)
            entries.Add(id, section);
        }
        if (entries.Count > 0)
          tabs.Add(new ShortcutTab(page.Id, entries, Owner, page.Name, tabs.Count));
      }
      return tabs;
    }
  }
}
