using System;
using Game.Data;
using Game.Utils;
using KL.Utils;

namespace Game.Systems.StarWarsOverhaul
{
  internal static class StartingFactionLoader
  {
    // Called once at setup/config reload by the menu integration. No per-frame reads.
    internal static StartingFactionCatalog Load()
    {
      var profiles = The.ModLoader.LoadObjects<StartingFactionFile>("Config/StarWarsOverhaul/StartingFactions");
      var population = The.ModLoader.LoadObjects<PopulationRules>("Config/StarWarsOverhaul/Population");
      if (profiles.Count != 1 || population.Count != 1 || population[0]?.Id != "SWOPopulation")
        throw new InvalidOperationException("Expected one SWO starting faction and population configuration");
      return new StartingFactionCatalog(profiles[0], population[0].Families);
    }
  }
}
