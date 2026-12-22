using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Game.Data;
using Game.Utils;
using KL.Utils;

namespace Game.Systems.ConstructionSections
{
  // Main thread. No provider callbacks or references to consumer assemblies.
  public static partial class SectionApi
  {
    internal sealed class Section
    {
      internal string Owner, ManifestOwner, Id, Key, Fallback;
      internal int Order;
      internal HeadingOptions Display = new HeadingOptions();
      internal IconSort Sort;
      internal Dictionary<string, int> Ranks;
      internal string Title => Clean((string.IsNullOrEmpty(Key) ? null : Key.TOrNull()) ?? Fallback);
    }
    static string Clean(string text) => text.Replace("<", "‹").Replace(">", "›").Replace('\n', ' ').Replace('\r', ' ').Trim();
    static readonly ConditionalWeakTable<GameState, Dictionary<string, Section>> worlds =
      new ConditionalWeakTable<GameState, Dictionary<string, Section>>();
    public static bool Register(GameState state, string owner, string id, int order, string translationKey,
      string fallback, IEnumerable<string> definitionIds)
    {
      return TryRegister(state, owner, id, order, translationKey, fallback, definitionIds).Success;
    }
    public static void Unregister(GameState state, string owner)
    {
      if (state != null && worlds.TryGetValue(state, out var map))
        Remove(map, owner, null);
    }
    static bool Remove(Dictionary<string, Section> map, string owner, string id)
    {
      var keys = new List<string>();
      foreach (var pair in map)
        if (pair.Value.Owner == owner && (id == null || pair.Value.Id == id))
          keys.Add(pair.Key);
      foreach (var key in keys)
        map.Remove(key);
      return keys.Count != 0;
    }
    internal static Func<Def, Section> Resolver(GameState state)
    {
      Dictionary<string, Section> code = null;
      if (state != null)
        worlds.TryGetValue(state, out code);
      return JsonSections.Resolver(state, code);
    }
    internal static Section Find(GameState state, string id) =>
      state != null && id != null && worlds.TryGetValue(state, out var map) && map.TryGetValue(id, out var section) ? section : null;
  }
}
