using System;
using System.Reflection;
using AutoUtilitiesModFramework;
using Game.Components;
using Game.Data;
using Game.Systems.Items;
using Game.Systems.UIUX;
using Game.UI;
using KL.Utils;
using UnityEngine;

namespace Game.Systems.IntelligentRecycling {
    public sealed partial class IntelligentRecyclingSys {
        private static ProcessHookGroup eventHookGroup;
        private bool eventHooksReady;

        private bool EnsureEventHooks() {
            try {
                eventHookGroup ??= CreateEventHookGroup();
                ProcessHookResult result =
                    AutoUtilitiesApi.EnsureProcessHooks(eventHookGroup);
                if (result.Success) {
                    return true;
                }
                D.Warn("[Intelligent Recycling] Event hooks unavailable: "
                    + result.Status + ". " + result.Message);
            } catch (Exception ex) {
                D.LogEx(ex, "[Intelligent Recycling] Could not declare event hooks.");
            }
            return false;
        }

        private static ProcessHookGroup CreateEventHookGroup() {
            Type events = typeof(IntelligentRecyclingEventPatches);
            return new ProcessHookGroup(ConsumerId, "Events", HarmonyId,
                new[] {
                    EventPostfix(typeof(Objs), nameof(Objs.Create),
                        new[] { typeof(Vector2), typeof(ObjData), typeof(bool) },
                        events, "AfterCreateFromData"),
                    EventPostfix(typeof(Objs), nameof(Objs.Create),
                        new[] { typeof(Vector2), typeof(Def), typeof(bool) },
                        events, "AfterCreateFromDefinition"),
                    EventPostfix(typeof(Entity), nameof(Entity.SetCarrier),
                        new[] { typeof(Being) }, events, "AfterCarrierChanged"),
                    EventPostfix(typeof(DisposerComp), "set_PartQualityThreshold",
                        new[] { typeof(float) }, events,
                        "AfterProcessorThresholdChanged"),
                    EventPostfix(typeof(DisposerComp), nameof(DisposerComp.CopyConfigTo),
                        new[] { typeof(ICopyableComp) }, events,
                        "AfterProcessorConfigurationCopied"),
                    EventPostfix(typeof(StorageCapsuleComp), nameof(StorageCapsuleComp.Open),
                        new[] { typeof(Being) }, events, "AfterStorageCapsuleOpened"),
                    EventPostfix(typeof(QuestPackageComp), nameof(QuestPackageComp.Open),
                        new[] { typeof(Being) }, events, "AfterSafeBoxOpened"),
                    EventPostfix(typeof(HullpiercerComp), nameof(HullpiercerComp.Open),
                        Type.EmptyTypes, events, "AfterHullpiercerOpened"),
                    EventPostfix(typeof(StasisPodComp), nameof(StasisPodComp.Open),
                        Type.EmptyTypes, events, "AfterStasisPodOpened"),
                    EventPostfix(typeof(BreachCapsuleComp), "StartRaid",
                        Type.EmptyTypes, events, "AfterBreachCapsuleRaidStarted"),
                    EventPostfix(typeof(ShuttleComp), nameof(ShuttleComp.Hide),
                        new[] { typeof(bool) }, events, "AfterShuttleHidden"),
                    EventPostfix(typeof(DisposerTab), nameof(DisposerTab.LoadContent),
                        new[] { typeof(WGroup) },
                        typeof(IntelligentRecyclingProcessorThresholdUi),
                        "AfterLoadContent")
                });
        }

        private static ProcessHookPatch EventPostfix(Type originalType,
                string originalName, Type[] parameterTypes, Type patchType,
                string patchName) {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Static
                | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            MethodInfo original = originalType.GetMethod(originalName, flags,
                null, parameterTypes, null);
            MethodInfo patch = patchType.GetMethod(patchName,
                BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
            return new ProcessHookPatch(original, patch, FrameworkHookKind.Postfix);
        }

        private bool IsEventWorldReady(GameState state) {
            return eventHooksReady && ReferenceEquals(activeInstance, this)
                && state != null && ReferenceEquals(state, S)
                && ReferenceEquals(state, loadedState);
        }

        internal static bool CanHandleEvent(GameState state) {
            return activeInstance?.IsEventWorldReady(state) == true;
        }

        internal static void RequestEventScan(GameState state) {
            IntelligentRecyclingSys system = activeInstance;
            if (system?.IsEventWorldReady(state) == true) {
                system.RequestScan();
            }
        }

        internal static void RequestEventScan(Obj obj) {
            IntelligentRecyclingSys system = activeInstance;
            if (system?.IsEventWorldReady(obj?.S) == true) {
                system.RequestObjectScan(obj);
            }
        }

        internal static void NotifyProcessorThresholdChanged(DisposerComp disposer) {
            IntelligentRecyclingSys system = activeInstance;
            if (system?.IsEventWorldReady(disposer?.S) == true) {
                system.OnProcessorThresholdChanged(disposer);
            }
        }
    }
}
