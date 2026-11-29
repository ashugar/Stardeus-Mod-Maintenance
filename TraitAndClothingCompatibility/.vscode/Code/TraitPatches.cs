using System;
using System.Collections.Generic;
using Game.Components;
using Game.CodeGen;
using Game.Constants;
using Game.Data;
using Game.Systems.AI;
using Game.Systems.Creatures;
using Game.Systems.Items;
using Game.Systems.Policies;
using Game.Systems.Traits;

namespace TraitAndClothingCompatibility {
    // Notifications only. Core remains responsible for applying/removing traits.
    internal static class TraitAddedPatch {
        internal static void Postfix(BeingTraits __instance) => TaccSystem.Instance?.OnTraitChanged(__instance);
    }
    internal static class TraitRemovedPatch {
        internal static void Postfix(BeingTraits __instance) => TaccSystem.Instance?.OnTraitChanged(__instance);
    }

    internal static class EquipmentSearchScopePatch {
        [ThreadStatic]
        private static GameState forbiddenScope;

        internal struct SearchState {
            internal GameState Previous;
            internal bool Entered;
        }

        internal static bool AllowsForbidden(GameState state) =>
            state != null && ReferenceEquals(forbiddenScope, state) && TaccSystem.ActiveFor(state) != null;

        internal static void Prefix(GameState __0, AIAgentComp agent, out SearchState __state) {
            __state = new SearchState { Previous = forbiddenScope, Entered = true };
            TaccSystem current = TaccSystem.ActiveFor(__0);
            forbiddenScope = current != null && ReferenceEquals(agent?.S, __0)
                && (ReferenceEquals(forbiddenScope, __0)
                    || current.AllowsForbiddenEquipment(agent.BeingData)) ? __0 : null;
        }

        internal static Exception Finalizer(Exception __exception, SearchState __state) {
            if (__state.Entered) forbiddenScope = __state.Previous;
            return __exception;
        }
    }

    internal static class EquipmentSearchForbiddenGetterPatch {
        internal static void Postfix(StorableObjComp __instance, ref bool __result) {
            if (EquipmentSearchScopePatch.AllowsForbidden(__instance.S)) __result = false;
        }
    }

    internal static class MoodFirstEquipmentPatch {
        internal static bool Prefix(InventoryItemSlot __instance, ObjData a, ObjData b, ref ObjData __result) {
            BeingData wearer = __instance?.Inventory?.Owner;
            if (__instance?.Type?.Worn != true || a == null || b == null
                    || TaccSystem.ActiveFor(wearer?.Being?.S)?.ManagesEquipment(wearer) != true) return true;
            int aMood = LoadoutMood(__instance, a, wearer);
            int bMood = LoadoutMood(__instance, b, wearer);
            if (aMood == bMood) return true;
            __result = bMood > aMood ? b : a;
            return false;
        }

        private static int LoadoutMood(InventoryItemSlot replacing, ObjData candidate, BeingData wearer) {
            var items = new List<ClothingMoodState>();
            foreach (InventoryItemSlot slot in replacing.Inventory.Equipment.Values) {
                if (ReferenceEquals(slot, replacing)) continue;
                Add(items, slot?.ObjData, wearer);
            }
            Add(items, candidate, wearer);
            int tatteredMood = wearer.HasTrait(TraitIdH.Fastidious)
                ? Tunables.WornGearMoodTatteredFastidious : Tunables.WornGearMoodTattered;
            int adjustment = wearer.HasTrait(TraitIdH.Optimist) ? 1
                : wearer.HasTrait(TraitIdH.Pessimist) ? -1 : 0;
            return ClothingMoodPriority.Score(items, ItemOwnership.SecondHandMoodFor(wearer),
                ItemOwnership.DeadMansMoodFor(wearer), tatteredMood, adjustment);
        }

