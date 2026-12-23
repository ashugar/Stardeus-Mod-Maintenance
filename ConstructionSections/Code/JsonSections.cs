using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using Game.Data;
using Game.Tools;
using Game.Utils;
using KL.Utils;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Section = Game.Systems.ConstructionSections.SectionApi.Section;

namespace Game.Systems.ConstructionSections
{
  internal static class JsonSections
  {
    internal const string FileName = "ConstructionSections.json";
    internal const int MaxBytes = 1024 * 1024;
    private static readonly ConditionalWeakTable<GameState, Dictionary<string, Section>> tables = new();

    private static readonly ConditionalWeakTable<GameState, List<ShortcutTab>> tabs = new();
    internal static IReadOnlyList<ShortcutTab> Tabs(GameState state) =>
      state != null && tabs.TryGetValue(state, out var list) ? list : Array.Empty<ShortcutTab>();

    internal static void Clear(GameState state)
    {
      SectionApi.InvalidateTabs(state);
      if (SectionApi.shared.TryGetValue(state, out var registry))
        registry.Json.Clear();
      tables.Remove(state);
      tabs.Remove(state);
    }

    internal static IEnumerable<KeyValuePair<string, Section>> NativeClaims(GameState state, Dictionary<string, Section> code)
    {
      if (!tables.TryGetValue(state, out var defaults))
        yield break;
      var resolve = Resolver(state, code);
      foreach (var pair in defaults)
      {
        if (code != null && code.ContainsKey(pair.Key))
          continue;
        var def = The.Defs?.TryGet(pair.Key);
        if (def != null && ReferenceEquals(resolve(def), pair.Value))
          yield return pair;
      }
    }

    // Snapshot C# section identities once per menu. Code can claim a single definition
    // or override a complete JSON section without modifying the declarative defaults.
    internal static Func<Def, Section> Resolver(GameState state, Dictionary<string, Section> code)
    {
      if (state == null || !tables.TryGetValue(state, out var defaults))
        return d => SectionApi.Find(state, d.Id);
      var active = code == null ? null :
        new HashSet<(string, string)>(code.Values.Select(s => (s.Owner, s.Id)));
      return d =>
      {
        if (code != null && code.TryGetValue(d.Id, out var section))
          return section;
        if (!defaults.TryGetValue(d.Id, out var json) || d.IsCoreMod || d.ModId != json.Owner)
          return null;
        if (active != null && (active.Contains((json.Owner, json.Id)) ||
            active.Contains((json.ManifestOwner, json.Id))))
          return null;
        return json;
      };
    }

