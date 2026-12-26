using System;
using System.Collections.Generic;

namespace Game.Systems.StarWarsOverhaul
{
  // Per-world snapshots. Input weights are relative to the Human entry alone.
  internal sealed class NpcWeights<T> where T:class
  {
    readonly Dictionary<string,Dictionary<T,double>> rows =
      new Dictionary<string,Dictionary<T,double>>(StringComparer.Ordinal);
    readonly T human;

    internal NpcWeights(StartingFactionCatalog catalog, Func<string,T> resolve)
    {
      human=resolve("Human") ?? throw new InvalidOperationException("missing Human");
      foreach(string id in new[]{"RebelAlliance","TradeFederation","GalacticRepublic","HuttCartel","SalvagersGuild"})
      {
        var profile=catalog.Resolve(id);
        var row=new Dictionary<T,double>();
        double total=0;
        foreach(var family in profile.Families)
        {
          var variants=catalog.Variants[family];
          var part=profile.FamilyShare(family)/variants.Length;
          if(!(part>0 && part<=1)) throw new InvalidOperationException("invalid NPC family "+family);
          foreach(string variant in variants)
          {
            var key=resolve(variant) ?? throw new InvalidOperationException("missing NPC species "+variant);
            row.Add(key,part);
            total+=part;
          }
        }
        if(!row.ContainsKey(human) || Math.Abs(total-1)>1e-9)
          throw new InvalidOperationException("incomplete NPC roster "+id);
        rows.Add(profile.CoreId,row);
      }
    }

    internal bool Apply(string coreId, Dictionary<T,float> pool, HashSet<T> except, bool flyingOnly)
    {
      if(flyingOnly || coreId==null || pool==null || !rows.TryGetValue(coreId,out var row) ||
         !pool.TryGetValue(human,out float original) || !(original>0) || float.IsInfinity(original))
        return false;
      // Validate all additions before touching the caller's pool. Leave unrelated
      // entries and any weight already supplied by a peer for the same species.
      var changes=new Dictionary<T,float>(row.Count,pool.Comparer);
      foreach(var entry in row)
      {
        if(except!=null && except.Contains(entry.Key)) return false;
        float existing=0;
        if(!row.Comparer.Equals(entry.Key,human)) pool.TryGetValue(entry.Key,out existing);
        float delta=(float)(original*entry.Value);
        float next=existing+delta;
        if(!(existing>=0) || !(delta>0) || float.IsInfinity(next) || changes.ContainsKey(entry.Key)) return false;
        changes.Add(entry.Key,next);
      }
      foreach(var change in changes) pool[change.Key]=change.Value;
      return true;
    }
  }
}
