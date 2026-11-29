using System.Reflection;
using AutoUtilitiesModFramework;
using Game;
using Game.Components;
using Game.Data;
using Game.Systems.IntelligentRecycling;
using Game.Systems.UIUX;
using Game.UI;

internal static class Program {
    private static int checks;
    private static void Check(bool value, string description) {
        checks++;
        if (!value) { throw new Exception(description); }
    }
    private static void Callback(string name, params object[] args) {
        typeof(IntelligentRecyclingEventPatches).GetMethod(name,
            BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, args);
    }
    private static void Ui(DisposerComp disposer, bool nativeResult = true) {
        UISpawn.Last = null;
        var tab = new DisposerTab { disposer = disposer };
        typeof(IntelligentRecyclingProcessorThresholdUi).GetMethod("AfterLoadContent",
            BindingFlags.Static | BindingFlags.NonPublic)
            .Invoke(null, new object[] { tab, new WGroup(), nativeResult });
    }

    public static void Main() {
        var a = new GameState();
        var b = new GameState();
        var systemA = new IntelligentRecyclingSys();
        var systemB = new IntelligentRecyclingSys();

        Check(!IntelligentRecyclingSys.CanHandleEvent(a), "No active world stays idle");
        systemA.Bind(a, ready: false);
        Check(!IntelligentRecyclingSys.CanHandleEvent(a), "Unready system stays idle");

        AutoUtilitiesApi.Status = ProcessHookStatus.Installed;
        Check(systemA.VerifyHooks(), "First installation succeeds");
        var group = AutoUtilitiesApi.LastGroup;
        Check(group.Patches.Length == 12, "All twelve event/UI postfixes declared");
        Check(group.ConsumerId == "IntelligentRecycling" && group.GroupId == "Events",
            "Stable consumer/group identity");
        Check(group.HarmonyOwnerId == "jleas.stardeus.intelligentrecycling.events",
            "Preserves existing Harmony owner");
        Check(group.Patches.All(p => p.Kind == FrameworkHookKind.Postfix),
            "Only existing postfix kinds");
        Check(group.Patches.Select(p => p.Original).Distinct().Count() == 12,
            "Every original occurs once");
        Check(group.Patches.All(p => p.PatchMethod.IsStatic), "Static patch methods");
        Check(group.Patches.All(p => p.Original.ReflectedType == p.Original.DeclaringType),
            "Originals resolve on declaring type");
        AutoUtilitiesApi.Status = ProcessHookStatus.Retained;
        Check(systemA.VerifyHooks(), "Repeated membership check succeeds");
        Check(ReferenceEquals(group, AutoUtilitiesApi.LastGroup) && AutoUtilitiesApi.Calls == 2,
            "Repeated initialization reuses declaration and calls framework");
        foreach (ProcessHookStatus failure in new[] { ProcessHookStatus.RejectedBeforeMutation,
                ProcessHookStatus.DriftedRestartRequired,
                ProcessHookStatus.FailedRestartRequiredCleanupUnconfirmed }) {
            AutoUtilitiesApi.Status = failure;
            Check(!systemA.VerifyHooks(), "Failure never reports success: " + failure);
        }
        Check(!IntelligentRecyclingSys.CanHandleEvent(a), "Hook success alone never arms routing");

        systemA.Bind(a);
        var objA = new Obj { S = a, Data = new ObjData { Id = 7 } };
        var objB = new Obj { S = b, Data = new ObjData { Id = 7 } };
        Callback("AfterCreateFromData", objA);
        Check(systemA.RequestedIds.Contains(7), "Current-world object requests scan");
        systemA.RequestedIds.Clear();
        Callback("AfterCreateFromDefinition", objB);
        Check(systemA.RequestedIds.Count == 0, "Same numeric ID in another world ignored");
        Callback("AfterCreateFromData", new object[] { null });
        Check(systemA.RequestedIds.Count == 0, "Null object ignored");
        Callback("AfterCarrierChanged", objA, new Being(), true);
        Callback("AfterCarrierChanged", objA, null, false);
        Check(systemA.RequestedIds.Count == 0, "Only successful carrier release qualifies");
        Callback("AfterCarrierChanged", objA, null, true);
        Check(systemA.RequestedIds.Contains(7), "Carrier release preserves targeted work");
        Callback("AfterStorageCapsuleOpened", new StorageCapsuleComp { S = a });
        Callback("AfterSafeBoxOpened", new QuestPackageComp { S = a });
        Callback("AfterHullpiercerOpened", new HullpiercerComp { S = a });
        Callback("AfterStasisPodOpened", new StasisPodComp { S = a });
        Callback("AfterBreachCapsuleRaidStarted", new BreachCapsuleComp { S = a });
        Check(systemA.Scans == 5, "Each event routes actual current world");
        Callback("AfterShuttleHidden", new ShuttleComp { S = a, IsLost = true }, false);
        Callback("AfterShuttleHidden", new ShuttleComp { S = a, IsLost = false }, true);
        Check(systemA.Scans == 5, "Shuttle temporary/nonlost paths preserved");
        Callback("AfterShuttleHidden", new ShuttleComp { S = a, IsLost = true }, true);
        Check(systemA.Scans == 6, "Permanent lost shuttle triggers scan");

        var disposerA = new DisposerComp { S = a, PartQualityThreshold = 0.3f };
        var disposerB = new DisposerComp { S = b, PartQualityThreshold = 0.4f };
        Callback("AfterProcessorThresholdChanged", disposerA);
        Callback("AfterProcessorConfigurationCopied", disposerB, true);
        Callback("AfterProcessorConfigurationCopied", disposerA, false);
        Check(systemA.ThresholdChanges == 1, "Threshold and copied target use actual world/result");
        Ui(disposerA, nativeResult: false);
        Check(UISpawn.Last == null, "Native UI refusal preserved");
        Ui(disposerB);
        Check(UISpawn.Last == null, "Foreign-world UI is not created");
        Ui(disposerA);
        Check(UISpawn.Last != null, "Active-world organic UI created");
        Action<float> oldSlider = UISpawn.Last.Slider.Changed;
        oldSlider(0.5f);
        Check(disposerA.PartQualityThreshold == 0.5f, "Active slider changes threshold");

        systemB.Bind(b);
        oldSlider(0.9f);
        Check(disposerA.PartQualityThreshold == 0.5f, "Old-world slider becomes inert");
        Callback("AfterCreateFromData", objA);
        Callback("AfterProcessorThresholdChanged", disposerA);
        Callback("AfterHullpiercerOpened", new HullpiercerComp { S = a });
        Check(systemB.RequestedIds.Count == 0 && systemB.ThresholdChanges == 0
            && systemB.Scans == 0, "Late old-world event/threshold ignored by new world");
        systemA.DisarmForTest();
        Callback("AfterCreateFromDefinition", objB);
        Check(systemB.RequestedIds.Contains(7), "Old instance disarming leaves current binding active");
        Check(IntelligentRecyclingSys.CanHandleEvent(b), "Current B remains ready");
        Check(!IntelligentRecyclingSys.CanHandleEvent(a), "A is no longer ready");
        systemB.RemoveSystemStateForTest();
        Check(!IntelligentRecyclingSys.CanHandleEvent(b), "Removed native system state disarms routing");
        systemB.Bind(b);
        systemB.RemoveLoadedStateForTest();
        Check(!IntelligentRecyclingSys.CanHandleEvent(b), "Missing loaded state disarms routing");
        Check(!IntelligentRecyclingSys.CanHandleEvent(null), "Null world cannot qualify");

        Console.WriteLine("PASS " + checks + " production hook declaration, callback and UI routing checks.");
    }
}
