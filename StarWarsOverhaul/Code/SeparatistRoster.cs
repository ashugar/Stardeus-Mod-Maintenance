using System;
using System.Linq;
using Game.Systems.Creatures;
using KL.Randomness;

namespace Game.Systems.StarWarsOverhaul
{
  // No saved indices. Existing minds and occupied arrays are never rerolled.
  internal static class SeparatistRoster
  {
    static readonly string[] ids={"ASPGeneralPurposeDroid","PitDroid","BDSeriesDroid","B1BattleDroid","BXCommandoDroid"};
    internal static Species Droid(string id)=>Species.Known.Values.Single(s=>s.Id==id && !s.IsPet && !s.IsBiological);
    internal static Species[] Resolve()=>ids.Select(Droid).ToArray();
    internal static Species Choose(Species[] roster,int index,Rng rng)
    {
      // Keep the first five slots in support-first order, vary the rest on each roll.
      return roster[index>=0 && index<roster.Length ? index : rng.Range(0,roster.Length)];
    }
  }
}
