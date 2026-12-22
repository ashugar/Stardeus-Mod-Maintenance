using System;
using System.Collections.Generic;

namespace Game.Systems.ConstructionSections
{
  // Stage first. A repeated key (e.g. reset then recolor) has just one pre-edit value.
  internal sealed class PreferenceBatch<T>
  {
    private readonly Dictionary<string, T> pending = new(StringComparer.Ordinal);
    private readonly List<string> keys = new();
    internal int Count => keys.Count;
    internal void Put(string key, T value)
    {
      if (key == null || !key.StartsWith("ConstructionSections.UI.", StringComparison.Ordinal))
        throw new ArgumentException("Outside CS preferences");
      if (!pending.ContainsKey(key))
        keys.Add(key);
      pending[key] = value;
    }

    internal void Commit(Func<string, T> read, Action<string, T> write, Action save)
    {
      if (keys.Count == 0)
        return;
      var originals = keys.ConvertAll(key => read(key));
      var equal = EqualityComparer<T>.Default;
      int done = 0;
      try
      {
        foreach (var key in keys)
        {
          done++; // A setting listener can throw after Core changed its data.
          write(key, pending[key]);
        }
        foreach (var key in keys)
          if (!equal.Equals(read(key), pending[key]))
            throw new InvalidOperationException("CS readback failed");
        save();
      }
      catch (Exception failure)
      {
        // Restore in reverse order and attempt every key even if one fails.
        // Keep the first rollback error alongside the original save failure.
        Exception secondary = null;
        for (int i = done - 1; i >= 0; i--)
          try
          {
            write(keys[i], originals[i]);
          }
          catch (Exception ex) { secondary ??= ex; }
        for (int i = 0; i < done; i++)
          try
          {
            if (!equal.Equals(read(keys[i]), originals[i]))
              secondary ??= new InvalidOperationException("CS rollback readback failed");
          }
          catch (Exception ex) { secondary ??= ex; }
        if (secondary != null)
          throw new AggregateException("CS rollback incomplete", failure, secondary);
        throw;
      }
    }
  }
}
