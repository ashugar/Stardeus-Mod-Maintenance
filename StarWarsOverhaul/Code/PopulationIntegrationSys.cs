using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using Game.Data;
using Game.Data.Factions;
using Game.Systems.AI.Combat;
using Game.Systems.Creatures;
using Game.Systems.Diplomacy;
using Game.Systems.Ships;
using Game.Systems.Naming;
using Game.Systems.Quests;
using Game.Systems.Story;
using Game.Utils;
using HarmonyLib;
using KL.Randomness;
using KL.Utils;

namespace Game.Systems.StarWarsOverhaul
{
  public sealed class PopulationIntegrationSys : GameSystem
  {
    public const string Owner = "jleas.stardeus.starwarsoverhaul.population";
    public const string PaeOwner = "ProstheticsAndroidsExpanded.AndroidPopulationIntegration";
    private static readonly HashSet<string> warnings = new HashSet<string>();
    private Harmony harmony;
    public override string Id => "StarWarsOverhaulPopulation";
    public override bool SkipInSandbox => false;

    [SelfInit(SelfInit.Stage.CoreDefs, 1)]
    private static void Register() => GameSystems.Register("StarWarsOverhaulPopulation", () => new PopulationIntegrationSys());

    protected override void OnInitialize()
    {
      NpcPopulation.Clear();
      try
      {
        var rules = The.ModLoader.LoadObjects<PopulationRules>("Config/StarWarsOverhaul/Population");
        if (rules.Count != 1) throw new InvalidOperationException("expected one population policy");
        PopulationPolicy.Configure(rules[0]);
      }
      catch (Exception error) { Warn("policy", error); return; }
      harmony = new Harmony(Owner);
      Patch(typeof(ManifestSys), "Generate", typeof(void), new[] {
        typeof(Game.Components.StasisArrayComp), typeof(Species), typeof(Rng),
        typeof(HashSet<int>), typeof(List<BeingData>) }, prefix: nameof(Sleeper));
      Patch(typeof(RaiderSpecies), "WeightedFor", typeof(void), new[] {
        typeof(FactionDef), typeof(int), typeof(bool), typeof(Dictionary<Species, float>),
        typeof(HashSet<Species>) }, postfix: nameof(RaidPool));
      NpcPopulation.Initialize(S);
      Patch(typeof(SurvivorSpecies), "WeightedFor", typeof(Dictionary<Species, float>),
        new[] { typeof(GameState), typeof(FactionDef) }, postfix: nameof(SurvivorPool));
      foreach (var entry in new[] {
        (typeof(StasisPodFriendlyCrewStoryEvent), "OnStart"),
        (typeof(StasisPodRescueCrewStoryEvent), "OnStart"),
        (typeof(SpawnSurvivorsOnShuttleLandStoryEvent), "OnTick"),
        (typeof(CapsuleBeingStoryEvent), "OnStart") })
        Patch(entry.Item1, entry.Item2, typeof(void), new[] { typeof(StoryContext), typeof(StoryEventData) },
          transpiler: nameof(EventFactory));
      Patch(typeof(GiftGen), "TryItem_Being_N2P", typeof(bool), new[] { typeof(Rng), typeof(GiftItem) },
        transpiler: nameof(GiftFactory));
      Patch(typeof(SpawnPassengerQuestStep), "SpawnPassenger", typeof(void), Type.EmptyTypes,
        transpiler: nameof(PassengerFactory));
    }

    private void Patch(Type type, string name, Type result, Type[] args,
      string prefix = null, string postfix = null, string transpiler = null)
    {
      MethodInfo target = null;
      try
      {
        target = AccessTools.DeclaredMethod(type, name, args);
        if (target == null || target.ReturnType != result) throw new MissingMethodException(type.FullName, name);
        harmony.Patch(target, Hook(prefix), Hook(postfix), Hook(transpiler));
      }
      catch (Exception error)
      {
        if (target != null) harmony.Unpatch(target, HarmonyPatchType.All, Owner);
        Warn(type.Name + "." + name, error);
      }
    }

