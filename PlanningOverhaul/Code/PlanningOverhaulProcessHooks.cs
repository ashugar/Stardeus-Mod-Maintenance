using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using AutoUtilitiesModFramework;
using Game.Constants;
using Game.Systems.Plan;
using Game.Tools;
using KL.Clock;
using UnityEngine;

namespace PlanningOverhaul;

internal static class PlanningOverhaulProcessHooks
{
    // Keep AUMF 1.5 symbols out of the initialization method so an older
    // installed framework can reject the four-argument handshake normally.
    [MethodImpl(MethodImplOptions.NoInlining)]
    internal static bool TryEnsure(string owner)
    {
        try
        {
            ProcessHookResult result = Ensure(owner);
            if (result.Success) return true;
            Debug.LogWarning("[Planning Overhaul] Process hooks unavailable ("
                + result.Status + "): " + result.Message
                + (result.RestartRequired ? " Restart Stardeus before continuing." : ""));
        }
        catch (Exception exception) when (exception is MissingMethodException
                || exception is ArgumentException || exception is AmbiguousMatchException)
        {
            Debug.LogWarning("[Planning Overhaul] Could not declare process hooks: "
                + exception.Message);
        }
        return false;
    }

    private static ProcessHookResult Ensure(string owner)
    {
        return AutoUtilitiesApi.EnsureProcessHooks(new ProcessHookGroup(
            PlanningOverhaulSys.ConsumerId, "Planning", owner, new[]
            {
                Describe(typeof(Clock), "SetSpeed", typeof(PlanningPlacementPausePatch), FrameworkHookKind.Prefix, typeof(ClockSpeed)),
                Describe(typeof(ToolPlaceTiles), "IsAbleToPlace", typeof(PlanningPlacementValidationPatch), FrameworkHookKind.Prefix, typeof(int), typeof(bool), typeof(bool)),
                Describe(typeof(ToolPlaceTiles), "PlaceTile", typeof(PlanningSinglePlacementPatch), FrameworkHookKind.Prefix, typeof(int), typeof(bool)),
                Describe(typeof(ToolPlaceTiles), "RemoveCurrentBuildTask", typeof(PlanningPreserveNativeBuildPatch), FrameworkHookKind.Prefix, typeof(int)),
                Describe(typeof(ToolPlaceTiles), "PlaceTiles", typeof(PlanningMultiplePlacementPatch), FrameworkHookKind.Prefix, typeof(List<int>)),
                Describe(typeof(ToolPlaceTiles), "OnHover", typeof(PlanningPlacementGhostRefreshPatch), FrameworkHookKind.Postfix, typeof(Vector2)),
                Describe(typeof(ToolPlan), "OnClickDown", typeof(PlanningPlanGestureStartPatch), FrameworkHookKind.Prefix, typeof(Vector2)),
                Describe(typeof(ToolPlan), "OnHover", typeof(PlanningPlanGhostRefreshPatch), FrameworkHookKind.Postfix, typeof(Vector2)),
                Describe(typeof(ToolPlan), "DrawAt", typeof(PlanningPlanDrawPatch), FrameworkHookKind.Prefix, typeof(int)),
                Describe(typeof(ToolPlan), "OnClickUp", typeof(PlanningPlanGestureEndPatch), FrameworkHookKind.Postfix, typeof(Vector2), typeof(Vector2), typeof(float)),
                Describe(typeof(ToolPlaceTiles), "Deactivate", typeof(PlanningPlacementEndPatch), FrameworkHookKind.Postfix),
                Describe(typeof(PlanningUI), "Show", typeof(PlanningUiEntryPatch), FrameworkHookKind.Postfix),
                Describe(typeof(PlanningSys), "PrepareCompute", typeof(PlanningExpandedRendererPalettePatch), FrameworkHookKind.Postfix),
                Describe(typeof(PlanningSys), "UpdateOverlayData", typeof(PlanningMultiTileGhostAlphaPatch), FrameworkHookKind.Postfix),
                Describe(typeof(ToolPlan), "GetColor", typeof(PlanningExpandedToolColorPatch), FrameworkHookKind.Prefix, typeof(int)),
            }));
    }

    private static ProcessHookPatch Describe(Type target, string name,
        Type patchType, FrameworkHookKind kind, params Type[] parameterTypes)
    {
        const BindingFlags flags = BindingFlags.DeclaredOnly | BindingFlags.Public
            | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
        MethodInfo original = target.GetMethod(name, flags, null, parameterTypes, null)
            ?? throw new MissingMethodException(target.FullName, name);
        string patchName = kind == FrameworkHookKind.Prefix ? "Prefix" : "Postfix";
        MethodInfo patch = patchType.GetMethod(patchName, flags)
            ?? throw new MissingMethodException(patchType.FullName, patchName);
        return new ProcessHookPatch(original, patch, kind);
    }
}
