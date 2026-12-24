using System;
using System.Collections.Generic;

namespace Game.Systems.StarWarsOverhaul
{
  internal static class ConstructionPolicy
  {
    internal static bool Allows(StartingProfile profile, string id) =>
      profile == null || profile.IsDefault || profile.AllowsSection(FactionIdentity.Section(id));

    // Exact folder names only. Always retain the native Default fallback.
    internal static List<string> Hulls(StartingProfile profile,List<string> source)
    {
      if (profile==null || profile.IsDefault || source==null) return source;
      return source.FindAll(name => profile.AllowsSection(HullSection(name)));
    }

    static int HullSection(string name)
    {
      switch(name)
      {
        case "Armored": case "Bulkhead": return 1;
        case "Gungan": case "GunganArmored": case "GunganBulkhead": return 2;
        case "SithOrder": case "SithOrderArmored": case "SithOrderBulkhead": return 3;
        case "Kaminoan": case "KaminoanArmored": case "KaminoanBulkhead": return 4;
        case "Naboo": case "NabooArmored": case "NabooBulkhead": return 5;
        case "Genosian": case "GenosianArmored": case "GenosianBulkhead": return 6;
        default: return 0;
      }
    }
    // Core may return its cached list, including AvailableParams itself in instant mode.
    internal static List<T> Filter<T>(StartingProfile profile, List<T> source, Func<T,string> identifier)
    {
      if (source == null || profile == null || profile.IsDefault) return source;
      List<T> copy = null;
      for (int i=0; i<source.Count; i++)
      {
        if (Allows(profile, identifier(source[i]))) copy?.Add(source[i]);
        else if (copy == null) copy = source.GetRange(0,i);
      }
      return copy ?? source;
    }
  }
}
