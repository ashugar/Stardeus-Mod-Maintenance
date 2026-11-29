using System;
using System.Linq;
using System.Reflection;
using AutoUtilitiesModFramework;
using Game;
using Game.Data;
using Game.Research;
using Game.Systems.ScrollableResearchCards;
using KL.Utils;

internal static class HookLifecycleTests
{
    private static int checks;

    private static void Main()
    {
        Reset();
        var a = World();
        var ownerA = Attach(a);
        var cardA = new ResearchProgress { S = a };
        A.S = null;
        ownerA.InitializeForTest();
        Check(AutoUtilitiesApi.Handshakes == 0 && !Ready(cardA), "no current world is inactive");
        A.S = a;
        a.IsLoaded = false;
        AutoUtilitiesApi.DuringEnsure = () => Check(!Ready(cardA), "partial installation stays disarmed");
        ownerA.InitializeForTest();
        Check(!Ready(cardA), "incomplete loads cannot render or scroll");
        a.IsLoaded = true;
        Check(Ready(cardA), "readiness follows native loaded state at use time");
        Check(AutoUtilitiesApi.Handshake.SequenceEqual(new[] {
            "ScrollableResearchCards", "Scrollable Research Cards", "1.1.0", "1.5.0" }), "four-argument handshake separates mod and framework versions");
        var group = AutoUtilitiesApi.LastGroup;
        Check(group.ConsumerId == "ScrollableResearchCards" && group.GroupId == "ResearchCards" &&
            group.HarmonyOwnerId == "jleas.stardeus.scrollableresearchcards", "stable consumer, group and Harmony ownership");
        Check(group.Patches.Length == 1 && group.Patches[0].Original.Name == "CreateUnlocks" &&
            group.Patches[0].PatchMethod.Name == "AfterCreateUnlocks" && group.Patches[0].PatchMethod.IsStatic &&
            group.Patches[0].Priority == 0 && group.Patches[0].Kind == FrameworkHookKind.Postfix,
            "one exact static postfix preserves Last priority");
        AutoUtilitiesApi.Next = ProcessHookStatus.Retained;
        ownerA.InitializeForTest();
        Check(Ready(cardA) && AutoUtilitiesApi.Ensures == 2 && AutoUtilitiesApi.Installations == 1 &&
            ScrollableResearchCardsSys.Validations == 2, "reinitialization revalidates and requests retained membership");
        AutoUtilitiesApi.DuringEnsure = null;

        var b = World();
        var ownerB = Attach(b);
        var cardB = new ResearchProgress { S = b };
        A.S = b;
        ownerB.InitializeForTest();
        Check(!Ready(cardA) && Ready(cardB), "A to B transition rejects old cards and accepts current cards");
        int ensures = AutoUtilitiesApi.Ensures;
        ownerA.InitializeForTest();
        ownerA.OnDeactivate();
        ownerA.Unload();
        ownerA.S = null;
        Check(Ready(cardB) && AutoUtilitiesApi.Ensures == ensures, "late A initialization, deactivation and unload cannot affect B");
        b.Sys.Known.Clear();
        Check(!Ready(cardB), "absent owning system rejects card access");
        b.Sys.Known[ownerB.Id] = ownerB;
        ownerB.S = a;
        Check(!Ready(cardB), "system world identity must match the card");
        ownerB.S = b;
        ownerB.IsDeactivated = true;
        Check(!Ready(cardB), "deactivated system is inactive");
        ownerB.IsDeactivated = false;
        ownerB.OnDeactivate();
        Check(!Ready(cardB), "deactivation disarms current-world behavior");
        ownerB.InitializeForTest();
        ownerB.Unload();
        Check(!Ready(cardB), "unload disarms without uninstalling the process hook");
        Check(!Ready(null) && !Ready(new ResearchProgress()), "missing progress and world are inactive");

        foreach (bool registrationFailure in new[] { true, false })
        {
            Reset();
            a = World(); ownerA = Attach(a); A.S = a;
            AutoUtilitiesApi.Registered = !registrationFailure;
            AutoUtilitiesApi.FeatureAvailable = registrationFailure;
            ownerA.InitializeForTest();
            Check(AutoUtilitiesApi.Ensures == 0 && ScrollableResearchCardsSys.Validations == 0 &&
                !Ready(new ResearchProgress { S = a }), "handshake or feature refusal cannot install hooks");
        }

        Reset();
        a = World(); ownerA = Attach(a); A.S = a;
        ScrollableResearchCardsSys.RejectCore = true;
        ownerA.InitializeForTest();
        Check(AutoUtilitiesApi.Ensures == 0 && !Ready(new ResearchProgress { S = a }), "legacy compatibility refusal stays inactive");

        foreach (var status in new[] { ProcessHookStatus.RejectedBeforeMutation,
            ProcessHookStatus.DriftedRestartRequired, ProcessHookStatus.FailedRestartRequiredCleanupUnconfirmed })
        {
            Reset();
            a = World(); ownerA = Attach(a); A.S = a;
            AutoUtilitiesApi.Next = status;
            ownerA.InitializeForTest();
            Check(!Ready(new ResearchProgress { S = a }) && AutoUtilitiesApi.Ensures == 1,
                status + " cannot arm the feature");
            if (status != ProcessHookStatus.RejectedBeforeMutation)
            {
                Check(D.Messages.Any(m => m.Contains("Restart Stardeus")) &&
                    D.Messages.All(m => !m.Contains("Kept Core")), "restart diagnostics do not claim detour restoration");
                b = World(); ownerB = Attach(b); A.S = b;
                ownerB.InitializeForTest();
                Check(AutoUtilitiesApi.Ensures == 1 && !Ready(new ResearchProgress { S = b }),
                    "restart-required failure prevents retries in later worlds");
            }
        }

        Reset();
        a = World(); ownerA = Attach(a); A.S = a;
        ownerA.InitializeForTest();
        Check(Ready(new ResearchProgress { S = a }), "first world is armed before a later failure");
        b = World(); ownerB = Attach(b); A.S = b;
        AutoUtilitiesApi.Next = ProcessHookStatus.DriftedRestartRequired;
        ownerB.InitializeForTest();
        A.S = a;
        Check(!Ready(new ResearchProgress { S = a }), "process restart latch also disarms a restored earlier world");

        Check(typeof(ScrollableResearchCardsSys).GetFields(BindingFlags.Static | BindingFlags.NonPublic)
            .All(f => f.FieldType != typeof(GameState) && f.FieldType != typeof(ScrollableResearchCardsSys)),
            "retained hooks have no static world or active-system field");
        Console.WriteLine("PASS production hook lifecycle: " + checks + " checks (game/framework boundary substitutes)");
    }

    private static bool Ready(ResearchProgress progress) => ScrollableResearchCardsSys.IsCardReady(progress);
    private static GameState World() => new GameState { IsLoaded = true };
    private static ScrollableResearchCardsSys Attach(GameState world)
    {
        var owner = new ScrollableResearchCardsSys { S = world };
        world.Sys.Known[owner.Id] = owner;
        return owner;
    }

    private static void Reset()
    {
        AutoUtilitiesApi.Registered = AutoUtilitiesApi.FeatureAvailable = true;
        AutoUtilitiesApi.Handshakes = AutoUtilitiesApi.Ensures = AutoUtilitiesApi.Installations = 0;
        AutoUtilitiesApi.Next = ProcessHookStatus.Installed;
        AutoUtilitiesApi.DuringEnsure = null;
        ScrollableResearchCardsSys.Validations = 0;
        ScrollableResearchCardsSys.RejectCore = false;
        typeof(ScrollableResearchCardsSys).GetField("restartRequired", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, false);
        D.Messages.Clear();
        A.S = null;
    }

    private static void Check(bool condition, string name)
    {
        if (!condition) throw new Exception("FAIL " + name);
        checks++;
    }
}