    internal static void Load(GameState state)
    {
      Clear(state);
      try
      {
        var shortcuts = new List<ShortcutTab>();
        var all = new Dictionary<string, Section>(StringComparer.Ordinal);
        var loaded = The.ModLoader.LoadedMods
          .Where(m => m != null && m.IsEnabled && !m.IsDevDisabled && !m.IsRuntimeBroken &&
                      !string.IsNullOrWhiteSpace(m.Id) && m.Id != "Core")
          .OrderBy(m => m.Id, StringComparer.Ordinal).ToList();
        var enabled = new HashSet<string>(StringComparer.Ordinal) { "Core" };
        foreach (var item in loaded)
        {
          enabled.Add(item.Id);
          var end = "_" + item.SteamWorkshopId;
          if (item.SteamWorkshopId > 0 && item.Id.EndsWith(end, StringComparison.Ordinal))
            enabled.Add(item.Id.Substring(0, item.Id.Length - end.Length));
        }
        var registry = SectionApi.shared.GetOrCreateValue(state);
        foreach (var mod in loaded)
        {
          try
          {
            var path = mod.ModFilePath(FileName, false, true);
            if (!File.Exists(path))
              continue;
            var suffix = "_" + mod.SteamWorkshopId;
            var stable = mod.SteamWorkshopId > 0 && mod.Id.EndsWith(suffix, StringComparison.Ordinal)
              ? mod.Id.Substring(0, mod.Id.Length - suffix.Length) : mod.Id;
            // Stage the whole file. Do not leak native claims if a later tab is invalid.
            var pending = new List<ShortcutTab>();
            var offers = new List<Contribution>();
            var entries = Read(state, path, mod.Id, stable, pending, offers, enabled);
            if (offers.Select(c => c.Key).Distinct().Count() != offers.Count || offers.Any(c => registry.Json.ContainsKey(c.Key)))
              throw new InvalidDataException("duplicate contribution");
            if (offers.GroupBy(c => (c.Host, c.Tab)).Any(target =>
                SourceSections.ParentConflicts(target.Select(c => c.Section)).Count != 0))
              throw new InvalidDataException("conflicting contribution parent headings");
            if (entries.Keys.Any(all.ContainsKey))
              throw new InvalidDataException("conflicting definition");
            foreach (var tab in pending)
              if (shortcuts.Any(t => StringComparer.OrdinalIgnoreCase.Equals(t.Key, tab.Key)))
                throw new InvalidDataException("duplicate tab " + tab.Id);
            foreach (var c in offers)
              registry.Json.Add(c.Key, c);
            shortcuts.AddRange(pending);
            foreach (var pair in entries)
              all.Add(pair.Key, pair.Value);
            foreach (var tab in pending)
              ProcessHookLifecycle.SafeInfo($"[ConstructionSections] {mod.Id}: tab {tab.Id} configured with {tab.Entries.Count} shortcuts.");
            if (entries.Count != 0)
              ProcessHookLifecycle.SafeInfo($"[ConstructionSections] {mod.Id}: {entries.Count} JSON definitions loaded.");
          }
          catch (Exception error)
          {
            var reason = error is InvalidDataException ? error.Message :
              error is JsonReaderException parse ? $"invalid JSON at line {parse.LineNumber}, column {parse.LinePosition}" :
              error.GetType().Name;
            var message = $"{mod.Id}: skipped {FileName} ({reason})".Replace('\n', ' ').Replace('\r', ' ');
            ProcessHookLifecycle.SafeWarn("[ConstructionSections] " + message.Substring(0, Math.Min(320, message.Length)));
          }
        }
        if (shortcuts.Count > 0)
          tabs.Add(state, ShortcutTab.Sorted(shortcuts));
        if (all.Count > 0)
          tables.Add(state, all);
      }
      catch (Exception error)
      {
        ProcessHookLifecycle.SafeWarn("[ConstructionSections] JSON discovery unavailable: " + error.GetType().Name);
      }
    }

