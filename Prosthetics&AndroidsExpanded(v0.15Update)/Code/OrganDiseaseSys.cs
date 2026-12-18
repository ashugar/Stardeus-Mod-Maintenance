using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using Game;
using Game.CodeGen;
using Game.Constants;
using Game.Data;
using Game.Systems;
using Game.Systems.AI;
using Game.Systems.BodyParts;
using Game.Systems.Conditions;
using Game.Systems.Creatures;
using Game.Systems.Story;
using Game.Utils;
using HarmonyLib;
using KL.Randomness;
using KL.Utils;

namespace ProstheticsAndroidsExpanded.Systems
{
    // Explicit owners: the population system's assembly-wide PatchAll must not discover these.
    public sealed class OrganDiseaseSys : GameSystem
    {
        public override string Id => "PAE.OrganDisease";
        public override bool SkipInSandbox => false;
        private readonly List<Harmony> owners = new();

        [SelfInit(SelfInit.Stage.CoreDefs, 1)]
        private static void Register() => GameSystems.Register("PAE.OrganDisease", () => new OrganDiseaseSys());

        protected override void OnInitialize()
        {
            Group("Exposure", h =>
            {
                Patch(h, typeof(Condition), "Advance", typeof(bool), nameof(Exposure), null, null,
                    typeof(GameState), typeof(long), typeof(int), typeof(BeingData), typeof(sbyte),
                    typeof(float), typeof(float), typeof(bool), typeof(Severity));
                Patch(h, typeof(FoodPoisoningStoryEvent), "InfectOneColonist", typeof(bool),
                    null, null, nameof(Story), typeof(StoryContext), typeof(StoryEventData));
                Patch(h, typeof(SpaceDiarrheaStoryEvent), "InfectOneColonist", typeof(bool),
                    null, null, nameof(Story), typeof(GameState));
            });
            Group("Wounds", h =>
            {
                Patch(h, typeof(BeingUtils), "DamageRandomBodyPart", typeof(void), nameof(Filter), null, null,
                    typeof(GameState), typeof(BeingData), typeof(Rng), typeof(DamageType), typeof(Severity),
                    typeof(INamedEntity), typeof(float), typeof(Func<BodyPartSlot, bool>), typeof(bool), typeof(int));
                Patch(h, typeof(BeingUtils), "ApplyDamageToPart", typeof(bool), nameof(Reduce), null, null,
                    typeof(GameState), typeof(BodyPartSlot), typeof(INamedEntity), typeof(DamageType), typeof(Severity), typeof(int));
            });
            Group("Toxemia", h => Patch(h, typeof(ConditionToxemia), "SyncWounds", typeof(void),
                null, null, nameof(Toxemia), typeof(ConditionState), typeof(long)));
            Group("AndroidImmunity", h =>
            {
                VerifyHealth();
                Patch(h, typeof(BeingData), "AfterNeedsChanged", typeof(void), null, nameof(Refresh), null, typeof(GameState));
                Patch(h, typeof(AINeedMaintenance), "Tick", typeof(void), null, nameof(Weekly), null,
                    typeof(GameState), typeof(BeingData), typeof(long));
            });
        }

        private void Group(string name, Action<Harmony> install)
        {
            var h = new Harmony(Id + "." + name);
            try
            {
                install(h);
                owners.Add(h);
            }
            catch (Exception ex)
            {
                h.UnpatchAll(h.Id);
                D.Warn("PAE: disabled {0}; native behavior retained: {1}", name, ex.Message);
            }
        }

        public override void Unload()
        {
            foreach (var h in owners) h.UnpatchAll(h.Id);
            owners.Clear();
        }

        private static MethodInfo Method(Type type, string name, Type result, params Type[] args)
        {
            var m = AccessTools.DeclaredMethod(type, name, args);
            if (m == null || m.ReturnType != result) throw new MissingMethodException(type.Name, name);
            return m;
        }

        private static void Patch(Harmony h, Type type, string name, Type result, string prefix,
            string postfix, string transpiler, params Type[] args)
        {
            HarmonyMethod Hook(string id) => id == null ? null : new HarmonyMethod(typeof(OrganDiseaseSys), id);
            h.Patch(Method(type, name, result, args), Hook(prefix), Hook(postfix), Hook(transpiler));
        }

        private static bool Digestive(int id) =>
            id == ConditionIdH.SpaceDiarrhea || id == ConditionIdH.FoodPoisoning;

        private static float Risk(BeingData data, bool food)
        {
            var id = food ? BodyPartSlotIdH.Stomach : BodyPartSlotIdH.Intestines;
            return data.Body.TryGetSlot(id, out var slot) && !slot.IsPartRemoved
                ? OrganDiseasePolicy.Exposure(slot.InstalledDef?.Id) : 1f;
        }

        private static bool Exposure(int condId, BeingData data, sbyte direction, ref float developmentRate)
        {
            if (direction != 1 || !Digestive(condId) || data.HasCondition(condId)) return true;
            float risk = Risk(data, condId == ConditionIdH.FoodPoisoning);
            if (risk == 0f) return false;
            developmentRate *= risk;
            return true;
        }

        // Direct story infections bypass gradual exposure. Thin candidates before Core draws
        // patient zero, so even a single bionic candidate can resist a selection attempt.
        private static void AddFood(Dictionary<BeingData, float> pool, BeingData b, float weight, StoryEventData evt)
        {
            var risk = Risk(b, true);
            if (risk == 1f || (risk > 0f && evt.SeededRng.Chance(risk))) pool.Add(b, weight);
        }

