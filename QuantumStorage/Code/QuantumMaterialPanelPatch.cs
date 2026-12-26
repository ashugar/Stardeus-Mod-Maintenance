using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Game.Components;
using Game.Constants;
using Game.Data;
using Game.Systems.QuantumStorage.Relays;
using Game.Systems.UIUX;
using Game.Utils;
using HarmonyLib;
using KL.Utils;

namespace Game.Systems.QuantumStorage
{
    // Keep Core's own rows, click closures, quantity choices, tooltips and Eject All.
    // Only replace rebuilding an unchanged set of material types with text/order edits.
    [HarmonyPatch(typeof(MatStorageTab), "BuildContentsList", new Type[] { })]
    internal static class QuantumMaterialPanelPatch
    {
        // Validate the native behavior relied on by unchanged-row reuse during setup.
        private const BindingFlags DeclaredMethods = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        private static FieldInfo Label;
        private static FieldInfo Icon;
        private static FieldInfo CountLabel;
        private static readonly ConditionalWeakTable<MatStorageTab, Panel> Panels = new ConditionalWeakTable<MatStorageTab, Panel>();
        private static bool disabled;
        [ThreadStatic] private static string guardStage;
        [ThreadStatic] private static string firstFailure;

        private static void GuardDetail(string detail)
        {
            try { if (QuantumPanelDiagnostics.Enabled) { QuantumPanelDiagnostics.Guard(detail); } }
            catch (Exception) { }
        }

        private static void GuardException(string stage, Exception ex)
        {
            try { if (QuantumPanelDiagnostics.Enabled) { QuantumPanelDiagnostics.GuardException(stage, ex); } }
            catch (Exception) { }
        }

        private static void Outcome(MatStorageTab tab, string reason)
        {
            try { if (QuantumPanelDiagnostics.Enabled) { QuantumPanelDiagnostics.Outcome(tab, reason); } }
            catch (Exception) { }
        }

        private static bool CheckGuard(bool accepted, string stage)
        {
            guardStage = stage;
            if (!accepted && firstFailure == null) { firstFailure = stage; }
            return accepted;
        }

        private sealed class Row
        {
            internal MatType Type;
            internal WButtonIconText2 Widget;
            internal string Name;
            internal string Icon;
        }

        private sealed class Panel
        {
            internal MatStorageComp Storage;
            internal WGroup Block;
            internal Lifetime Life;
            internal MaterialPanelRows<MatType, Row> Rows;
        }

        [HarmonyPrepare]
        private static bool Prepare()
        {
            bool reviewed = false;
            guardStage = "root-resolution";
            firstFailure = null;
            try
            {
                var method = AccessTools.DeclaredMethod(typeof(MatStorageTab), "BuildContentsList", Type.EmptyTypes);
                var label = DeclaredField(typeof(WIconText), "lastText", typeof(string), FieldAttributes.Family, "widget-label");
                var icon = DeclaredField(typeof(WIconText), "lastIcon", typeof(string), FieldAttributes.Family, "widget-icon");
                var countLabel = DeclaredField(typeof(WButtonIconText2), "lastText2", typeof(string), FieldAttributes.Family, "widget-count");
                reviewed = label != null && icon != null && countLabel != null &&
                    DeclaredField(typeof(MatStorageTab), "storage", typeof(MatStorageComp), FieldAttributes.Private, "tab-storage") != null &&
                    DeclaredField(typeof(MatStorageTab), "contentsBlock", typeof(WGroup), FieldAttributes.Private, "tab-block") != null &&
                    DeclaredField(typeof(MatStorageTab), "contentsLifetime", typeof(Lifetime), FieldAttributes.Private, "tab-lifetime") != null &&
                    IsReviewedContract(method);
                if (reviewed) { Label = label; Icon = icon; CountLabel = countLabel; }
            }
            // An unavailable/refactored optional UI contract must not fail mod startup.
            catch (Exception ex) { reviewed = false; GuardException(guardStage ?? "prepare", ex); }
            try
            {
                if (QuantumPanelDiagnostics.Enabled)
                {
                    GuardDetail("guard verdict=" + (reviewed ? "accepted" : "refused") + " first=" +
                        (reviewed ? "none" : firstFailure ?? guardStage ?? "prepare") +
                        " later-contract-checks=" + (reviewed ? "completed" : "short-circuited"));
                }
            }
            catch (Exception) { }
            if (!reviewed)
            {
                try { QuantumPanelDiagnostics.GuardRefusal(firstFailure ?? guardStage ?? "prepare"); }
                catch (Exception) { }
                try { D.Warn("Quantum Storage material-panel optimization disabled (" + (firstFailure ?? guardStage ?? "prepare") + "); using the complete native panel."); } catch (Exception) { }
            }
            if (reviewed) { QuantumLifecycleStatus.Report("Quantum Storage: material-panel behavior contract verified; native callbacks retained."); }
            return reviewed;
        }

        internal static bool IsExpectedField(FieldInfo field, Type owner, Type fieldType, FieldAttributes access) =>
            field != null && field.DeclaringType == owner && field.FieldType == fieldType &&
            !field.IsStatic && !field.IsLiteral && !field.IsInitOnly &&
            field.GetRequiredCustomModifiers().Length == 0 && field.GetOptionalCustomModifiers().Length == 0 &&
            (field.Attributes & FieldAttributes.FieldAccessMask) == access;

        private static FieldInfo DeclaredField(Type owner, string name, Type fieldType, FieldAttributes access, string stage)
        {
            guardStage = stage;
            var field = owner?.GetField(name, DeclaredMethods);
            return CheckGuard(IsExpectedField(field, owner, fieldType, access), stage) ? field : null;
        }

        internal static bool IsReviewedBody(MethodInfo method) => IsReviewedContract(method);

