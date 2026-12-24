using System;
using System.Collections.Generic;
using System.Reflection;
using Game.Data;
using Game.Tools;
using Game.Systems.Crafting;
using HarmonyLib;

namespace Game.Systems.StarWarsOverhaul
{
  internal static class FactionCrafting
  {
    private static object declaration;

    internal static void Register()
    {
      var target = AccessTools.DeclaredMethod(typeof(MultiCrafterUI),
        nameof(MultiCrafterUI.GetCraftableItems), Type.EmptyTypes);
      var state = AccessTools.DeclaredField(typeof(MultiCrafterUI), "S");
      var paste=AccessTools.DeclaredMethod(typeof(ToolCopyConfig),"CopyToCopyable",new[]{typeof(List<ICopyableComp>)});
      if (paste?.ReturnType!=typeof(bool) || AccessTools.DeclaredField(typeof(ToolCopyConfig),"activeCopyable")?.FieldType!=typeof(ICopyableComp)
          || target?.ReturnType != typeof(List<Craftable>) || state?.FieldType != typeof(GameState)
          || !ProcessHookLifecycle.Ensure(ref declaration, "FactionCrafting",
            "jleas.stardeus.starwarsoverhaul.factioncrafting",
            new MethodBase[] { target, paste },
            new[] { AccessTools.DeclaredMethod(typeof(FactionCrafting), nameof(FilterChoices)), AccessTools.DeclaredMethod(typeof(FactionCrafting),nameof(Paste)) },
            new[] { false, true }))
        throw new InvalidOperationException("Faction crafting choices unavailable");
    }

    // Reject a mixed paste atomically before Core removes any destination orders.
    // Relocation and replacement use CopyConfigTo directly and retain their existing work.
    static bool Paste(GameState ___S, ICopyableComp ___activeCopyable, ref bool __result)
    {
      if (!(___activeCopyable is MultiCrafterComp crafter) || ___S == null || ProcessHookLifecycle.RestartRequired) return true;
      var orders = crafter.Orders;
      if (orders == null) return true;
      var profile = FactionConstruction.For(___S);
      foreach (var order in orders)
      {
        var recipe = order?.Demand?.Craftable;
        var product = recipe?.ProductDefId;
        if (!FactionEquipment.Allows(___S, product) || !BiologicalManufacturing.Allows(profile, product)
            || (BiologicalManufacturing.Applies(product) && (recipe.ProductDef == null
                || ___S.Research == null || !___S.Research.IsDefUnlocked(recipe.ProductDef))))
        {
          __result = false;
          return false;
        }
      }
      return true;
    }

    // Both Core production pickers use this cache. Copy only on exclusion.
    // StartProducing is also used by relocation, whose callers require a real order.
    private static void FilterChoices(GameState ___S, ref List<Craftable> __result)
    {
      if (__result == null) return;
      var profile = FactionConstruction.For(___S);
      if (profile == null && !FactionEquipment.Active(___S)) return;
      List<Craftable> visible = null;
      for (int i = 0; i < __result.Count; i++)
      {
        var recipe = __result[i];
        var product = recipe?.ProductDefId;
        if (!string.IsNullOrEmpty(product) && (!FactionEquipment.Allows(___S, product) || !BiologicalManufacturing.Allows(profile, product)))
        {
          if (visible == null) visible = __result.GetRange(0, i);
          continue;
        }
        visible?.Add(recipe);
      }
      if (visible != null) __result = visible;
    }
  }
}