    private static HarmonyMethod Hook(string name) => name == null ? null :
      new HarmonyMethod(AccessTools.DeclaredMethod(typeof(PopulationIntegrationSys), name))
      { after = new[] { PaeOwner } };

    public override void Unload()
    {
      NpcPopulation.Clear();
      harmony?.UnpatchAll(Owner);
      harmony = null;
      PopulationPolicy.Clear();
      warnings.Clear();
    }

    public static void Warn(string scope, Exception error)
    {
      if (warnings.Add(scope)) D.Warn("SWO population {0} disabled/fell back to Core: {1}", scope, error.Message);
    }

    private static void Sleeper(ManifestSys __instance, ref Species __1, Rng __2)
    {
      try { __1 = PopulationPolicy.ChooseFor(__instance.S, __1, __2, "Stasis"); }
      catch (Exception error) { Warn("stasis selection", error); }
    }

    private static void RaidPool(FactionDef fac, Dictionary<Species, float> into)
    {
      if (NpcPopulation.Scoped(into)) return;
      try { PopulationPolicy.Redistribute(into, "Raider", fac); }
      catch (Exception error) { Warn("raid selection", error); }
    }

    private static void SurvivorPool(GameState __0, FactionDef fac, Dictionary<Species, float> __result)
    {
      try {
        if (!FactionPopulation.ApplySurvivors(__0,fac,__result))
          PopulationPolicy.Redistribute(__result, "Survivor", fac);
      }
      catch (Exception error) { Warn("survivor selection", error); }
    }

    // Preserve PAE's earlier Species.Get replacement. Only this event's constructor site changes.
    public static IEnumerable<CodeInstruction> EventFactory(IEnumerable<CodeInstruction> instructions,
      MethodBase __originalMethod)
    {
      var original = instructions.ToList();
      try
      {
        var ctor = AccessTools.Constructor(typeof(GenBeingVars), new[] { typeof(Species), typeof(BeingType) });
        var sites = original.Select((code, index) => (code, index))
          .Where(item => item.code.opcode == OpCodes.Newobj && Equals(item.code.operand, ctor)).ToList();
        if (sites.Count != 1) throw new InvalidOperationException("expected one GenBeingVars constructor site");
        var shuttle = __originalMethod.DeclaringType == typeof(SpawnSurvivorsOnShuttleLandStoryEvent);
        var rngs = __originalMethod.GetMethodBody().LocalVariables.Where(v => v.LocalType == typeof(Rng)).ToList();
        if (!shuttle && rngs.Count != 1) throw new InvalidOperationException("expected one native RNG local");
        var codes = original.Select(c => new CodeInstruction(c)).ToList();
        int index = sites[0].index;
        var load = shuttle ? new CodeInstruction(OpCodes.Ldarg_2) :
          new CodeInstruction(OpCodes.Ldloc, rngs[0].LocalIndex);
        load.labels.AddRange(codes[index].labels);
        codes[index].labels.Clear();
        load.blocks.AddRange(codes[index].blocks);
        codes[index].blocks.Clear();
        codes.Insert(index++, load);
        if (shuttle) codes.Insert(index++, new CodeInstruction(OpCodes.Call,
          AccessTools.PropertyGetter(typeof(StoryEventData), "SeededRng")));
        codes[index].opcode = OpCodes.Call;
        codes[index].operand = AccessTools.Method(typeof(PopulationPolicy),
          __originalMethod.DeclaringType == typeof(CapsuleBeingStoryEvent) ? "CapsuleVars" : "OrganicVars");
        return codes;
      }
      catch (Exception error) { Warn(__originalMethod.DeclaringType.Name, error); return original; }
    }

