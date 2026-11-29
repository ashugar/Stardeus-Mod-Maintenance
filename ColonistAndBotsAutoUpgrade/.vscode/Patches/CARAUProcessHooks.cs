using System;
using System.Runtime.CompilerServices;
using AutoUtilitiesModFramework;
using Game.Components;
using Game.Data;
using Game.Systems.BodyParts;
using Game.Systems.Creatures;
using Game.Systems.Creatures.Surgeries;
using Game.Systems.Items;
using Game.Systems.UIUX;
using HarmonyLib;
using KL.Randomness;
using UnityEngine;

namespace ColonistAndBotsAutoUpgrade.Patches
{
    internal static class CARAUProcessHooks
    {
        private static class DeclarationCache
        {
            internal static ProcessHookGroup Group;
        }

        private static bool restartRequired;

        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static bool EnsureInstalled()
        {
            if (restartRequired)
            {
                return false;
            }

            bool enteredEnsure = false;
            try
            {
                var declaration = Group;
                enteredEnsure = true;
                var result = AutoUtilitiesApi.EnsureProcessHooks(declaration);
                if (result.Success)
                {
                    return true;
                }

                restartRequired = result.RestartRequired;
                var restart = restartRequired ? " Restart Stardeus before continuing." : "";
                Debug.LogError($"CARAU process hooks: {result.Status}: {result.Message}{restart}");
            }
            catch (Exception ex)
            {
                restartRequired = enteredEnsure;
                var restart = restartRequired ? " Restart Stardeus before continuing." : "";
                Debug.LogError($"CARAU could not initialize process hooks: {ex}{restart}");
            }
            return false;
        }

        private static ProcessHookGroup Group => DeclarationCache.Group ??= new ProcessHookGroup(
            "ColonistAndBotsAutoUpgrade",
            "OperationTracking",
            "jleas.ColonistAndBotsAutoUpgrade.SurgeryOutcomeTracking",
            new[]
            {
                Declare(typeof(SurgeryUtils), nameof(SurgeryUtils.ApplySurgicalOpFailure),
                    typeof(CARAUSurgeryOutcomePatch), FrameworkHookKind.Postfix,
                    typeof(Rng), typeof(BeingData), typeof(BodyPartDef),
                    typeof(BodyPartState), typeof(BodyPartSlot), typeof(bool),
                    typeof(SurgicalOpType), typeof(string)),
                Declare(typeof(BodyPartSlot), nameof(BodyPartSlot.TransferMindAfterPartRemoval),
                    typeof(CARAUCoreMindTransferPatch), FrameworkHookKind.Prefix,
                    typeof(GameState), typeof(ObjData)),
                Declare(typeof(BodyModSpotComp), "PerformActionOnBodyPartSlot",
                    typeof(CARAUOperatorlessHubPatch), FrameworkHookKind.Prefix,
                    typeof(BodyPartSlot), typeof(SurgicalOpType),
                    typeof(SurgicalOpFailureType).MakeByRefType(), typeof(string).MakeByRefType()),
                Declare(typeof(HackAction), "CanHack",
                    typeof(CARAUEnemyConversionHackGuardPatch), FrameworkHookKind.Postfix,
                    typeof(GameState), typeof(Being))
            });

        private static ProcessHookPatch Declare(
            Type originalType, string originalName, Type patchType,
            FrameworkHookKind kind, params Type[] originalParameters)
        {
            var original = AccessTools.DeclaredMethod(
                originalType, originalName, originalParameters)
                ?? throw new MissingMethodException(originalType.FullName, originalName);
            var patchName = kind == FrameworkHookKind.Prefix ? "Prefix" : "Postfix";
            var patch = AccessTools.DeclaredMethod(patchType, patchName)
                ?? throw new MissingMethodException(patchType.FullName, patchName);
            return new ProcessHookPatch(original, patch, kind, Priority.Normal);
        }
    }
}