    private static Dictionary<string, Section> Read(GameState state, string path, string owner, string stable, List<ShortcutTab> pending, List<Contribution> offers, HashSet<string> enabled)
    {
      string text;
      using (var file = File.OpenRead(path))
      {
        if (file.Length > MaxBytes)
          throw new InvalidDataException("file exceeds 1 MiB");
        using var reader = new BinaryReader(file);
        var bytes = reader.ReadBytes(MaxBytes + 1);
        if (bytes.Length > MaxBytes)
          throw new InvalidDataException("file exceeds 1 MiB");
        text = new UTF8Encoding(false, true).GetString(bytes);
      }
      using var json = new JsonTextReader(new StringReader(text.TrimStart('\uFEFF')))
      {
        MaxDepth = 8,
        DateParseHandling = DateParseHandling.None
      };
      var root = JObject.Load(json, new JsonLoadSettings { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error });
      if (json.Read())
        throw new InvalidDataException("extra content");
      if (root["SchemaVersion"]?.Type != JTokenType.Integer)
        throw new InvalidDataException("expected integer SchemaVersion");
      var native = new Dictionary<string, Section>(StringComparer.Ordinal);
      bool v8 = root["SchemaVersion"].ToString() == "8";
      bool v7 = v8 || root["SchemaVersion"].ToString() == "7";
      bool v6 = v7 || root["SchemaVersion"].ToString() == "6";
      bool v5 = v6 || root["SchemaVersion"].ToString() == "5";
      bool v4 = v5 || root["SchemaVersion"].ToString() == "4";
      bool v3 = v4 || root["SchemaVersion"].ToString() == "3";
      switch (root["SchemaVersion"].ToString())
      {
        case "1":
          Fields(root, "SchemaVersion", "Sections", "Tab");
          if (root["Tab"] == null)
            return ReadSections(root["Sections"], owner, stable, true);
          var legacy = Required(root["Tab"], "Tab");
          if (legacy.Length > 24 || legacy.Trim() != legacy || SourceSections.SupportsTab(legacy) ||
              legacy.Any(c => !char.IsLetterOrDigit(c) && c != ' ' && c != '-'))
            throw new InvalidDataException("invalid or reserved Tab");
          pending.Add(new ShortcutTab(legacy, ReadSections(root["Sections"], owner, stable, false)));
          break;
        case "8":
        case "7":
        case "6":
        case "5":
        case "4":
        case "3":
          Fields(root, "SchemaVersion", "Sections", "Tabs", "Contributions", "When");
          if (!Applies(root, enabled))
            return native;
          if (root["Contributions"] != null)
          {
            if (!(root["Contributions"] is JArray requests) || requests.Count == 0)
              throw new InvalidDataException("expected nonempty Contributions array");
            foreach (var request in requests)
            {
              if (!(request is JObject offer))
                throw new InvalidDataException("expected contribution");
              Fields(offer, "TargetTab", "Sections", "When");
              if (!Applies(offer, enabled))
                continue;
              if (!(offer["TargetTab"] is JObject target))
                throw new InvalidDataException("expected TargetTab");
              Fields(target, "Owner", "Id");
              var host = Required(target["Owner"], "Owner");
              var dest = Required(target["Id"], "Id");
              if (host == stable || !SectionApi.ValidTabId(dest))
                throw new InvalidDataException("invalid contribution target");
              var members = ReadSections(offer["Sections"], owner, stable, false, state, enabled, v4, v5, v6, v7);
              foreach (var g in members.GroupBy(p => p.Value))
                offers.Add(new Contribution { Host = host, Tab = dest, Owner = stable, Section = g.Key, Ids = g.Select(p => p.Key).ToArray() });
            }
            if (root["Tabs"] == null && root["Sections"] == null)
              return native;
          }
          goto case "2";
        case "2":
          if (!v3)
            Fields(root, "SchemaVersion", "Sections", "Tabs");
          if (root["Sections"] != null)
            native = ReadSections(root["Sections"], owner, stable, true, state, v3 ? enabled : null, v4, v5, v6, v7);
          if (root["Tabs"] == null && root["Sections"] != null)
            return native;
          if (!(root["Tabs"] is JArray declarations) || declarations.Count == 0)
            throw new InvalidDataException("expected nonempty Tabs array");
          var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
          var titles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
          foreach (var node in declarations)
          {
            if (!(node is JObject obj))
              throw new InvalidDataException("expected tab object");
            bool stacked = false;
            if (v8 && obj["IconLayout"] != null)
            {
              var layout = Required(obj["IconLayout"], "IconLayout");
              if (!SectionApi.ValidTabIconLayout(layout))
                throw new InvalidDataException("IconLayout must be Compact or Stacked");
              stacked = layout == "Stacked";
              obj.Remove("IconLayout");
            }
            var tabIcon = v5 ? ReadIcon(obj, stable) : null;
            if (v3)
            {
              Fields(obj, "Id", "Title", "Order", "Sections", "InsertBefore", "InsertAfter", "TranslationKey", "When", "AllowContributions", "Colors");
              if (!Applies(obj, enabled))
                continue;
            }
            else
              Fields(obj, "Id", "Title", "Order", "Sections", "InsertBefore", "InsertAfter", "TranslationKey");
            var id = Required(obj["Id"], "tab Id");
            var title = Required(obj["Title"], "tab Title");
            if (!SectionApi.ValidTabId(id) || !ids.Add(id))
              throw new InvalidDataException("invalid or duplicate tab Id " + id);
            if (!SectionApi.ValidTitle(title) || !titles.Add(title))
              throw new InvalidDataException("invalid, reserved or duplicate tab Title " + title);
            bool open = v3 && Flag(obj, "AllowContributions", false);
            var members = open && obj["Sections"] == null ? new Dictionary<string, Section>(StringComparer.Ordinal)
              : ReadSections(obj["Sections"], owner, stable, false, state, v3 ? enabled : null, v4, v5, v6, v7);
            if (v3 && !open && members.Count == 0)
              continue;
            var tab = new ShortcutTab(id, members,
              stable, title, ReadOrder(obj, id))
            {
              Shared = open,
              Icon = tabIcon,
              StackedIcon = stacked,
              Colors = v3 ? Palette.Parse(obj["Colors"], true) : null
            };
            if (obj["TranslationKey"] != null && obj["TranslationKey"].Type != JTokenType.Null)
              tab.TranslationKey = Required(obj["TranslationKey"], "tab TranslationKey");
            if (v3 && (obj["InsertBefore"] ?? obj["InsertAfter"]) is JObject anchor)
            {
              Fields(anchor, "Owner", "Id", "Fallback");
              if ((obj["InsertBefore"] != null && obj["InsertAfter"] != null) ||
                !tab.External(Required(anchor["Owner"], "Owner"), Required(anchor["Id"], "Id"), obj["InsertBefore"] != null,
                  anchor["Fallback"] == null ? null : Required(anchor["Fallback"], "Fallback")))
                throw new InvalidDataException("invalid external anchor");
              pending.Add(tab);
              continue;
            }
            var before = obj["InsertBefore"] == null ? null : Required(obj["InsertBefore"], "InsertBefore");
            var after = obj["InsertAfter"] == null ? null : Required(obj["InsertAfter"], "InsertAfter");
            if (!tab.SetAnchor(before, after))
              throw new InvalidDataException("invalid anchor on " + id);
            pending.Add(tab);
          }
          break;
        default:
          throw new InvalidDataException("SchemaVersion must be 1, 2, 3, 4, 5, 6, 7 or 8");
      }
      return native;
    }