    // Gifts borrow a raid pool. Change the selected civilian only inside the
    // NPC-to-player gift builder. Never change the shared raid selector.
    public static IEnumerable<CodeInstruction> GiftFactory(IEnumerable<CodeInstruction> instructions)
    {
      var original=instructions.ToList();
      try
      {
        var ctor=AccessTools.Constructor(typeof(GenBeingVars),new[]{typeof(Species),typeof(BeingType)});
        var state=AccessTools.DeclaredField(typeof(GiftGen),"S");
        var ship=AccessTools.DeclaredField(typeof(GiftGen),"ship");
        var factory=AccessTools.DeclaredMethod(typeof(PopulationIntegrationSys),nameof(GiftVars));
        if(state?.FieldType!=typeof(GameState) || ship?.FieldType!=typeof(NPCShip) ||
           state.IsStatic || ship.IsStatic || ctor==null || factory==null)
          throw new InvalidOperationException("gift context unavailable");
        var index=original.Select((op,i)=>(op,i)).Single(x=>x.op.opcode==OpCodes.Newobj && Equals(x.op.operand,ctor)).i;
        var codes=original.Select(op=>new CodeInstruction(op)).ToList();
        var first=new CodeInstruction(OpCodes.Ldarg_1);
        first.labels.AddRange(codes[index].labels);
        first.blocks.AddRange(codes[index].blocks);
        codes.RemoveAt(index);
        codes.InsertRange(index,new[]{first,new CodeInstruction(OpCodes.Ldarg_0),
          new CodeInstruction(OpCodes.Ldfld,state),new CodeInstruction(OpCodes.Ldarg_0),
          new CodeInstruction(OpCodes.Ldfld,ship),new CodeInstruction(OpCodes.Call,factory)});
        return codes;
      }
      catch(Exception e){Warn("gift builder",e);return original;}
    }
    public static GenBeingVars GiftVars(Species original,BeingType type,Rng rng,GameState state,NPCShip ship)
    {
      var selected=original;
      try
      {
        if(type==BeingType.Neutral)
          selected=FactionPopulation.Select(state,original,rng,"Gift",ship?.Faction)??original;
      }
      catch(Exception e){Warn("gift population",e);}
      return new GenBeingVars(selected,type);
    }
    public static IEnumerable<CodeInstruction> PassengerFactory(IEnumerable<CodeInstruction> instructions,
      MethodBase __originalMethod)
    {
      var original = instructions.ToList();
      try
      {
        var target = AccessTools.DeclaredMethod(typeof(SpawnPassengerQuestStep), "PickSpecies", new[] { typeof(Rng) });
        var sites = original.Select((code, index) => (code, index)).Where(item => item.code.Calls(target)).ToList();
        var locals = __originalMethod.GetMethodBody().LocalVariables.Where(v => v.LocalType == typeof(FactionDef)).ToList();
        if (sites.Count != 1 || locals.Count != 1) throw new InvalidOperationException("passenger selection shape changed");
        var codes = original.Select(c => new CodeInstruction(c)).ToList();
        int index = sites[0].index;
        var load = new CodeInstruction(OpCodes.Ldloc, locals[0].LocalIndex);
        load.labels.AddRange(codes[index].labels);
        codes[index].labels.Clear();
        load.blocks.AddRange(codes[index].blocks);
        codes[index].blocks.Clear();
        codes.Insert(index++, load);
        codes[index].opcode = OpCodes.Call;
        codes[index].operand = AccessTools.Method(typeof(PopulationIntegrationSys), nameof(PickPassenger));
        return codes;
      }
      catch (Exception error) { Warn("passenger", error); return original; }
    }

    public static Species PickPassenger(SpawnPassengerQuestStep instance, Rng rng, FactionDef faction)
    {
      var method = AccessTools.DeclaredMethod(typeof(SpawnPassengerQuestStep), "PickSpecies", new[] { typeof(Rng) });
      var original = (Species) method.Invoke(instance, new object[] { rng });
      try
      {
        var step = (QuestStep) AccessTools.Field(typeof(BaseQuestStep), "step").GetValue(instance);
        var id = step?.Data?.Def?.Id;
        if (id != "Random/Delivery_PassengerShip" && id != "Random/Delivery_PassengerStation") return original;
        return PopulationPolicy.Choose(original, rng, "Passenger", faction);
      }
      catch (Exception error) { Warn("passenger selection", error); return original; }
    }
  }
}
