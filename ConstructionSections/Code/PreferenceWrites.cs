using System;
using System.Linq;
using Game.Data;
using Game.Utils;
using KL.Utils;

namespace Game.Systems.ConstructionSections
{
  internal static class PreferenceWrites
  {
    internal static void SetText(Settings prefs, string key, string value)
    {
      if (value != null)
        prefs.SetString(key, value);
      else
      {
        // Core ClearMatching is a prefix operation across all setting types.
        prefs.Data.Strings?.Remove(key);
        prefs.Cache.UnsetString(Hashes.S(key));
      }
    }

    internal static void Text(string key, string value)
    {
      var batch = new PreferenceBatch<string>();
      batch.Put(key, value);
      Commit(batch);
    }

    internal static void Commit(PreferenceBatch<string> batch)
    {
      var prefs = The.Prefs;
      string Read(string key)
      {
        string value = null;
        prefs.Data.Strings?.TryGetValue(key, out value);
        if (value != null && prefs.GetStringAutoHash(key, null) != value)
          throw new InvalidOperationException("String cache mismatch");
        return value;
      }
      batch.Commit(Read, (k, v) => SetText(prefs, k, v), The.SaveGlobalSettings);
    }

    internal static void Commit(PreferenceBatch<bool?> batch, Action save = null)
    {
      var prefs = The.Prefs;
      bool? Read(string key)
      {
        bool? value = prefs.Data.Bools != null && prefs.Data.Bools.TryGetValue(key, out var flag) ? flag : null;
        // Core caches even the supplied default on misses. Never probe an absent flag.
        if (value.HasValue && prefs.GetBoolAutoHash(key, !value.Value) != value.Value)
          throw new InvalidOperationException("Boolean cache mismatch");
        return value;
      }
      batch.Commit(Read, (k, v) => { if (v.HasValue) prefs.SetBool(k, v.Value); else prefs.UnsetBool(k); },
        save ?? The.SaveGlobalSettings);
    }

    internal static void Reset(string tab, bool all, bool counts)
    {
      var prefs = The.Prefs;
      var flags = new PreferenceBatch<bool?>();
      var strings = new PreferenceBatch<string>();
      void Clear(string prefix)
      {
        if (prefix == HeadingState.FoldPrefix)
        {
          if (prefs.Data.Bools != null)
            foreach (var k in prefs.Data.Bools.Keys.Where(k => k.StartsWith(prefix, StringComparison.Ordinal)))
              flags.Put(k, null);
        }
        else if (prefs.Data.Strings != null)
          foreach (var k in prefs.Data.Strings.Keys.Where(k => all ? k.StartsWith(prefix, StringComparison.Ordinal) : k == prefix))
            strings.Put(k, null);
      }
      if (counts)
        LayoutActions.ResetCounts(k => flags.Put(k, null));
      else
        LayoutActions.ResetLayout(tab, all, prefs.Data.Bools?.Keys, Clear, k => flags.Put(k, null));
      if (flags.Count == 0)
        Commit(strings);
      else if (strings.Count == 0)
        Commit(flags);
      else
        Commit(flags, () => Commit(strings));
    }
  }
}
