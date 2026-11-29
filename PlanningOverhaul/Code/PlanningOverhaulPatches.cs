using System;
using System.Collections.Generic;
using System.Reflection;
using Game.Constants;
using Game.Data;
using Game.Systems.Plan;
using Game.Systems.UIUX;
using Game.Tools;
using Game.Utils;
using HarmonyLib;
using KL.Clock;
using KL.Utils;
using UnityEngine;

namespace PlanningOverhaul;

internal static class PlanningPlacementPausePatch
{
    private static void Prefix(Clock __instance, ref ClockSpeed newSpeed)
    {
        if (PlanningOverhaulSys.HookSystemForClock(__instance)?.CaptureActive == true
                && newSpeed != ClockSpeed.Stopped)
            newSpeed = ClockSpeed.Stopped;
    }
}

internal static class PlanningPlacementValidationPatch
{
    private static bool Prefix(GameState ___S, ref bool __result)
    {
        PlanningOverhaulSys system = PlanningOverhaulSys.HookSystemForWorld(___S);
        if (system?.CaptureActive != true || system.NativeRelocationActive) return true;
        __result = true;
        return false;
    }
}

internal static class PlanningSinglePlacementPatch
{
    private static bool Prefix(ToolPlaceTiles __instance, GameState ___S, int pos,
        ref bool ___justPlacedTile)
    {
        PlanningOverhaulSys system = PlanningOverhaulSys.HookSystemForWorld(___S);
        if (system?.CaptureActive != true || system.NativeRelocationActive) return true;
        system.CapturePlacement(__instance, new[] { pos });
        // Prevent ToolPlaceTiles.OnClickUp from interpreting this planned click
        // as a request to cancel an unfinished native construction order.
        ___justPlacedTile = true;
        return false;
    }
}

internal static class PlanningPreserveNativeBuildPatch
{
    private static bool Prefix(GameState ___S, ref bool __result)
    {
        PlanningOverhaulSys system = PlanningOverhaulSys.HookSystemForWorld(___S);
        if (system?.CaptureActive != true || system.NativeRelocationActive) return true;
        __result = false;
        return false;
    }
}

internal static class PlanningMultiplePlacementPatch
{
    private static bool Prefix(ToolPlaceTiles __instance, GameState ___S, List<int> pos)
    {
        PlanningOverhaulSys system = PlanningOverhaulSys.HookSystemForWorld(___S);
        if (system?.CaptureActive != true || system.NativeRelocationActive) return true;
        system.CapturePlacement(__instance, pos);
        return false;
    }
}

internal static class PlanningPlacementGhostRefreshPatch
{
    private static void Postfix(GameState ___S, Vector2 coords)
    {
        PlanningOverhaulSys.HookSystemForWorld(___S)?.RefreshGhostAt(coords);
    }
}

internal static class PlanningPlanGestureStartPatch
{
    private static void Prefix(GameState ___S, string ___mode)
    {
        PlanningOverhaulSys.HookSystemForWorld(___S)?.OnPlanToolClickDown(___mode);
    }
}

internal static class PlanningPlanGhostRefreshPatch
{
    private static void Postfix(GameState ___S, Vector2 coords)
    {
        PlanningOverhaulSys.HookSystemForWorld(___S)?.RefreshGhostAt(coords);
    }
}

internal static class PlanningPlanDrawPatch
{
    private static bool Prefix(GameState ___S, int pos, string ___mode)
    {
        return PlanningOverhaulSys.HookSystemForWorld(___S)?.OnPlanToolDrawAt(___mode, pos) != true;
    }
}

internal static class PlanningPlanGestureEndPatch
{
    private static void Postfix(GameState ___S, string ___mode)
    {
        PlanningOverhaulSys.HookSystemForWorld(___S)?.OnPlanToolClickUp(___mode);
    }
}

internal static class PlanningPlacementEndPatch
{
    private static void Postfix(GameState ___S)
    {
        PlanningOverhaulSys.HookSystemForWorld(___S)?.EndCapture("Building placement closed. Your construction plan was preserved.");
    }
}

internal static class PlanningUiEntryPatch
{
    private static readonly FieldInfo LifetimeField = AccessTools.Field(typeof(PlanningUI), "lifetime");
    private static readonly FieldInfo WidgetField = AccessTools.Field(typeof(PlanningUI), "widget");

    private static void Postfix(PlanningUI __instance, GameState ___S)
    {
        PlanningOverhaulSys system = PlanningOverhaulSys.HookSystemForWorld(___S);
        if (system == null) return;
        try
        {
            var lifetime = LifetimeField?.GetValue(__instance) as Lifetime;
            var widget = WidgetField?.GetValue(__instance) as WPanel;
            if (lifetime == null || widget?.Content?.Container == null) return;
            WContentBlock block = UISpawn.Block(lifetime, widget.Content,
                widget.Content.Container.childCount);
            WButtonIconText2 button = UISpawn.Widget<WButtonIconText2>(lifetime,
                UIPrefabId.WContent2Button, block.Container, 0);
            var owner = new WeakReference<PlanningOverhaulSys>(system);
            button.Load(IconId.WPlanning, "Construction Plan", "Rooms, upgrades, and Pulse Wave",
                () =>
                {
                    if (owner.TryGetTarget(out PlanningOverhaulSys expected)
                            && ReferenceEquals(expected,
                                PlanningOverhaulSys.HookSystemForWorld(expected.S)))
                        expected.ToggleUi();
                });
        }
        catch (Exception ex)
        {
            D.LogEx(ex, "Planning Overhaul could not add its Planning-window button");
        }
    }
}