        internal static bool IsReviewedContract(MethodInfo method)
        {
            var result = MaterialPanelBehaviorContract.Validate(method);
            return CheckGuard(result.Accepted, result.Method + "/" + result.Predicate);
        }
        private static bool Managed(MatStorageComp storage)
        {
            return storage != null && (QuantumStorageNetworkSys.TryGetNode(storage, out _) || StorageRelaySys.IsRelay(storage));
        }

        private static bool Prefix(MatStorageTab __instance, MatStorageComp ___storage,
            WGroup ___contentsBlock, Lifetime ___contentsLifetime, out bool __state)
        {
            __state = false;
            if (disabled || !Managed(___storage))
            { Outcome(__instance, disabled ? "disabled" : "unmanaged"); return true; }
            __state = true;
            try
            {
                var contents = ___storage.SortedContents?.ToList() ?? new List<KeyValuePair<MatType, int>>();
                if (RequiresNative(contents))
                {
                    Panels.Remove(__instance);
                    Outcome(__instance, contents.Count == 0 ? "empty-native" : "special-native");
                    return true;
                }
                if (!Panels.TryGetValue(__instance, out var panel))
                { Outcome(__instance, "uncached"); return true; }
                if (!ReferenceEquals(panel.Storage, ___storage) || !ReferenceEquals(panel.Block, ___contentsBlock) ||
                    !ReferenceEquals(panel.Life, ___contentsLifetime))
                { Outcome(__instance, "context-changed"); return true; }
                if (panel.Life.IsDisposed) { Outcome(__instance, "lifetime-disposed"); return true; }

                bool invalidRow = false;
                bool reused = panel.Rows.TryUpdate(contents,
                    row => {
                        bool valid = row.Widget != null && !row.Widget.IsDisposed &&
                        row.Widget.transform.parent == panel.Block.Container &&
                        row.Name == row.Type.NameT && row.Icon == row.Type.IconId;
                        if (!valid) { invalidRow = true; }
                        return valid;
                    },
                    (row, count) => row.Widget.SetText2(Units.Num(count)),
                    (row, index) => row.Widget.SetSiblingIdx(index));
                if (!reused) { Outcome(__instance, invalidRow ? "invalid-row" : "structural-refused"); return true; }
                __state = false;
                Outcome(__instance, "reused");
                return false;
            }
            catch (Exception ex)
            {
                Disable(__instance, ex);
                __state = false;
                return true;
            }
        }

        private static void Postfix(MatStorageTab __instance, MatStorageComp ___storage,
            WGroup ___contentsBlock, Lifetime ___contentsLifetime, bool __state)
        {
            if (!__state || disabled) { return; }
            Panels.Remove(__instance);
            try
            {
                if (___contentsBlock == null || ___contentsLifetime == null || ___contentsLifetime.IsDisposed)
                { Outcome(__instance, "capture-context-refused"); return; }
                var contents = ___storage.SortedContents?.ToList() ?? new List<KeyValuePair<MatType, int>>();
                if (RequiresNative(contents))
                { Outcome(__instance, contents.Count == 0 ? "capture-empty-native" : "capture-special-native"); return; }
                var rows = ___contentsBlock.Container.GetComponentsInChildren<WButtonIconText2>(false);
                if (rows.Length != contents.Count) { Outcome(__instance, "capture-count-refused"); return; }
                var captured = new List<Row>(rows.Length);
                for (int i = 0; i < rows.Length; i++)
                {
                    var widget = rows[i];
                    var item = contents[i];
                    // Do not assume a changed/modded hierarchy has Core's known shape.
                    if (widget.IsDisposed || widget.transform.parent != ___contentsBlock.Container ||
                        widget.transform.GetSiblingIndex() != i ||
                        (string)Label.GetValue(widget) != item.Key.NameT ||
                        (string)Icon.GetValue(widget) != item.Key.IconId ||
                        (string)CountLabel.GetValue(widget) != Units.Num(item.Value))
                    { Outcome(__instance, "capture-row-refused"); return; }
                    captured.Add(new Row { Type = item.Key, Widget = widget, Name = item.Key.NameT, Icon = item.Key.IconId });
                }
                var panel = new Panel { Storage = ___storage, Block = ___contentsBlock, Life = ___contentsLifetime,
                    Rows = new MaterialPanelRows<MatType, Row>(contents, captured) };
                Panels.Add(__instance, panel);
                ___contentsLifetime.OnDispose(() => {
                    if (Panels.TryGetValue(__instance, out var current) && ReferenceEquals(current, panel))
                    { Panels.Remove(__instance); }
                });
                Outcome(__instance, "captured");
            }
            catch (Exception ex) { Disable(__instance, ex); }
        }

        // The current full snapshot decides eligibility before any widget writes.
        // Native owns lot labels and its power/lot refresh bindings.
        internal static bool RequiresNative(IList<KeyValuePair<MatType, int>> contents)
        {
            if (contents == null || contents.Count == 0) { return true; }
#if STARDEUS_1_0_OR_NEWER
            for (int i = 0; i < contents.Count; i++)
            {
                if (contents[i].Key == null || contents[i].Key.CarriesLots) { return true; }
            }
#endif
            return false;
        }

        private static Exception Finalizer(MatStorageTab __instance, Exception __exception)
        {
            // A failed native build must never leave an earlier cache trusted.
            if (__exception != null && __instance != null) { Panels.Remove(__instance); }
            return __exception;
        }

        private static void Disable(MatStorageTab tab, Exception ex)
        {
            Panels.Remove(tab);
            disabled = true;
            Outcome(tab, "runtime-disable");
            D.LogEx(ex, "Quantum Storage material-panel optimization disabled; reverting to the full native list.");
        }
    }
}
