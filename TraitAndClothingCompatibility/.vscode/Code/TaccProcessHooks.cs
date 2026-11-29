using System;
using System.Reflection;
using AutoUtilitiesModFramework;
using Game.Components;
using Game.Data;
using Game.Systems.AI;
using Game.Systems.Creatures;
using Game.Systems.Items;
using Game.Systems.Traits;
using KL.Utils;

namespace TraitAndClothingCompatibility {
    internal static class TaccProcessHooks {
        private static ProcessHookGroup group;

        internal static bool Ensure() {
            group ??= CreateGroup();
            ProcessHookResult result = AutoUtilitiesApi.EnsureProcessHooks(group);
            if (!result.Success) D.Log("[TACC] Process hooks unavailable: {0}. {1}", result.Status, result.Message);
            return result.Success;
        }

        private static ProcessHookGroup CreateGroup() {
            var executeParameters = new[] { typeof(GameState), typeof(AIAgentComp), typeof(AIGoal), typeof(long) };
            MethodInfo find = Original(typeof(AIActionFindEquipment), nameof(AIActionFindEquipment.Execute), executeParameters);
            MethodInfo findBest = Original(typeof(AIActionFindBestEquipment), nameof(AIActionFindBestEquipment.Execute), executeParameters);

            return new ProcessHookGroup(TaccSystem.ConsumerId, "TraitAndEquipment", TaccSystem.HarmonyId, new[] {
                Hook(Original(typeof(BeingTraits), nameof(BeingTraits.AddTrait), typeof(TraitDef)),
                    typeof(TraitAddedPatch), nameof(TraitAddedPatch.Postfix), FrameworkHookKind.Postfix),
                Hook(Original(typeof(BeingTraits), nameof(BeingTraits.RemoveTrait), typeof(TraitDef)),
                    typeof(TraitRemovedPatch), nameof(TraitRemovedPatch.Postfix), FrameworkHookKind.Postfix),
                Hook(find, typeof(EquipmentSearchScopePatch), nameof(EquipmentSearchScopePatch.Prefix), FrameworkHookKind.Prefix),
                Hook(find, typeof(EquipmentSearchScopePatch), nameof(EquipmentSearchScopePatch.Finalizer), FrameworkHookKind.Finalizer),
                Hook(findBest, typeof(EquipmentSearchScopePatch), nameof(EquipmentSearchScopePatch.Prefix), FrameworkHookKind.Prefix),
                Hook(findBest, typeof(EquipmentSearchScopePatch), nameof(EquipmentSearchScopePatch.Finalizer), FrameworkHookKind.Finalizer),
                Hook(Original(typeof(StorableObjComp), "get_" + nameof(StorableObjComp.IsForbidden)),
                    typeof(EquipmentSearchForbiddenGetterPatch), nameof(EquipmentSearchForbiddenGetterPatch.Postfix), FrameworkHookKind.Postfix),
                Hook(Original(typeof(InventoryItemSlot), nameof(InventoryItemSlot.BetterItem), typeof(ObjData), typeof(ObjData)),
                    typeof(MoodFirstEquipmentPatch), nameof(MoodFirstEquipmentPatch.Prefix), FrameworkHookKind.Prefix,
                    new[] { "ExpandedTraitsMod.Runtime.Bootstrap" }),
                Hook(Original(typeof(AINeedEquipment), nameof(AINeedEquipment.Tick), typeof(GameState), typeof(BeingData), typeof(long)),
                    typeof(ManagedEquipmentUrgencyPatch), nameof(ManagedEquipmentUrgencyPatch.Postfix), FrameworkHookKind.Postfix)
            });
        }

        private static MethodInfo Original(Type declaringType, string name, params Type[] parameters) =>
            declaringType.GetMethod(name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly,
                null, parameters, null) ?? throw new MissingMethodException(declaringType.FullName, name);

        private static ProcessHookPatch Hook(MethodInfo original, Type patchType, string patchName,
                FrameworkHookKind kind, string[] before = null) =>
            new ProcessHookPatch(original,
                patchType.GetMethod(patchName, BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.DeclaredOnly)
                    ?? throw new MissingMethodException(patchType.FullName, patchName),
                kind, priority: 400, before: before);
    }
}