    private static int ReadOrder(JObject obj, string id)
    {
      if (obj["Order"] == null)
        return 0;
      if (obj["Order"].Type != JTokenType.Integer || !int.TryParse(obj["Order"].ToString(), out var order))
        throw new InvalidDataException("invalid Order in " + id);
      return order;
    }

    private static IconSpec ReadIcon(JObject obj, string owner, string field = "Icon")
    {
      if (obj[field] == null)
        return null;
      if (!IconSpec.TryCreate(owner, Required(obj[field], field), out var icon))
        throw new InvalidDataException("invalid relative PNG path for " + field);
      obj.Remove(field);
      return icon;
    }

    private static Dictionary<string, Section> ReadSections(JToken tokenList, string owner, string stable, bool native, GameState state = null, HashSet<string> enabled = null, bool v4 = false, bool v5 = false, bool v6 = false, bool v7 = false)
    {
      if (!(tokenList is JArray sections) || sections.Count == 0)
        throw new InvalidDataException("expected nonempty Sections array");
      var result = new Dictionary<string, Section>(StringComparer.Ordinal);
      var ids = new HashSet<string>(StringComparer.Ordinal);
      // Resolve group declarations first so child order is independent of parent placement.
      var parents = new Dictionary<string, ParentHeading>(StringComparer.Ordinal);
      if (v6)
      {
        foreach (var obj in sections.OfType<JObject>())
        {
          if (obj["GroupOnly"] == null || !Applies(obj, enabled))
            continue;
          var artwork = v7 ? ReadIcon(obj, stable, "HeaderArtwork") : null;
          Fields(obj, "Id", "GroupOnly", "TranslationKey", "Fallback", "DefaultCollapsed", "ShowCount", "When");
          var group = Required(obj["Id"], "Id");
          if (!Flag(obj, "GroupOnly", false) || !ids.Add(group))
            throw new InvalidDataException("invalid or duplicate group " + group);
          parents.Add(group, new ParentHeading(stable, group,
            obj["TranslationKey"] == null ? null : Required(obj["TranslationKey"], "TranslationKey"),
            Required(obj["Fallback"], "Fallback"), Flag(obj, "DefaultCollapsed", false), Flag(obj, "ShowCount", false)) { Declared = true });
          parents[group].Display.Artwork = artwork;
        }
      }
      foreach (var node in sections)
      {
        if (!(node is JObject obj))
          throw new InvalidDataException("expected section object");
        if (v6 && obj["GroupOnly"] != null)
          continue;
        Dictionary<string, string> colors = null;
        if (enabled != null)
        {
          if (!Applies(obj, enabled))
            continue;
          obj.Remove("When");
          colors = Palette.Parse(obj["Colors"], false);
          obj.Remove("Colors");
        }
        ParentHeading parent = null;
        if (v6 && obj["ParentId"] != null)
        {
          if (!parents.TryGetValue(Required(obj["ParentId"], "ParentId"), out parent))
            throw new InvalidDataException("missing parent heading in this section list");
          obj.Remove("ParentId");
        }
        var art = v7 ? ReadIcon(obj, stable, "HeaderArtwork") : null;
        var icon = v5 ? ReadIcon(obj, stable) : null;
        bool expand = v4 && Flag(obj, "SingleVisibleExpansion", false);
        if (v4)
          obj.Remove("SingleVisibleExpansion");
        if (state == null)
          Fields(obj, "Id", "Order", "TranslationKey", "Fallback", "Definitions");
        else
          Fields(obj, "Id", "Order", "TranslationKey", "Fallback", "Definitions", "Include",
          "Exclude", "ExcludeDefinitions", "ExcludeSourceMods", "SortMode", "Collapsible", "DefaultCollapsed", "ShowCount");
        var id = Required(obj["Id"], "Id");
        if (!ids.Add(id))
          throw new InvalidDataException("duplicate section " + id);
        var order = ReadOrder(obj, id);
        var key = obj["TranslationKey"];
        var section = new Section
        {
          Owner = owner,
          ManifestOwner = stable,
          Id = id,
          Order = order,
          Key = key == null || key.Type == JTokenType.Null ? null : Required(key, "TranslationKey"),
          Fallback = Required(obj["Fallback"], "Fallback")
        };
        bool collapsible = Flag(obj, "Collapsible", true);
        bool collapsed = Flag(obj, "DefaultCollapsed", false);
        if (!collapsible && collapsed)
          throw new InvalidDataException("fixed section cannot start collapsed: " + id);
        section.Display = new HeadingOptions(collapsible, collapsed, Flag(obj, "ShowCount", false)) { Parent = parent, Artwork = art, Icon = icon, Colors = colors, SingleVisibleExpansion = expand };
        var exact = Strings(obj["Definitions"], "Definitions");
        var include = Selector(obj["Include"]);
        if (exact == null && include == null)
          throw new InvalidDataException("expected Definitions or Include in " + id);
        var mode = IconSort.Default;
        if (obj["SortMode"] != null)
        {
          var text = Required(obj["SortMode"], "SortMode");
          if (!Enum.TryParse(text, false, out mode) || mode.ToString() != text || !Enum.IsDefined(typeof(IconSort), mode))
            throw new InvalidDataException("invalid SortMode in " + id);
        }
        var names = SelectorCatalog.Resolve(state, native ? owner : null, exact, include, Selector(obj["Exclude"]));
        var omit = Strings(obj["ExcludeDefinitions"], "ExcludeDefinitions");
        var sources = Strings(obj["ExcludeSourceMods"], "ExcludeSourceMods");
        if (omit != null)
          names.RemoveAll(new HashSet<string>(omit, StringComparer.Ordinal).Contains);
        if (sources != null)
          names.RemoveAll(SelectorCatalog.For(state).Match(new SectionSelector { SourceMods = sources }).Contains);
        if (names.Count == 0)
        {
          ProcessHookLifecycle.SafeWarn($"[ConstructionSections] {owner}: no catalog matches for {id}; heading omitted.");
          continue;
        }
        SectionApi.SetSort(section, mode, names);
        foreach (var name in names)
        {
          if (result.ContainsKey(name))
            throw new InvalidDataException("duplicate definition " + name);
          result.Add(name, section);
        }
      }
      return result;
    }