        private static void Add(List<ClothingMoodState> items, ObjData item, BeingData wearer) {
            if (!ItemOwnership.TracksOwnership(item)) return;
            bool dead = ItemOwnership.IsDeadMansGear(item);
            items.Add(new ClothingMoodState(dead,
                !dead && ItemOwnership.IsSecondHandFor(item, wearer), item.IsTattered));
        }
    }

    internal static class ManagedEquipmentUrgencyPatch {
        internal sealed class GoalAdjustment {
            internal long ActivationTick = long.MinValue;
            internal bool HasAvailableCandidate;
            internal bool Adjusted;
        }

        internal static void Postfix(AINeedEquipment __instance, GameState s, BeingData data, long ticks) {
            TaccSystem current = TaccSystem.ActiveFor(s);
            if (current == null || !ReferenceEquals(data?.Being?.S, s)) return;
            AIAgentComp agent = data?.Being?.AIAgent;
            if (agent == null || !agent.BB.TryNeedGoal(__instance.IdH, out AIGoal goal)) return;

            var adjustments = current.EquipmentAdjustments;
            bool managed = current.ManagesEquipment(data);
            bool hasEmptyWorn = managed && HasEmptyAutomaticWornSlot(s, data);
            if (!adjustments.TryGetValue(goal, out GoalAdjustment adjustment)) {
                if (!managed || !hasEmptyWorn) return;
                adjustment = new GoalAdjustment();
                adjustments.Add(goal, adjustment);
            }

            if (managed && hasEmptyWorn && data.Inventory.IsNaked
                    && adjustment.ActivationTick != goal.CreatedAt) {
                adjustment.ActivationTick = goal.CreatedAt;
                adjustment.HasAvailableCandidate = HasAvailableWornCandidate(s, agent);
            }

            EquipmentUrgencyDecision decision = EquipmentUrgencyRules.Decide(managed, hasEmptyWorn,
                data.Inventory?.IsNaked == true, adjustment.HasAvailableCandidate);
            if (decision.Adjust) {
                goal.GoalPriority = decision.GoalPriority;
                goal.WithInterrupt(decision.InterruptPriority, 240);
                adjustment.Adjusted = true;
            } else if (adjustment.Adjusted) {
                goal.GoalPriority = (byte)(data?.Inventory?.IsNaked == true ? 5 : 2);
                goal.WithInterrupt(1, 240);
                adjustment.Adjusted = false;
                adjustment.HasAvailableCandidate = false;
                adjustments.Remove(goal);
            }
        }

        private static bool HasEmptyAutomaticWornSlot(GameState s, BeingData data) {
            foreach (InventoryItemSlot slot in data.Inventory.Equipment.Values) {
                if (slot?.Type?.Worn != true || slot.ObjData != null) continue;
                EquipmentSlotPolicy policy = s.Query.EquipmentPolicyFor.Ask(data, slot.Type);
                if (policy != null && policy.Mode != AutoEquipMode.Manual) return true;
            }
            return false;
        }

        private static bool HasAvailableWornCandidate(GameState s, AIAgentComp agent) {
            bool allowForbidden = TaccSystem.Instance?.AllowsForbiddenEquipment(agent.BeingData) == true;
            var rejected = new HashSet<uint>();
            var result = new ObjData[1];
            foreach (KeyValuePair<int, InventoryItemSlot> entry in agent.BeingData.Inventory.Equipment) {
                InventoryItemSlot slot = entry.Value;
                if (slot?.Type?.Worn != true || slot.ObjData != null) continue;
                EquipmentSlotPolicy policy = s.Query.EquipmentPolicyFor.Ask(agent.BeingData, slot.Type);
                if (policy == null || policy.Mode == AutoEquipMode.Manual) continue;

                while (true) {
                    result[0] = null;
                    int count = s.Query.FindCompatibleEquipment.Ask(agent, entry.Key, result, rejected, null);
                    if (count == 0 || result[0] == null) break;
                    ObjData candidate = result[0];
                    if (allowForbidden || candidate.Obj?.StorableObj?.IsForbidden != true) return true;
                    if (!rejected.Add(candidate.Id)) break;
                }
            }
            return false;
        }
    }
}
