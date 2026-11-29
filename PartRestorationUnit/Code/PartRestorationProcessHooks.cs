using System;
using System.Reflection;
using AutoUtilitiesModFramework;
using Game.Components;
using Game.Systems.Nanobots;
using HarmonyLib;
using KL.Utils;

namespace Game.Systems.PartRestoration {
    // Process membership is independent of world ownership and readiness.
    // No world object or callback is retained by this declaration.
    internal static class PartRestorationProcessHooks {
        private static ProcessHookGroup group;
        private static bool healthy;
        private static bool restartRequired;
        private static string statusText = "Not initialized.";

        internal static bool Healthy => healthy;
        internal static bool RestartRequired => restartRequired;
        internal static string StatusText => statusText;

        internal static bool Install() {
            healthy = false;
            if (restartRequired) {
                ReportStatus();
                return false;
            }
            bool enteredEnsure = false;
            try {
                if (!PartRestorationNanobotHauling.BindingsAvailable) {
                    statusText = "Native Nanobot hauling bindings are unavailable. "
                        + "Installation was not attempted.";
                    ReportStatus();
                    return false;
                }
                // Re-resolve exact native signatures on every initialization;
                // retained membership does not establish current compatibility.
                var tick = Original("OnTick", typeof(void), typeof(long));
                Type workItem = typeof(NanobotSys).Assembly.GetType(
                    "Game.Systems.Nanobots.INanobotWorkItem", false);
                if (workItem == null || !workItem.IsInterface) {
                    throw new MissingMemberException("Native Nanobot work-item contract is unavailable.");
                }
                var work = Original("PerformWorkOn", typeof(void),
                    typeof(long), workItem, typeof(NanobotHiveComp));
                var progress = Original("OnTickProgress", typeof(void), typeof(float));
                var save = Original(nameof(NanobotSys.Save), typeof(ComponentData));
                var load = Original(nameof(NanobotSys.Load), typeof(void), typeof(ComponentData));
                var unload = Original(nameof(NanobotSys.Unload), typeof(void));
                if (group == null) {
                    group = new ProcessHookGroup(
                        PartRestorationUnitSys.ConsumerId, "NanobotDelivery",
                        PartRestorationUnitSys.HarmonyId, new[] {
                            Declaration(tick, typeof(NanobotSysOnTickPartRestorationPatch),
                                "Prefix", FrameworkHookKind.Prefix, HarmonyLib.Priority.Last,
                                typeof(NanobotSys)),
                            Declaration(tick, typeof(NanobotSysOnTickPartRestorationPatch),
                                "Postfix", FrameworkHookKind.Postfix, HarmonyLib.Priority.Last,
                                typeof(NanobotSys), typeof(long)),
                            Declaration(work, typeof(NanobotSysPerformWorkOnPartRestorationPatch),
                                "Prefix", FrameworkHookKind.Prefix, HarmonyLib.Priority.First,
                                typeof(NanobotSys), typeof(NanobotHiveComp)),
                            Declaration(progress, typeof(NanobotSysOnTickProgressPartRestorationPatch),
                                "Postfix", FrameworkHookKind.Postfix, HarmonyLib.Priority.Last,
                                typeof(NanobotSys)),
                            Declaration(save, typeof(NanobotSysSavePartRestorationPatch),
                                "Postfix", FrameworkHookKind.Postfix, 400,
                                typeof(NanobotSys), typeof(ComponentData).MakeByRefType()),
                            Declaration(load, typeof(NanobotSysLoadPartRestorationPatch),
                                "Postfix", FrameworkHookKind.Postfix, 400,
                                typeof(NanobotSys), typeof(ComponentData)),
                            Declaration(unload, typeof(NanobotSysUnloadPartRestorationPatch),
                                "Prefix", FrameworkHookKind.Prefix, 400,
                                typeof(NanobotSys))
                        });
                }
                enteredEnsure = true;
                ProcessHookResult result = AutoUtilitiesApi.EnsureProcessHooks(group);
                healthy = result.Success;
                restartRequired = result.RestartRequired;
                statusText = result.Status + ": " + result.Message;
                if (restartRequired) {
                    statusText += " Restart Stardeus before continuing tests.";
                }
                ReportStatus();
                return healthy;
            } catch (Exception ex) {
                // A thrown mutation cannot certify executable rollback. Do not
                // retry or bypass the framework through direct patching.
                restartRequired = enteredEnsure;
                statusText = "Hook setup could not be verified ("
                    + ex.GetType().Name + ")."
                    + (enteredEnsure
                        ? " Restart Stardeus before continuing tests."
                        : " Installation was not attempted.");
                ReportStatus();
                return false;
            }
        }

