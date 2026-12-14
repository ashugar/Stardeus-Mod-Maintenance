using System;
using System.Collections.Generic;
using System.Reflection;
using AutoUtilitiesModFramework;
using Game;
using Game.Components;
using Game.Data;
using Game.Utils;
using HarmonyLib;
using KL.Utils;

namespace AggressiveAutoConnectUpgrade;

internal static class NativeRestoreCleanup
{
    private const string RestoreKey = "ReconnectAfterBuild";
    private const string OwnerId = "AggressiveAutoConnectUpgrade.NativeRestoreCleanup";
    private static readonly MethodInfo Prefix = AccessTools.DeclaredMethod(
        typeof(NativeRestoreCleanup), nameof(BeforeRestore));
    private static readonly MethodInfo Postfix = AccessTools.DeclaredMethod(
        typeof(NativeRestoreCleanup), nameof(AfterRestore));
    private static readonly MethodInfo Remove = AccessTools.DeclaredMethod(
        typeof(ComponentData), nameof(ComponentData.RemoveIntSet), new[] { typeof(string) });
    private static readonly MethodInfo Save = AccessTools.DeclaredMethod(
        typeof(ElectricNodeComp), nameof(ElectricNodeComp.OnSave), Type.EmptyTypes);
    private static readonly MethodInfo Load = AccessTools.DeclaredMethod(
        typeof(ElectricNodeComp), "OnLoad", new[] { typeof(ComponentData) });

    internal static bool EnsureHooks(string consumerId)
    {
        try
        {
            MethodInfo original = AccessTools.DeclaredMethod(
                typeof(ElectricNodeComp), "TryRestoreConnections", Type.EmptyTypes);
            if (original == null || original.IsStatic || original.ReturnType != typeof(bool)
                || Prefix == null || Postfix == null || !HelpersAreUnpatched()
                || !NativeRestoreContract.Matches(original))
            {
                D.Warn("AACU skipped native electrical restore cleanup because the Core contract could not be verified.");
                return false;
            }

            var members = Harmony.GetPatchInfo(original);
            if (HasHooks(members) && !HasOnlyOwnHooks(members))
            {
                D.Warn("AACU skipped native electrical restore cleanup because another patch affects restoration.");
                return false;
            }

            var receipt = AutoUtilitiesApi.EnsureProcessHooks(new ProcessHookGroup(
                consumerId, "NativeRestoreCleanup", OwnerId, new[]
                {
                    new ProcessHookPatch(original, Prefix, FrameworkHookKind.Prefix),
                    new ProcessHookPatch(original, Postfix, FrameworkHookKind.Postfix)
                }));
            if (!receipt.Success)
            {
                D.Warn("AACU native electrical restore cleanup hook: {0}. {1}",
                    receipt.Status, receipt.Message);
                if (receipt.RestartRequired)
                {
                    D.Warn("Restart Stardeus before testing native electrical restore cleanup.");
                }
                return false;
            }

            return HasOnlyOwnHooks(Harmony.GetPatchInfo(original));
        }
        catch (Exception ex)
        {
            D.LogEx(ex, "AACU could not establish native electrical restore cleanup.");
            return false;
        }
    }

    private static bool HelpersAreUnpatched()
    {
        return Remove != null && Save != null && Load != null
            && !HasHooks(Harmony.GetPatchInfo(Remove))
            && !HasHooks(Harmony.GetPatchInfo(Save))
            && !HasHooks(Harmony.GetPatchInfo(Load));
    }

    private static bool HasHooks(Patches patches)
    {
        return patches != null && (patches.Prefixes.Count != 0
            || patches.Postfixes.Count != 0 || patches.Transpilers.Count != 0
            || patches.Finalizers.Count != 0);
    }

    private static bool HasOnlyOwnHooks(Patches patches)
    {
        return patches != null && patches.Prefixes.Count == 1
            && IsOwnHook(patches.Prefixes[0], Prefix)
            && patches.Postfixes.Count == 1 && IsOwnHook(patches.Postfixes[0], Postfix)
            && patches.Transpilers.Count == 0 && patches.Finalizers.Count == 0;
    }

    private static bool IsOwnHook(Patch patch, MethodInfo method)
    {
        return patch.owner == OwnerId && patch.PatchMethod == method
            && patch.priority == Priority.Normal
            && (patch.before?.Length ?? 0) == 0 && (patch.after?.Length ?? 0) == 0;
    }

    private static void BeforeRestore(ElectricNodeComp __instance,
        MethodBase __originalMethod, out RestoreAttempt __state)
    {
        __state = null;
        try
        {
            int[] pending = __instance.ConnectionsToRestore;
            ComponentData data = __instance.Data;
            Dictionary<string, int[]> sets = data?.IntSets;
            GameState world = __instance.S;
            if (pending == null || sets == null
                || !AggressiveAutoConnectSys.CanCleanNativeRestore(world)
                || !HasExpectedHooks(world, __originalMethod)
                || !sets.TryGetValue(RestoreKey, out int[] saved)
                || !ReferenceEquals(saved, pending))
            {
                return;
            }

            __state = new RestoreAttempt(__instance, world, data, sets, pending,
                (int[])pending.Clone());
        }
        catch (Exception ex)
        {
            D.LogEx(ex, "AACU skipped native electrical restore cleanup before restoration.");
        }
    }

    private static void AfterRestore(ElectricNodeComp __instance,
        MethodBase __originalMethod, bool __runOriginal, RestoreAttempt __state)
    {
        try
        {
            if (__state == null || !__runOriginal
                || !ReferenceEquals(__instance, __state.Node)
                || __instance.ConnectionsToRestore != null
                || !ReferenceEquals(__instance.S, __state.World)
                || !AggressiveAutoConnectSys.CanCleanNativeRestore(__state.World)
                || !HasExpectedHooks(__state.World, __originalMethod)
                || !ReferenceEquals(__instance.Data, __state.Data)
                || !ReferenceEquals(__state.Data.IntSets, __state.Sets)
                || !__state.Sets.TryGetValue(RestoreKey, out int[] saved)
                || !ReferenceEquals(saved, __state.Pending)
                || !SameValues(saved, __state.Values))
            {
                return;
            }

            __state.Data.RemoveIntSet(RestoreKey);
        }
        catch (Exception ex)
        {
            D.LogEx(ex, "AACU skipped native electrical restore cleanup after restoration.");
        }
    }

    private static bool HasExpectedHooks(GameState world, MethodBase original)
    {
        if (HelpersAreUnpatched() && HasOnlyOwnHooks(Harmony.GetPatchInfo(original)))
        {
            return true;
        }
        AggressiveAutoConnectSys.DisarmNativeRestoreCleanup(world);
        return false;
    }

    private static bool SameValues(int[] first, int[] second)
    {
        if (first == null || second == null || first.Length != second.Length)
        {
            return false;
        }

        for (int i = 0; i < first.Length; i++)
        {
            if (first[i] != second[i])
            {
                return false;
            }
        }
        return true;
    }

    private sealed class RestoreAttempt
    {
        internal readonly ElectricNodeComp Node;
        internal readonly GameState World;
        internal readonly ComponentData Data;
        internal readonly Dictionary<string, int[]> Sets;
        internal readonly int[] Pending;
        internal readonly int[] Values;

        internal RestoreAttempt(ElectricNodeComp node, GameState world, ComponentData data,
            Dictionary<string, int[]> sets, int[] pending, int[] values)
        {
            Node = node;
            World = world;
            Data = data;
            Sets = sets;
            Pending = pending;
            Values = values;
        }
    }
}
