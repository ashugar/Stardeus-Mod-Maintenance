using System;
using System.Collections.Generic;
using System.Linq;
using Game.Data;
using Game.Systems.UIUX;
using Game.Tools;
using Game.Utils;
using KL.Utils;

namespace Game.Systems.StarWarsOverhaul
{
  internal static class SourceSections
  {
    internal static string HullLabel(string id)
    {
      switch(id)
      {
        case "Default": return "Galactic Empire";
        case "Armored": return "Galactic Empire Armored";
        case "Bulkhead": return "Galactic Empire Bulkhead";
        // Core stores the original folder IDs. Only the dropdown text changes.
        case "Genosian": return "StarWarsOverhaul.BuildMenu.Genosian".TOrNull() ?? "Geonosian";
        case "GenosianArmored": return "StarWarsOverhaul.Hull.GeonosianArmored".TOrNull() ?? "Geonosian Armored";
        case "GenosianBulkhead": return "StarWarsOverhaul.Hull.GeonosianBulkhead".TOrNull() ?? "Geonosian Bulkhead";
        default: return id;
      }
    }
  }
}

