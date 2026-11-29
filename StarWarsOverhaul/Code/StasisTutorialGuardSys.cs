using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using Game.Components;
using Game.Constants;
using Game.Data;
using Game.Systems.Quests;
using Game.Systems.Creatures;
using Game.Systems.Story;
using Game.Utils;
using HarmonyLib;
using KL.Utils;

namespace Game.Systems.StarWarsOverhaul
{
  public sealed class StasisTutorialGuardSys : GameSystem
  {
    public const string Owner = "jleas.stardeus.starwarsoverhaul.stasistutorial";
    public const string QuestId = "Tutorial/MakeStasisAreaSurvivable";
    private static FieldInfo requestedField;
    private static bool warned;
    private Harmony harmony;

    public override string Id => "StarWarsOverhaulStasisTutorialGuard";
    public override bool SkipInSandbox => false;

    [SelfInit(SelfInit.Stage.CoreDefs, 1)]
    private static void Register() => GameSystems.Register(
      "StarWarsOverhaulStasisTutorialGuard", () => new StasisTutorialGuardSys());

    protected override void OnInitialize()
    {
      var patcher = new Harmony(Owner);
      try
      {
        requestedField = AccessTools.DeclaredField(typeof(StasisArrayComp), "isWakeUpRequested");
        if (requestedField == null || requestedField.FieldType != typeof(bool))
          throw new MissingFieldException("StasisArrayComp.isWakeUpRequested");
        // Resolve the entire group and inspect the native progress predicate before changing any target.
        Require(typeof(StasisWakeUpStoryAspect), "NextWakeupTick", typeof(long), new[] { typeof(StoryContext) });
        Require(typeof(StasisWakeUpStoryEvent), "CheckConditions", typeof(bool),
          new[] { typeof(StoryContext), typeof(StoryEventDef) });
        Require(typeof(StasisWakeUpStoryEvent), "SetupEvent", typeof(bool),
          new[] { typeof(StoryContext), typeof(StoryEventData) });
        Require(typeof(StasisArrayComp), "CanRequestWakeUp", typeof(bool),
          new[] { typeof(string).MakeByRefType() });
        var progress = Require(typeof(StasisArrayComp), "AfterTickGrid", typeof(void), Type.EmptyTypes);
        Require(typeof(StasisWakeUpStoryEvent), "WakeUpBeing", typeof(void),
          new[] { typeof(StoryContext), typeof(StoryEventData), typeof(BeingData) });
        GuardRequestProgress(PatchProcessor.GetOriginalInstructions(progress)).ToList();
        Patch(patcher, typeof(StasisWakeUpStoryAspect), "NextWakeupTick", typeof(long),
          new[] { typeof(StoryContext) }, nameof(BeforeNextWakeup));
        Patch(patcher, typeof(StasisWakeUpStoryEvent), "CheckConditions", typeof(bool),
          new[] { typeof(StoryContext), typeof(StoryEventDef) }, nameof(BeforeCheck));
        Patch(patcher, typeof(StasisWakeUpStoryEvent), "SetupEvent", typeof(bool),
          new[] { typeof(StoryContext), typeof(StoryEventData) }, nameof(BeforeSetup));
        Patch(patcher, typeof(StasisArrayComp), "CanRequestWakeUp", typeof(bool),
          new[] { typeof(string).MakeByRefType() }, nameof(BeforeRequest));
        Patch(patcher, typeof(StasisArrayComp), "AfterTickGrid", typeof(void),
          Type.EmptyTypes, null, nameof(GuardRequestProgress));
        Patch(patcher, typeof(StasisWakeUpStoryEvent), "WakeUpBeing", typeof(void),
          new[] { typeof(StoryContext), typeof(StoryEventData), typeof(BeingData) }, nameof(BeforeWake));
        harmony = patcher;
      }
      catch (Exception error)
      {
        patcher.UnpatchAll(Owner);
        requestedField = null;
        Warn(error);
      }
    }

    private static void Patch(Harmony patcher, Type type, string name, Type result,
      Type[] args, string prefix, string transpiler = null)
    {
      var target = Require(type, name, result, args);
      patcher.Patch(target,
        prefix == null ? null : new HarmonyMethod(AccessTools.DeclaredMethod(typeof(StasisTutorialGuardSys), prefix)),
        transpiler: transpiler == null ? null : new HarmonyMethod(
          AccessTools.DeclaredMethod(typeof(StasisTutorialGuardSys), transpiler)));
    }

