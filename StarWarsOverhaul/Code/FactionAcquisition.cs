using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Game.Data;
using Game.Systems.Trade;
using Game.Systems.UIUX;
using Game.Utils;
using HarmonyLib;

namespace Game.Systems.StarWarsOverhaul
{
  internal static class FactionAcquisition
  {
    static object declaration;

    internal static void Register()
    {
      try
      {
        var ui = typeof(TradeUI);
        var select = AccessTools.DeclaredMethod(ui, "ShowItemSelectContext", new[] {
          typeof(Lifetime), typeof(WGroup), typeof(List<TradeableItem>),
          typeof(Dictionary<TradeableItem, int>), typeof(bool) });
        var load = AccessTools.DeclaredMethod(ui, "LoadTheirItems", new[] { typeof(Lifetime), typeof(WGroup) });
        var execute = AccessTools.DeclaredMethod(ui, "Execute", Type.EmptyTypes);
        var buying = AccessTools.DeclaredField(ui, "Buying");
        if (select?.ReturnType != typeof(void) || select.IsStatic || execute?.ReturnType != typeof(void)
          || execute.IsStatic || load == null || AccessTools.DeclaredField(ui, "S")?.FieldType != typeof(GameState)
          || buying?.FieldType != typeof(Dictionary<TradeableItem, int>)
          || PatchProcessor.GetOriginalInstructions(load).Count(i => i.Calls(select)) != 1
          || !PatchProcessor.GetOriginalInstructions(load).Any(i => i.LoadsField(buying))
          || !PatchProcessor.GetOriginalInstructions(execute).Any(i => i.LoadsField(buying)))
          throw new InvalidOperationException("Unsupported TradeUI purchase path");
        ProcessHookLifecycle.Ensure(ref declaration, "FactionAcquisition",
          "jleas.stardeus.starwarsoverhaul.factionacquisition",
          new MethodBase[] { select, execute }, new[] {
            AccessTools.Method(typeof(FactionAcquisition), nameof(FilterOffers)),
            AccessTools.Method(typeof(FactionAcquisition), nameof(CheckBasket)) }, new[] { true, true });
      }
      catch (Exception error)
      {
        ProcessHookLifecycle.SafeWarn("[StarWarsOverhaul] Trade restrictions unavailable: " + error.Message);
      }
    }

    static bool Allowed(GameState state, TradeableItem item)
    {
      var id = item?.MarketItem?.Def?.Id;
      return string.IsNullOrEmpty(id) || FactionEquipment.Allows(state, id);
    }

    // Core passes Trader.Inventory directly. Keep its records and object identities intact.
    static void FilterOffers(TradeUI __instance, GameState ___S, ref List<TradeableItem> __2,
      Dictionary<TradeableItem, int> __3, bool __4)
    {
      if (!__4 || !FactionEquipment.Active(___S) || __2 == null || !ReferenceEquals(__3, __instance.Buying)) return;
      __2 = __2.FindAll(item => Allowed(___S, item));
    }

    // Refuse a stale basket as a whole before Core can process either side of the exchange.
    static bool CheckBasket(TradeUI __instance, GameState ___S)
    {
      if (!FactionEquipment.Active(___S)) return true;
      foreach (var entry in __instance.Buying)
        if (entry.Value > 0 && !Allowed(___S, entry.Key))
        {
          ___S.Sig.ShowErrorMessage.Send(Game.Constants.T.AdjIncompatible);
          return false;
        }
      return true;
    }
  }
}
