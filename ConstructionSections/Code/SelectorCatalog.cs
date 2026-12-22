using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using Game.Constants;
using Game.Data;
using Game.Tools;
using Game.Utils;
using KL.Utils;

namespace Game.Systems.ConstructionSections
{
  public sealed class SectionSelector
  {
    public string[] Definitions
    {
      get; set;
    }
    public string[] SourceMods
    {
      get; set;
    }
    public string[] NativeTabs
    {
      get; set;
    }
    public string[] BuildGroups
    {
      get; set;
    }
    public string[] DefinitionPrefixes
    {
      get; set;
    }
    public string[] Components
    {
      get; set;
    }
  }

  // A catalog of IDs, never live unlocks. Build lazily once per world.
  internal sealed class SelectorCatalog
  {
    private static readonly ConditionalWeakTable<GameState, SelectorCatalog> catalogs = new();
    internal static void Clear(GameState state) => catalogs.Remove(state);
    internal static SelectorCatalog For(GameState state) => catalogs.GetValue(state, _ => new SelectorCatalog());

    private readonly Dictionary<(string, string), List<string>> index = new();
    private readonly Dictionary<string, string> owners = new(StringComparer.Ordinal);
    private readonly string[] sorted;
    private void Add(string field, string value, string id)
    {
      if (string.IsNullOrEmpty(value))
        return;
      if (!index.TryGetValue((field, value), out var list))
        index.Add((field, value), list = new List<string>());
      list.Add(id);
    }

    private SelectorCatalog()
    {
      var catalog = The.Defs?.Defs;
      if (catalog == null || catalog.Count == 0)
        throw new InvalidOperationException("definition catalog not ready");
      foreach (var def in catalog.Values)
      {
        if (def == null || def.IsAbstract || def.IsTemplate || string.IsNullOrEmpty(def.Id) ||
            !WorldLayer.IsDataTileLayer(def.LayerId))
          continue;
        var tab = ToolPlaceTiles.MenuTabOf(def);
        if (!SourceSections.SupportsTab(tab))
          continue;
        var source = def.IsCoreMod ? "Core" : def.ModId;
        owners.Add(def.Id, source);
        Add("SourceMods", source, def.Id);
        if (!def.IsCoreMod && !string.IsNullOrEmpty(source) &&
            The.ModLoader.ModInfos.TryGetValue(source, out var mod) && mod.SteamWorkshopId > 0)
        {
          string suffix = "_" + mod.SteamWorkshopId;
          if (source.EndsWith(suffix, StringComparison.Ordinal))
            Add("SourceMods", source.Substring(0, source.Length - suffix.Length), def.Id);
        }
        Add("NativeTabs", tab, def.Id);
        Add("BuildGroups", def.BuildGroup, def.Id);
        if (def.Components != null)
          foreach (var component in def.Components)
            if (component != null)
              Add("Components", component.Component, def.Id);
      }
      sorted = owners.Keys.OrderBy(s => s, StringComparer.Ordinal).ToArray();
    }

    internal static bool OwnedBy(Def def, string owner)
    {
      if (def == null || def.IsCoreMod || string.IsNullOrEmpty(def.ModId))
        return false;
      if (owner == def.ModId)
        return true;
      return The.ModLoader.ModInfos.TryGetValue(def.ModId, out var info) && info.SteamWorkshopId > 0 &&
        def.ModId == owner + "_" + info.SteamWorkshopId;
    }

    internal HashSet<string> Match(SectionSelector rule)
    {
      if (rule == null)
        throw new InvalidDataException("missing selector");
      HashSet<string> hits = null;
      void Filter(string field, string[] values)
      {
        if (values == null)
          return;
        if (values.Length == 0 || values.Any(string.IsNullOrWhiteSpace))
          throw new InvalidDataException("empty selector " + field);
        var any = new HashSet<string>(StringComparer.Ordinal);
        foreach (var value in values.Distinct(StringComparer.Ordinal))
        {
          if (field == "DefinitionPrefixes")
          {
            var pos = Array.BinarySearch(sorted, value, StringComparer.Ordinal);
            if (pos < 0)
              pos = ~pos;
            while (pos < sorted.Length && sorted[pos].StartsWith(value, StringComparison.Ordinal))
              any.Add(sorted[pos++]);
          }
          else if (field == "Definitions")
          {
            if (owners.ContainsKey(value))
              any.Add(value);
          }
          else if (index.TryGetValue((field, value), out var ids))
            any.UnionWith(ids);
        }
        if (hits == null)
          hits = any;
        else
          hits.IntersectWith(any);
      }
      Filter("Definitions", rule.Definitions);
      Filter("SourceMods", rule.SourceMods);
      Filter("NativeTabs", rule.NativeTabs);
      Filter("BuildGroups", rule.BuildGroups);
      Filter("DefinitionPrefixes", rule.DefinitionPrefixes);
      Filter("Components", rule.Components);
      return hits ?? throw new InvalidDataException("empty selector");
    }

    internal static List<string> Resolve(GameState state, string nativeOwner, IEnumerable<string> exact,
      SectionSelector include, SectionSelector exclude)
    {
      var result = new List<string>();
      var seen = new HashSet<string>(StringComparer.Ordinal);
      if (exact != null)
        foreach (var name in exact)
        {
          if (string.IsNullOrWhiteSpace(name) || !seen.Add(name))
            throw new InvalidDataException("invalid or duplicate definition " + name);
          var def = The.Defs.TryGet(name);
          if (def == null || def.Id != name)
            throw new InvalidDataException("missing or aliased definition " + name);
          if (nativeOwner != null && !OwnedBy(def, nativeOwner))
            throw new InvalidDataException("foreign definition " + name);
          if (!SourceSections.SupportsTab(ToolPlaceTiles.MenuTabOf(def)))
            throw new InvalidDataException("unsupported tab for " + name);
          result.Add(name);
        }
      if (include != null)
      {
        var hits = For(state).Match(include);
        IEnumerable<string> ordered = include.Definitions != null
          ? include.Definitions.Where(hits.Contains) : hits.OrderBy(s => s, StringComparer.Ordinal);
        foreach (var name in ordered)
          if (seen.Add(name) && (nativeOwner == null || OwnedBy(The.Defs.TryGet(name), nativeOwner)))
            result.Add(name);
      }
      if (exclude != null)
        result.RemoveAll(For(state).Match(exclude).Contains);
      return result;
    }
  }
}
