using System;
using System.Linq;
using AutoUtilitiesModFramework;
using Game;
using Game.Data;
using Game.Research;
using Game.Systems.ScrollableResearchCards;
using Game.Systems.UIUX;
using HarmonyLib;

internal static class HookHarmonyTests
{
    private static int checks;
    private static void Main()
    {
        var a = new GameState { IsLoaded = true };
        var ownerA = Attach(a);
        var cardA = new WResearchNode { Progress = new ResearchProgress { S = a } };
        A.S = a;
        ownerA.InitializeForTest();
        cardA.CreateUnlocks();
        Check(cardA.OriginalCalls == 1 && ScrollableResearchCardsSys.PostfixCalls == 1,
            "real Harmony executes the original and consumer postfix");
        var target = typeof(WResearchNode).GetMethod("CreateUnlocks");
        var first = Harmony.GetPatchInfo(target).Postfixes.Single();
        Check(first.owner == "jleas.stardeus.scrollableresearchcards" && first.priority == Priority.Last,
            "actual metadata preserves ownership and priority");
        ownerA.InitializeForTest();
        Check(AutoUtilitiesApi.Ensures == 2 && AutoUtilitiesApi.Installations == 1 &&
            Harmony.GetPatchInfo(target).Postfixes.Single().index == first.index,
            "reinitialization retains the same insertion without patching again");
        ownerA.Unload();
        cardA.CreateUnlocks();
        Check(cardA.OriginalCalls == 2 && ScrollableResearchCardsSys.PostfixCalls == 1 &&
            Harmony.GetPatchInfo(target).Postfixes.Count == 1, "unload leaves the detour retained and behavior disarmed");
        var b = new GameState { IsLoaded = false };
        var ownerB = Attach(b);
        var cardB = new WResearchNode { Progress = new ResearchProgress { S = b } };
        A.S = b;
        ownerB.InitializeForTest();
        cardB.CreateUnlocks();
        Check(cardB.OriginalCalls == 1 && ScrollableResearchCardsSys.PostfixCalls == 1,
            "loading-world detour preserves native behavior without feature activation");
        b.IsLoaded = true;
        cardB.CreateUnlocks();
        ownerA.OnDeactivate();
        ownerA.Unload();
        cardA.CreateUnlocks();
        Check(cardB.OriginalCalls == 2 && ScrollableResearchCardsSys.PostfixCalls == 2 &&
            AutoUtilitiesApi.Installations == 1, "B reuses the hook while late A callbacks stay inactive");
        A.S = null;
        cardB.CreateUnlocks();
        Check(cardB.OriginalCalls == 3 && ScrollableResearchCardsSys.PostfixCalls == 2,
            "no-world calls retain native behavior");
        Console.WriteLine("PASS real Harmony consumer lifecycle: " + checks +
            " checks (production lifecycle and framework hook sources, toy card/world boundaries)");
    }

    private static ScrollableResearchCardsSys Attach(GameState world)
    {
        var owner = new ScrollableResearchCardsSys { S = world };
        world.Sys.Known[owner.Id] = owner;
        return owner;
    }

    private static void Check(bool result, string name)
    {
        if (!result) throw new Exception("FAIL " + name);
        checks++;
    }
}