    private static bool Applies(JObject obj, HashSet<string> enabled)
    {
      if (obj["When"] == null)
        return true;
      if (!(obj["When"] is JObject rule) || !rule.HasValues)
        throw new InvalidDataException("expected nonempty When");
      Fields(rule, "RequiresAllMods", "RequiresAnyMods", "ExcludesMods", "RequiresCapabilities");
      var all = Strings(rule["RequiresAllMods"], "RequiresAllMods");
      var any = Strings(rule["RequiresAnyMods"], "RequiresAnyMods");
      var exclude = Strings(rule["ExcludesMods"], "ExcludesMods");
      var features = Strings(rule["RequiresCapabilities"], "RequiresCapabilities");
      return (all == null || all.All(enabled.Contains)) && (any == null || any.Any(enabled.Contains)) &&
        (exclude == null || !exclude.Any(enabled.Contains)) && (features == null || features.All(SectionApi.Supports));
    }

    private static bool Flag(JObject obj, string name, bool fallback)
    {
      if (obj[name] == null)
        return fallback;
      if (obj[name].Type != JTokenType.Boolean)
        throw new InvalidDataException("expected Boolean " + name);
      return (bool)obj[name];
    }

    private static string[] Strings(JToken token, string field)
    {
      if (token == null)
        return null;
      if (!(token is JArray values) || values.Count == 0)
        throw new InvalidDataException("expected nonempty " + field + " array");
      return values.Select(t => Required(t, field)).ToArray();
    }