    private static MethodInfo Require(Type type, string name, Type result, Type[] args)
    {
      var target = AccessTools.DeclaredMethod(type, name, args);
      if (target == null || target.ReturnType != result)
        throw new MissingMethodException(type.FullName, name);
      return target;
    }

    public override void Unload()
    {
      harmony?.UnpatchAll(Owner);
      harmony = null;
      requestedField = null;
      warned = false;
    }

    // No counters or quest milestones are changed; each call reads the current game's records.
    public static bool Evaluate(bool ready, bool skipped, bool found, bool completed) =>
      !skipped && !completed && (ready || found);

    public static bool ShouldHold(GameState state)
    {
      if (state == null) return false;
      try
      {
        var skipped = state.Query.GetQuestBool.Ask(QuestBoolIds.SkippedTutorial);
        if (skipped) return false;
        bool found = false, completed = false;
        var quests = state.Query.GetAllPlayerQuests.Ask();
        if (quests == null) throw new InvalidOperationException("player quest records unavailable");
        foreach (var quest in quests)
        {
          if (quest?.Data?.Def?.Id != QuestId) continue;
          found = true;
          if (quest.Data.State == QuestState.Completed) completed = true;
        }
        return Evaluate(state.Query.GetQuestBool.Ask(QuestBoolIds.ReadyForTutorialQuests),
          false, found, completed);
      }
      catch (Exception error)
      {
        Warn(error);
        return false;
      }
    }

    private static bool BeforeNextWakeup(StoryContext ctx, ref long __result)
    {
      if (!ShouldHold(ctx.S)) return true;
      __result = long.MaxValue;
      return false;
    }

    private static bool BeforeCheck(StoryContext ctx, ref bool __result)
    {
      if (!ShouldHold(ctx.S)) return true;
      __result = false;
      return false;
    }

    private static bool BeforeSetup(StoryContext ctx, ref bool __result) => BeforeCheck(ctx, ref __result);

    private static bool BeforeRequest(StasisArrayComp __instance, ref string reason, ref bool __result)
    {
      if (!ShouldHold(__instance.S)) return true;
      reason = T.NounRequirements + ": " + T.QuestMakestasisareasurvivable;
      __result = false;
      return false;
    }

    private static bool BeforeWake(StoryContext ctx, StoryEventData data)
    {
      if (!ShouldHold(ctx.S)) return true;
      // The owning native choice callback resumes its clock reason and cleans up afterward.
      data.FailEvent(ctx.S, "SWO: complete Make Stasis Area Survivable before waking sleepers",
        isHardFailure: false);
      return false;
    }

    public static bool CanAdvanceRequest(StasisArrayComp array)
    {
      var field = requestedField ?? AccessTools.DeclaredField(typeof(StasisArrayComp), "isWakeUpRequested");
      return (bool) field.GetValue(array) && !ShouldHold(array.S);
    }

    public static IEnumerable<CodeInstruction> GuardRequestProgress(IEnumerable<CodeInstruction> instructions)
    {
      var original = instructions.ToList();
      var field = AccessTools.DeclaredField(typeof(StasisArrayComp), "isWakeUpRequested");
      if (field == null || field.FieldType != typeof(bool))
        throw new MissingFieldException("StasisArrayComp.isWakeUpRequested");
      var sites = original.Select((code, index) => (code, index))
        .Where(item => item.code.opcode == OpCodes.Ldfld && Equals(item.code.operand, field)).ToList();
      if (sites.Count != 1 || sites[0].index + 1 >= original.Count)
        throw new InvalidOperationException("expected one requested-wake progress condition");
      var following = original[sites[0].index + 1].opcode;
      if (following != OpCodes.Brfalse && following != OpCodes.Brfalse_S)
        throw new InvalidOperationException("requested-wake condition branch changed");
      var codes = original.Select(code => new CodeInstruction(code)).ToList();
      var replacement = codes[sites[0].index];
      replacement.opcode = OpCodes.Call;
      replacement.operand = AccessTools.DeclaredMethod(typeof(StasisTutorialGuardSys), nameof(CanAdvanceRequest));
      return codes;
    }

    private static void Warn(Exception error)
    {
      if (warned) return;
      warned = true;
      D.Warn("SWO stasis tutorial guard fell back to Core: {0}", error.Message);
    }
  }
}