        private static MethodInfo Original(string name, Type result,
                params Type[] parameters) {
            MethodInfo method = AccessTools.DeclaredMethod(
                typeof(NanobotSys), name, parameters);
            if (method == null || method.IsStatic || method.ReturnType != result
                    || method.DeclaringType != typeof(NanobotSys)) {
                throw new MissingMethodException(typeof(NanobotSys).FullName, name);
            }
            return method;
        }

        private static ProcessHookPatch Declaration(MethodInfo original,
                Type patchType, string name, FrameworkHookKind kind,
                int priority, params Type[] parameters) {
            MethodInfo patch = AccessTools.DeclaredMethod(patchType, name, parameters);
            if (patch == null || !patch.IsStatic || patch.DeclaringType != patchType) {
                throw new MissingMethodException(patchType.FullName, name);
            }
            return new ProcessHookPatch(original, patch, kind, priority);
        }

        private static void ReportStatus() {
            try {
                D.Warn("[Part Restoration Unit] Nanobot delivery hooks: " + statusText);
            } catch { /* Diagnostics cannot alter hook health or trigger retries. */ }
        }
    }

    internal static class NanobotSysOnTickPartRestorationPatch {
        private static void Prefix(NanobotSys __instance) {
            if (!PartRestorationUnitSys.OwnsNanobotSystem(__instance, true)) {
                return;
            }
            try {
                PartRestorationNanobotHauling.BeginCoreTick(__instance.S);
            } catch (Exception ex) {
                PartRestorationNanobotHauling.DisableForSession(
                    __instance.S, ex, "Nanobot tick setup");
            }
        }

        private static void Postfix(NanobotSys __instance, long ticks) {
            if (!PartRestorationUnitSys.OwnsNanobotSystem(__instance, true)) {
                return;
            }
            try {
                PartRestorationNanobotHauling.OnNanobotTick(__instance, ticks);
            } catch (Exception ex) {
                PartRestorationNanobotHauling.DisableForSession(
                    __instance.S, ex, "Nanobot work assignment");
            }
        }
    }

    internal static class NanobotSysPerformWorkOnPartRestorationPatch {
        private static bool Prefix(NanobotSys __instance, NanobotHiveComp hive) {
            if (!PartRestorationUnitSys.OwnsNanobotSystem(__instance, true)) {
                return true;
            }
            try {
                return PartRestorationNanobotHauling.BeforeCoreWork(hive);
            } catch (Exception ex) {
                PartRestorationNanobotHauling.DisableForSession(
                    __instance.S, ex, "Hive work arbitration");
                return true;
            }
        }
    }

    internal static class NanobotSysOnTickProgressPartRestorationPatch {
        private static void Postfix(NanobotSys __instance) {
            if (!PartRestorationUnitSys.OwnsNanobotSystem(__instance, true)) {
                return;
            }
            try {
                PartRestorationNanobotHauling.OnTickProgress(__instance.S,
                    __instance.S.Clock.TicksPerUpdate, __instance.S.Ticks);
            } catch (Exception ex) {
                PartRestorationNanobotHauling.DisableForSession(
                    __instance.S, ex, "body-part transit");
            }
        }
    }

    internal static class NanobotSysSavePartRestorationPatch {
        private static void Postfix(NanobotSys __instance,
                ref ComponentData __result) {
            // Completed recovery may need persistence even while current
            // optional compatibility prevents delivery from being armed.
            if (!PartRestorationUnitSys.CanSaveNanobotState(__instance)) {
                return;
            }
            try {
                PartRestorationNanobotHauling.Save(__instance.S, ref __result);
            } catch (Exception ex) {
                PartRestorationNanobotHauling.DisableForSession(
                    __instance.S, ex, "saving");
            }
        }
    }

    internal static class NanobotSysLoadPartRestorationPatch {
        private static void Postfix(NanobotSys __instance, ComponentData data) {
            if (!PartRestorationUnitSys.AcceptsNanobotLoad(__instance)) {
                return;
            }
            try {
                PartRestorationNanobotHauling.Load(__instance.S, data);
            } catch (Exception ex) {
                PartRestorationNanobotHauling.DisableForSession(
                    __instance.S, ex, "loading");
            }
        }
    }

    internal static class NanobotSysUnloadPartRestorationPatch {
        private static void Prefix(NanobotSys __instance) {
            if (!PartRestorationUnitSys.OwnsNanobotSystem(__instance, false)) {
                return;
            }
            try {
                PartRestorationNanobotHauling.Reset(__instance.S);
            } catch (Exception ex) {
                PartRestorationNanobotHauling.DisableForSession(
                    __instance.S, ex, "unloading");
            }
        }
    }
}