    private static SectionSelector Selector(JToken token)
    {
      if (token == null)
        return null;
      if (!(token is JObject obj))
        throw new InvalidDataException("expected selector object");
      Fields(obj, "Definitions", "SourceMods", "NativeTabs", "BuildGroups", "DefinitionPrefixes", "Components");
      return new SectionSelector
      {
        Definitions = Strings(obj["Definitions"], "Definitions"),
        SourceMods = Strings(obj["SourceMods"], "SourceMods"),
        NativeTabs = Strings(obj["NativeTabs"], "NativeTabs"),
        BuildGroups = Strings(obj["BuildGroups"], "BuildGroups"),
        DefinitionPrefixes = Strings(obj["DefinitionPrefixes"], "DefinitionPrefixes"),
        Components = Strings(obj["Components"], "Components")
      };
    }

    private static string Required(JToken token, string field)
    {
      if (token?.Type != JTokenType.String || string.IsNullOrWhiteSpace((string)token))
        throw new InvalidDataException("expected nonblank " + field);
      return (string)token;
    }

    private static void Fields(JObject obj, params string[] allowed)
    {
      foreach (var property in obj.Properties())
        if (!allowed.Contains(property.Name))
          throw new InvalidDataException("unknown field " + property.Name);
    }
  }
}