        private static void AddSpace(Dictionary<BeingData, float> pool, BeingData b, float weight, GameState s)
        {
            var risk = Risk(b, false);
            if (risk == 1f || (risk > 0f && s.Rng.Chance(risk))) pool.Add(b, weight);
        }

        private static IEnumerable<CodeInstruction> Story(IEnumerable<CodeInstruction> instructions, MethodBase original)
        {
            var code = instructions.ToList();
            var add = Method(typeof(Dictionary<BeingData, float>), "Add", typeof(void), typeof(BeingData), typeof(float));
            var pool = AccessTools.Field(typeof(Caches), "WeightedBeingData");
            var call = code.Single(i => i.Calls(add));
            int index = code.IndexOf(call);
            if (!original.IsStatic || !code.Take(index).Last(i => i.opcode == OpCodes.Ldsfld).LoadsField(pool)
                || call.labels.Count != 0 || call.blocks.Count != 0)
                throw new InvalidOperationException("Unexpected patient pool in " + original.Name);
            bool food = original.DeclaringType == typeof(FoodPoisoningStoryEvent);
            code.Insert(index, new CodeInstruction(food ? OpCodes.Ldarg_1 : OpCodes.Ldarg_0));
            call.opcode = OpCodes.Call;
            call.operand = AccessTools.Method(typeof(OrganDiseaseSys), food ? nameof(AddFood) : nameof(AddSpace));
            return code;
        }

        private static bool Filter(BeingData data, DamageType dmgType, int conditionId,
            bool skipInternal, ref Func<BodyPartSlot, bool> inclusionCheck)
        {
            if (dmgType != DamageType.Organ || !Digestive(conditionId) || inclusionCheck == null) return true;
            var native = inclusionCheck;
            bool Allowed(BodyPartSlot slot) => native(slot) &&
                OrganDiseasePolicy.Wound(slot.InstalledDef?.Id, Severity.Critical) != Severity.Irrelevant;
            foreach (var slot in data.Body.Slots)
            {
                if (!slot.IsPartRemoved && (!skipInternal || !slot.IsInternal) && slot.Size > 0f && Allowed(slot))
                {
                    inclusionCheck = Allowed;
                    return true;
                }
            }
            return false;
        }

        private static bool Reduce(BodyPartSlot partHit, DamageType dmgType, ref Severity sev, int conditionId)
        {
            if (dmgType != DamageType.Organ || !Digestive(conditionId)) return true;
            sev = OrganDiseasePolicy.Wound(partHit.InstalledDef?.Id, sev);
            return sev != Severity.Irrelevant;
        }

        // Feed the adjusted target back to Core's existing lock/release logic.
        private static Severity ToxinTarget(BodyPartSlot slot, Severity illness) =>
            OrganDiseasePolicy.Wound(slot.InstalledDef?.Id, ConditionToxemia.WantedSeverity(slot.Type.IdH, illness));

        private static IEnumerable<CodeInstruction> Toxemia(IEnumerable<CodeInstruction> instructions)
        {
            var code = instructions.ToList();
            var wanted = Method(typeof(ConditionToxemia), "WantedSeverity", typeof(Severity), typeof(int), typeof(Severity));
            var call = code.Single(i => i.Calls(wanted));
            int n = code.IndexOf(call);
            if (n < 5 || !code[n-5].IsLdloc() ||
                !code[n-4].LoadsField(AccessTools.Field(typeof(BodyPartSlot), "Type")) ||
                !code[n-3].LoadsField(AccessTools.Field(typeof(BodyPartType), "IdH")) ||
                !code[n-2].IsLdarg(0) || !code[n-1].LoadsField(AccessTools.Field(typeof(ConditionState), "Severity")) ||
                code.Skip(n-4).Take(5).Any(i => i.labels.Count != 0 || i.blocks.Count != 0))
                throw new InvalidOperationException("Unexpected toxin wound target");
            code.RemoveRange(n-4, 2);
            call.operand = AccessTools.Method(typeof(OrganDiseaseSys), nameof(ToxinTarget));
            return code;
        }

        // Reuse only the existing-being initializer. Never call InitializeForNew (blood)
        // or the full Health tick (treatment planning, fatigue and filtration).
        private static void VerifyHealth()
        {
            var type = typeof(AINeedHealth);
            var init = Method(type, "InitializeFor", typeof(void), typeof(BeingData));
            var curves = Method(type, "AssignCurves", typeof(void));
            var rates = Method(type, "UpdateImmunity", typeof(void), typeof(BeingData));
            var body = PatchProcessor.GetOriginalInstructions(init).Where(i => i.opcode != OpCodes.Nop).ToArray();
            if (body.Length != 6 || !body[0].IsLdarg(0) || !body[1].Calls(curves) ||
                !body[2].IsLdarg(0) || !body[3].IsLdarg(1) || !body[4].Calls(rates) || body[5].opcode != OpCodes.Ret)
                throw new InvalidOperationException("Health initialization no longer limited to immunity");
        }

        private static void Refresh(BeingData __instance)
        {
            var b = __instance;
            if (b.Species?.Id != "Androids" || b.SkipSimulate || !b.Body.IsAlive ||
                !b.HasNeed(NeedIdH.Maintenance) || b.HasNeed(NeedIdH.Health)) return;
            if (Registries.AINeeds.FastGet(NeedIdH.Health) is AINeedHealth health)
                health.InitializeFor(b);
        }

        private static void Weekly(BeingData data, long ticks)
        {
            if (ticks % Consts.TicksPerWeek == 0) Refresh(data);
        }
    }
}
