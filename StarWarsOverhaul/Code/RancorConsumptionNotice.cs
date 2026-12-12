using System;
using Game.Data;
using Game.Systems.Creatures;
using Game.Utils;

namespace Game.Systems.StarWarsOverhaul
{
  // Called once only after native elimination succeeds. This helper owns no
  // entity references or repeat timers, and cannot change consumption outcome.
  internal static class RancorConsumptionNotice
  {
    internal static void Record(GameState state, BeingData predator, BeingData prey)
    {
      if (state == null || predator == null || prey == null) return;
      string preyName;
      string predatorName;
      try
      {
        preyName = Texts.LinkToBeing(prey);
        predatorName = Texts.LinkToBeing(predator);
      }
      catch (Exception e)
      {
        ProcessHookLifecycle.SafeWarn("[StarWarsOverhaul] Rancor consumption notification names unavailable: " + e.GetBaseException().Message);
        return;
      }
      // Reporting failures must never turn an already committed elimination into
      // a consumption failure, or prevent the other reporting channel running.
      try
      {
        var line="StarWarsOverhaul.RancorConsumedPetLog".T().F(preyName);
        if(predator.Being!=null) state.Sys.Log.AddLine(predator.Being,line,true);
        else state.Sys.Log.AddLine(predator,line);
      }
      catch (Exception e)
      {
        ProcessHookLifecycle.SafeWarn("[StarWarsOverhaul] Rancor consumption log unavailable: " + e.GetBaseException().Message);
      }
      try
      {
        state.Sig.ShowFanfare.Send(Texts.Red("StarWarsOverhaul.RancorConsumedPetFanfare".T().F(predatorName, preyName)));
      }
      catch (Exception e)
      {
        ProcessHookLifecycle.SafeWarn("[StarWarsOverhaul] Rancor consumption fanfare unavailable: " + e.GetBaseException().Message);
      }
    }
  }
}
