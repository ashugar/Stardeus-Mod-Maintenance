using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Game;
using Game.Components;
using Game.Components.Upgrades;
using Game.Constants;
using Game.Data;
using Game.Systems;
using Game.Systems.Crafting;
using Game.Utils;
using KL.Utils;

namespace PlanningOverhaul;

public sealed partial class PlanningOverhaulSys
{
    private enum PostRotationConfigurationPhase
    {
        None,
        Production,
        Transporters,
        Upgrades,
        Planters,
        QuantumStorage
    }

    private sealed class ConfigurationPassResult
    {
        internal int Planned;
        internal int Changed;
        internal int Pending;
        internal int MissingMetadata;
        internal int Skipped;
        internal string FirstWait;
        internal string FirstSkip;
    }

    private PostRotationConfigurationPhase postRotationConfigurationPhase;
    private bool postRotationConfigurationCompletedPendingStatus;
    private ConfigurationPassResult lastProductionConfigurationResult;
    private ConfigurationPassResult lastTransporterConfigurationResult;
    private ConfigurationPassResult lastUpgradeConfigurationResult;
    private ConfigurationPassResult lastPlanterConfigurationResult;
    private ConfigurationPassResult lastQuantumStorageConfigurationResult;
    private readonly HashSet<string> optionalBlueprintDiagnostics =
        new(StringComparer.Ordinal);
    private int planterMetadataMissingCount;
    private static readonly FieldInfo PlanterPlantDefIdField = typeof(PlanterComp).GetField(
        "plantDefId", BindingFlags.Instance | BindingFlags.NonPublic);
    private static readonly HashSet<string> ExternallyManagedProductionDefinitionIds =
        new(StringComparer.Ordinal)
        {
            "Objects/Devices/NanoFabricator",
            "Objects/Devices/NanoFoundry",
            "Objects/Devices/NanoCloningPod"
        };

    private bool IsExternallyManagedProductionQueue(string definitionId)
    {
        return !string.IsNullOrWhiteSpace(definitionId)
            && ExternallyManagedProductionDefinitionIds.Contains(definitionId)
            && IsAutoFactoryAssemblyLoaded();
    }

    private void CaptureBuildingConfiguration(Tile tile, PlanEntry entry)
    {
        if (IsQuantumFilterEndpoint(tile.DefinitionId))
        {
            if (tile.TryGetComponent(out MatHaulTargetComp material))
                entry.MaterialStorageFilter = new StorageFilterPlan((int)material.Mode,
                    material.SelectedFilterTypes().Select(type => type.Id));
            if (tile.TryGetComponent(out ObjHaulTargetComp obj))
                entry.ObjectStorageFilter = new StorageFilterPlan((int)obj.Mode,
                    obj.SelectedFilterDefs().Select(def => def.Id), ObjectFilterFlags(obj));
        }

        if (tile.TryGetComponent(out UpgradesComp upgrades)
                && upgrades.Upgrades != null)
            entry.InstalledUpgradeSlots.AddRange(upgrades.Upgrades);

        if (!IsExternallyManagedProductionQueue(tile.DefinitionId)
                && tile.TryGetComponent(out MultiCrafterComp crafter))
        {
            var production = new ProductionPlan();
            var settings = crafter.Settings;
            if (settings != null)
            {
                production.TaskPriority = settings.TaskPriority;
                production.IdleWarning = settings.IsIdleWarnOn;
                production.IgnoreUnconfigured = settings.IsIgnoreUnconfiguredOn;
            }

            var orders = crafter.Orders;
            if (orders != null)
            {
                for (int i = 0; i < orders.Count; i++)
                {
                    CraftingOrder order = orders[i];
                    if (order?.Demand?.Craftable == null) continue;
                    production.Orders.Add(new ProductionOrderPlan
                    {
                        Order = i,
                        CraftableId = order.Demand.Craftable.Id,
                        DemandType = (int)order.Demand.Type,
                        AmountWanted = order.Demand.AmountWanted,
                        BatchSize = order.Demand.BatchSize,
                        ColorId = order.Demand.ColorId,
                        Paused = order.State == CraftingOrderState.Paused,
                        SuppressDeficitWarning = order.SuppressDeficitWarning
                    });
                }
            }

            entry.Production = production;
        }

        if (tile.TryGetComponent(out TeleporterComp _))
        {
            entry.HasTransporterConfiguration = true;
            if (tile.TryGetComponent(out TileLabelComp label))
                entry.TransporterLabel = label.Label;
        }

        if (tile.TryGetComponent(out PlanterComp planter))
        {
            string plantDefId = GetPlanterPlantDefId(planter);
            if (!planter.IsConfigured || !string.IsNullOrWhiteSpace(plantDefId))
            {
                entry.HasPlanterConfiguration = true;
                entry.PlanterPlantDefId = plantDefId;
                entry.PlanterAutoHarvest = planter.IsAutoHarvest;
            }
        }
    }

    private static int CaptureTransporterLinks(IEnumerable<Tile> capturedTiles,
        IReadOnlyDictionary<int, PlanEntry> entryByTileId)
    {
        int skippedExternal = 0;
        foreach (Tile tile in capturedTiles)
        {
            if (!entryByTileId.TryGetValue(tile.Id, out PlanEntry entry)
                    || !tile.TryGetComponent(out TeleporterComp teleporter)
                    || teleporter.Outbound?.Tile == null) continue;
            Tile target = EntityUtils.ParentObj(teleporter.Outbound.Tile);
            if (target != null && entryByTileId.TryGetValue(target.Id,
                    out PlanEntry targetEntry))
                entry.TransporterOutboundPosition = targetEntry.Position;
            else
                skippedExternal++;
        }
        return skippedExternal;
    }

    private static PlanEntry ClonePlanEntry(PlanEntry source, bool issuedByPlan)
    {
        var result = new PlanEntry
        {
            RoomId = source.RoomId,
            Position = source.Position,
            Rotation = source.Rotation,
            Layer = source.Layer,
            DefId = source.DefId,
            IssuedByPlan = issuedByPlan,
            HasTransporterConfiguration = source.HasTransporterConfiguration,
            TransporterLabel = source.TransporterLabel,
            TransporterOutboundPosition = source.TransporterOutboundPosition,
            Production = CloneProductionPlan(source.Production),
            HasPlanterConfiguration = source.HasPlanterConfiguration,
            PlanterPlantDefId = source.PlanterPlantDefId,
            PlanterAutoHarvest = source.PlanterAutoHarvest,
            MaterialStorageFilter = source.MaterialStorageFilter,
            ObjectStorageFilter = source.ObjectStorageFilter
        };
        result.InstalledUpgradeSlots.AddRange(source.InstalledUpgradeSlots);
        return result;
    }

    private static ProductionPlan CloneProductionPlan(ProductionPlan source)
    {
        if (source == null) return null;
        var result = new ProductionPlan
        {
            TaskPriority = source.TaskPriority,
            IdleWarning = source.IdleWarning,
            IgnoreUnconfigured = source.IgnoreUnconfigured
        };
        result.Orders.AddRange(source.Orders.Select(order => new ProductionOrderPlan
        {
            Order = order.Order,
            CraftableId = order.CraftableId,
            DemandType = order.DemandType,
            AmountWanted = order.AmountWanted,
            BatchSize = order.BatchSize,
            ColorId = order.ColorId,
            Paused = order.Paused,
            SuppressDeficitWarning = order.SuppressDeficitWarning
        }));
        return result;
    }

    private GameSystem FindOptionalBlueprintSystem(string assembly, string type, string id)
    {
        return S?.Sys?.Active.FirstOrDefault(system => ReferenceEquals(system.S, S)
            && system.Id == id && system.GetType().FullName == type
            && system.GetType().Assembly.GetName().Name == assembly);
    }

    private sealed class AutoFactoryBlueprintApi
    {
        internal readonly GameSystem System;
        internal readonly MethodInfo Products;
        internal readonly MethodInfo Key;
        internal readonly MethodInfo GetTarget;
        internal readonly MethodInfo GetPriority;
        internal readonly MethodInfo SetTarget;
        internal readonly MethodInfo SetPriority;

        internal AutoFactoryBlueprintApi(GameSystem system)
        {
            System = system;
            Type type = system.GetType();
            Products = Find(type, "EligibleTargetProducts", typeof(IReadOnlyList<Def>));
            Key = Find(type, "TargetKey", typeof(string), true, typeof(Def));
            GetTarget = Find(type, "GetProductionTarget", typeof(int), false, typeof(Def));
            GetPriority = Find(type, "GetProductionPriority", typeof(int), false, typeof(Def));
            SetTarget = Find(type, "SetProductionTarget", typeof(void), false,
                typeof(Def), typeof(int));
            SetPriority = Find(type, "SetProductionPriority", typeof(void), false,
                typeof(Def), typeof(int));
        }

        internal bool IsAvailable => Products != null && Key != null && GetTarget != null
            && GetPriority != null && SetTarget != null && SetPriority != null;

        private static MethodInfo Find(Type type, string name, Type returns,
            bool isStatic = false, params Type[] parameters)
        {
            var flags = BindingFlags.DeclaredOnly | BindingFlags.Public | BindingFlags.NonPublic
                | (isStatic ? BindingFlags.Static : BindingFlags.Instance);
            MethodInfo method = type.GetMethod(name, flags, null, parameters, null);
            return method?.ReturnType == returns && !method.ContainsGenericParameters
                ? method : null;
        }

        internal Dictionary<string, Def> ProductsByKey()
        {
            var result = new Dictionary<string, Def>(StringComparer.Ordinal);
            var ambiguous = new HashSet<string>(StringComparer.Ordinal);
            if (Products.Invoke(System, null) is not IReadOnlyList<Def> products)
                return result;
            foreach (Def product in products)
            {
                if (product == null
                        || Key.Invoke(null, new object[] { product }) is not string key
                        || string.IsNullOrWhiteSpace(key) || ambiguous.Contains(key)) continue;
                if (!result.TryGetValue(key, out Def prior))
                    result.Add(key, product);
                else if (!ReferenceEquals(product, prior))
                {
                    result.Remove(key);
                    ambiguous.Add(key);
                }
            }
            return result;
        }

        internal int Read(MethodInfo method, Def product) =>
            (int)method.Invoke(System, new object[] { product });

        internal void Write(MethodInfo method, Def product, int value) =>
            method.Invoke(System, new object[] { product, value });
    }

    private AutoFactoryBlueprintApi GetAutoFactoryBlueprintApi(out string problem)
    {
        problem = null;
        GameSystem system = FindOptionalBlueprintSystem("AutoFactory",
            "AutoFactory.AutoFactorySys", "AutoFactorySys");
        if (system == null) return null;
        var api = new AutoFactoryBlueprintApi(system);
        if (api.IsAvailable) return api;
        problem = "The active Auto Factory does not expose the expected Production Goal methods.";
        return null;
    }

    private List<AutoFactoryGoalPlan> CaptureAutoFactoryGoals()
    {
        try
        {
            AutoFactoryBlueprintApi api = GetAutoFactoryBlueprintApi(out string problem);
            ReportOptionalBlueprintProblem(problem);
            var result = new List<AutoFactoryGoalPlan>();
            if (api == null) return result;
            foreach (var product in api.ProductsByKey().OrderBy(pair => pair.Key,
                         StringComparer.Ordinal))
            {
                int target = api.Read(api.GetTarget, product.Value);
                int priority = api.Read(api.GetPriority, product.Value);
                if (target > 0 || priority > 0)
                    result.Add(new AutoFactoryGoalPlan(product.Key, target, priority));
            }
            return result;
        }
        catch (Exception ex) when (IsOptionalGoalApiFailure(ex))
        {
            ReportOptionalBlueprintProblem("Auto Factory Production Goal capture failed; no goals were captured.");
            return new List<AutoFactoryGoalPlan>();
        }
    }

    private static bool IsOptionalGoalApiFailure(Exception exception) =>
        exception is TargetInvocationException or AmbiguousMatchException
            or MemberAccessException or ArgumentException;

    private string RestoreAutoFactoryBlueprintGoalsAtCompletion()
    {
        if (autoFactoryGoals.Count == 0) return null;
        var result = new ConfigurationPassResult();
        try
        {
            AutoFactoryBlueprintApi api = GetAutoFactoryBlueprintApi(out string problem);
            if (api == null)
            {
                ReportOptionalBlueprintProblem(problem);
                return problem;
            }
            Dictionary<string, Def> products = api.ProductsByKey();
            foreach (AutoFactoryGoalPlan goal in autoFactoryGoals)
            {
                result.Planned++;
                if (!products.TryGetValue(goal.Key, out Def product))
                {
                    RecordOptionalSkip(result, 1,
                        "Some saved Auto Factory products are unavailable or ambiguous in this world.");
                    continue;
                }
                int existingTarget = api.Read(api.GetTarget, product);
                int existingPriority = api.Read(api.GetPriority, product);
                if (existingTarget == goal.Target && existingPriority == goal.Priority) continue;
                if (existingTarget != goal.Target)
                    api.Write(api.SetTarget, product, goal.Target);
                if (existingPriority != goal.Priority)
                    api.Write(api.SetPriority, product, goal.Priority);
                result.Changed++;
            }
        }
        catch (Exception ex) when (IsOptionalGoalApiFailure(ex))
        {
            RecordOptionalSkip(result, 1,
                "Auto Factory Production Goal restore stopped because the active API failed.");
        }
        return "Auto Factory Production Goals changed: " + result.Changed + "."
            + (result.FirstSkip == null ? string.Empty : " " + result.FirstSkip);
    }

    private bool IsQuantumFilterEndpoint(string defId)
    {
        if (string.IsNullOrWhiteSpace(defId)) return false;
        Def def = The.Defs.TryGet(defId);
        if (def == null) return false;
        const string assembly = "QuantumStorage";
        if (EntityUtils.HasComponent(def, "StorageRelayNode"))
            return FindOptionalBlueprintSystem(assembly,
                "Game.Systems.QuantumStorage.Relays.StorageRelaySys", "StorageRelaySys") != null;
        if (!EntityUtils.HasComponent(def, "QuantumStorageNode")) return false;
        return FindOptionalBlueprintSystem(assembly,
            "Game.Systems.QuantumStorage.QuantumStorageNetworkSys", "QuantumStorageNetworkSys") != null
            || FindOptionalBlueprintSystem(assembly,
                "Game.Systems.QuantumStorage.QuantumObjectStorageNetworkSys",
                "QuantumObjectStorageNetworkSys") != null;
    }

    private static bool HasStorageFilterPlan(PlanEntry entry) =>
        entry.MaterialStorageFilter != null || entry.ObjectStorageFilter != null;

    private static int ObjectFilterFlags(ObjHaulTargetComp target) =>
        (target.ForbidSecondHand ? 1 : 0) | (target.ForbidDeadMans ? 2 : 0)
        | (target.ForbidCrippled ? 4 : 0) | (target.ForbidScarred ? 8 : 0);

    private static bool TryResolveStorageFilters(Tile tile, PlanEntry entry,
        out HashSet<MatType> materials, out HashSet<Def> objects, out string problem)
    {
        materials = null;
        objects = null;
        problem = "A saved Quantum Storage endpoint no longer exposes its filter controls.";
        if (entry.MaterialStorageFilter != null && !tile.TryGetComponent(out MatHaulTargetComp _))
            return false;
        if (entry.ObjectStorageFilter != null && !tile.TryGetComponent(out ObjHaulTargetComp _))
            return false;

        problem = "A saved Quantum Storage filter contains a definition unavailable in this world.";
        if (entry.MaterialStorageFilter is StorageFilterPlan material)
        {
            materials = new HashSet<MatType>();
            foreach (string id in material.Ids)
            {
                if (!MatType.Known.TryGetValue(id, out MatType type)) return false;
                materials.Add(type);
            }
        }
        if (entry.ObjectStorageFilter is StorageFilterPlan obj)
        {
            objects = new HashSet<Def>();
            foreach (string id in obj.Ids)
            {
                Def def = The.Defs.TryGet(id);
                if (def == null || !string.Equals(def.Id, id, StringComparison.Ordinal))
                    return false;
                objects.Add(def);
            }
        }
        problem = null;
        return true;
    }

    private static bool StorageFiltersMatch(Tile tile, PlanEntry entry,
        HashSet<MatType> materials, HashSet<Def> objects)
    {
        if (materials != null && tile.TryGetComponent(out MatHaulTargetComp material)
                && ((int)material.Mode != entry.MaterialStorageFilter.Mode
                    || !materials.SetEquals(material.SelectedFilterTypes()))) return false;
        if (objects != null && tile.TryGetComponent(out ObjHaulTargetComp obj)
                && ((int)obj.Mode != entry.ObjectStorageFilter.Mode
                    || ObjectFilterFlags(obj) != entry.ObjectStorageFilter.Flags
                    || !objects.SetEquals(obj.SelectedFilterDefs()))) return false;
        return true;
    }

    private static void ApplyStorageFilters(Tile tile, PlanEntry entry,
        HashSet<MatType> materials, HashSet<Def> objects)
    {
        if (materials != null && tile.TryGetComponent(out MatHaulTargetComp material))
        {
            ApplyFilterSelection(material.SelectedFilterTypes(), materials, material.SetFilterState);
            var mode = (StorageFilterMode)entry.MaterialStorageFilter.Mode;
            if (material.Mode != mode) material.SetFilterMode(mode);
        }
        if (objects != null && tile.TryGetComponent(out ObjHaulTargetComp obj))
        {
            ApplyFilterSelection(obj.SelectedFilterDefs(), objects, obj.SetFilterState);
            int flags = entry.ObjectStorageFilter.Flags;
            bool flagsChanged = ObjectFilterFlags(obj) != flags;
            if (flagsChanged)
            {
                obj.ForbidSecondHand = (flags & 1) != 0;
                obj.ForbidDeadMans = (flags & 2) != 0;
                obj.ForbidCrippled = (flags & 4) != 0;
                obj.ForbidScarred = (flags & 8) != 0;
            }
            var mode = (StorageFilterMode)entry.ObjectStorageFilter.Mode;
            // Quantum Storage observes this native setter and invalidates hauling settings.
            if (obj.Mode != mode || flagsChanged) obj.SetFilterMode(mode);
        }
    }

    private static void ApplyFilterSelection<T>(IEnumerable<T> current,
        HashSet<T> desired, Action<T, bool> setState)
    {
        var selected = new HashSet<T>(current);
        foreach (T item in selected)
            if (!desired.Contains(item)) setState(item, false);
        foreach (T item in desired)
            if (!selected.Contains(item)) setState(item, true);
    }

    private ConfigurationPassResult RunQuantumStorageConfigurationPass()
    {
        var result = new ConfigurationPassResult();
        var seen = new HashSet<int>();
        foreach (PlanEntry entry in planIndex.StorageFilterEntries)
        {
            if (!IsQuantumFilterEndpoint(entry.DefId)) continue;
            result.Planned++;
            if (!IsEquipmentEntrySatisfied(entry))
            {
                RecordConfigurationWait(result, entry, "is waiting for its storage endpoint");
                continue;
            }
            Tile tile = ExistingAt(entry);
            if (tile == null || !seen.Add(tile.Id)) continue;
            if (!TryResolveStorageFilters(tile, entry, out var material, out var objects,
                    out string problem))
            {
                RecordOptionalSkip(result, 1, problem);
                continue;
            }
            if (StorageFiltersMatch(tile, entry, material, objects)) continue;
            ApplyStorageFilters(tile, entry, material, objects);
            result.Changed++;
        }
        return result;
    }

    private void ReportOptionalBlueprintProblem(string problem)
    {
        if (problem != null && optionalBlueprintDiagnostics.Add(problem))
            PlanningOverhaulLog.Info(problem);
    }

    private void RecordOptionalSkip(ConfigurationPassResult result, int count, string problem)
    {
        result.Skipped += count;
        result.FirstSkip ??= problem;
        ReportOptionalBlueprintProblem(problem);
    }

    private string DescribeQuantumStorageCompletionSkips()
    {
        ConfigurationPassResult result = lastQuantumStorageConfigurationResult;
        return result?.Skipped > 0
            ? "Quantum Storage filter settings skipped: " + result.Skipped + ". "
                + result.FirstSkip
            : null;
    }

    private bool HasPlannedConfiguration(PlanEntry entry)
    {
        return entry != null && (entry.HasTransporterConfiguration
            || entry.HasPlanterConfiguration
            || (HasStorageFilterPlan(entry) && IsQuantumFilterEndpoint(entry.DefId))
            || (entry.Production != null
                && !IsExternallyManagedProductionQueue(entry.DefId))
            || entry.InstalledUpgradeSlots.Any(id => !string.IsNullOrWhiteSpace(id)));
    }

    private bool RoomHasPendingConfiguration(int roomId)
    {
        return planIndex.EntriesForRoom(roomId).Any(entry =>
            HasPlannedConfiguration(entry)
            && IsEquipmentEntrySatisfied(entry)
            && !IsPlannedConfigurationComplete(entry, out _));
    }

    private bool HasPendingPlannedConfiguration()
    {
        return planIndex.ConfiguredEntries.Any(entry => HasPlannedConfiguration(entry)
            && IsEquipmentEntrySatisfied(entry)
            && !IsPlannedConfigurationComplete(entry, out _));
    }

    private bool IsPlannedConfigurationComplete(PlanEntry entry, out string reason)
    {
        reason = null;
        Tile tile = ExistingAt(entry);
        if (tile?.IsConstructed != true)
        {
            reason = "the building is not constructed";
            return false;
        }

        if (!AreProductionSettingsComplete(tile, entry.Production, out reason))
            return false;
        if (!IsTransporterConfigurationComplete(tile, entry, out reason))
            return false;
        if (!AreUpgradeSettingsComplete(tile, entry, out reason))
            return false;
        if (!IsPlanterConfigurationComplete(tile, entry, out reason))
            return false;
        if (HasStorageFilterPlan(entry) && IsQuantumFilterEndpoint(entry.DefId)
                && TryResolveStorageFilters(tile, entry, out var material, out var objects,
                    out _)
                && !StorageFiltersMatch(tile, entry, material, objects))
        {
            reason = "Quantum Storage filters have not been restored";
            return false;
        }
        return true;
    }

    private bool AreProductionSettingsComplete(Tile tile,
        ProductionPlan plan, out string reason)
    {
        reason = null;
        if (plan == null) return true;
        if (IsExternallyManagedProductionQueue(tile?.DefinitionId)) return true;
        if (!tile.TryGetComponent(out MultiCrafterComp crafter))
        {
            reason = "the saved production component is unavailable";
            return false;
        }
        CrafterConfig settings = crafter.Settings;
        if (settings == null)
        {
            reason = "the production controls are not ready";
            return false;
        }
        if (settings.TaskPriority != plan.TaskPriority
                || settings.IsIdleWarnOn != plan.IdleWarning
                || settings.IsIgnoreUnconfiguredOn != plan.IgnoreUnconfigured)
        {
            reason = "production controls have not been restored";
            return false;
        }
        ProductionOrderPlan[] desired = plan.Orders.OrderBy(order => order.Order).ToArray();
        List<CraftingOrder> actualOrders = crafter.Orders;
        if ((actualOrders?.Count ?? 0) != desired.Length)
        {
            reason = "the production order list has not been restored";
            return false;
        }
        for (int i = 0; i < desired.Length; i++)
        {
            CraftingOrder actual = actualOrders[i];
            ProductionOrderPlan expected = desired[i];
            if (actual?.Demand?.Craftable == null
                    || actual.Demand.Craftable.Id != expected.CraftableId
                    || (int)actual.Demand.Type != expected.DemandType
                    || actual.Demand.AmountWanted != expected.AmountWanted
                    || actual.Demand.BatchSize != expected.BatchSize
                    || !SameOptionalText(actual.Demand.ColorId, expected.ColorId)
                    || (actual.State == CraftingOrderState.Paused) != expected.Paused
                    || actual.SuppressDeficitWarning != expected.SuppressDeficitWarning)
            {
                reason = "production order " + (i + 1) + " differs from the blueprint";
                return false;
            }
        }
        return true;
    }

    private static bool AreUpgradeSettingsComplete(Tile tile, PlanEntry entry,
        out string reason)
    {
        reason = null;
        if (!entry.InstalledUpgradeSlots.Any(id => !string.IsNullOrWhiteSpace(id)))
            return true;
        if (!tile.TryGetComponent(out UpgradesComp upgrades))
        {
            reason = "the saved upgrade component is unavailable";
            return false;
        }
        foreach (IGrouping<string, string> planned in entry.InstalledUpgradeSlots
                     .Where(id => !string.IsNullOrWhiteSpace(id))
                     .GroupBy(id => id, StringComparer.Ordinal))
        {
            int required = planned.Count();
            int installed = CountUpgrade(upgrades.Upgrades, planned.Key);
            if (installed >= required) continue;
            int pending = CountUpgrade(upgrades.PendingUpgrades, planned.Key);
            reason = pending > 0
                ? "upgrade “" + UpgradeName(planned.Key) + "” is being installed ("
                    + installed + " installed, " + pending + " pending, "
                    + required + " planned)"
                : "upgrade “" + UpgradeName(planned.Key) + "” has not been ordered ("
                    + installed + " installed, " + required + " planned)";
            return false;
        }
        return true;
    }

    private bool IsTransporterConfigurationComplete(Tile tile, PlanEntry entry,
        out string reason)
    {
        reason = null;
        if (!entry.HasTransporterConfiguration) return true;
        if (!tile.TryGetComponent(out TeleporterComp teleporter))
        {
            reason = "the saved Transporter component is unavailable";
            return false;
        }
        string actualLabel = tile.TryGetComponent(out TileLabelComp label)
            ? label.Label : null;
        if (!SameOptionalText(actualLabel, entry.TransporterLabel))
        {
            reason = "the Transporter name has not been restored";
            return false;
        }
        if (entry.TransporterOutboundPosition < 0)
        {
            if (teleporter.Outbound == null) return true;
            reason = "the Transporter still has an outbound link not present in the blueprint";
            return false;
        }
        PlanEntry targetEntry = planIndex.TransporterAt(
            entry.TransporterOutboundPosition);
        Tile targetTile = targetEntry == null ? null : ExistingAt(targetEntry);
        if (targetTile?.IsConstructed != true
                || !targetTile.TryGetComponent(out TeleporterComp target))
        {
            reason = "the linked Transporter at "
                + PositionText(entry.TransporterOutboundPosition) + " is not ready";
            return false;
        }
        if (teleporter.Outbound == target) return true;
        reason = "the outbound Transporter link has not been restored";
        return false;
    }

    private static bool IsPlanterConfigurationComplete(Tile tile, PlanEntry entry,
        out string reason)
    {
        reason = null;
        if (!entry.HasPlanterConfiguration) return true;
        if (PlanterPlantDefIdField == null)
        {
            reason = "Core's planter crop setting is unavailable";
            return false;
        }
        if (!tile.TryGetComponent(out PlanterComp planter))
        {
            reason = "the saved planter component is unavailable";
            return false;
        }
        if (!SameOptionalText(GetPlanterPlantDefId(planter), entry.PlanterPlantDefId))
        {
            reason = string.IsNullOrWhiteSpace(entry.PlanterPlantDefId)
                ? "the planter is still configured to grow a crop"
                : "the saved crop has not been selected";
            return false;
        }
        if (planter.IsAutoHarvest != entry.PlanterAutoHarvest)
        {
            reason = "the saved Auto Harvest setting has not been restored";
            return false;
        }
        return true;
    }

    private void BeginPostRotationConfigurationPass()
    {
        postRotationConfigurationCompletedPendingStatus = false;
        lastProductionConfigurationResult = null;
        lastTransporterConfigurationResult = null;
        lastUpgradeConfigurationResult = null;
        lastPlanterConfigurationResult = null;
        postRotationConfigurationPhase = PostRotationConfigurationPhase.Production;
        continuousRoomId = 0;
        ClearContinuousConstructionPreview();
    }

    private void ResetPostRotationConfigurationPass()
    {
        postRotationConfigurationPhase = PostRotationConfigurationPhase.None;
        postRotationConfigurationCompletedPendingStatus = false;
        lastQuantumStorageConfigurationResult = null;
    }

    private bool AdvancePostRotationConfigurationPass(out string outcome)
    {
        ConfigurationPassResult result;
        string passName;
        string nextName;
        switch (postRotationConfigurationPhase)
        {
            case PostRotationConfigurationPhase.Production:
                result = RunProductionConfigurationPass();
                lastProductionConfigurationResult = result;
                passName = "production settings";
                nextName = "Transporter names and links";
                postRotationConfigurationPhase = PostRotationConfigurationPhase.Transporters;
                outcome = "post-rotation-production";
                break;
            case PostRotationConfigurationPhase.Transporters:
                result = RunTransporterConfigurationPass();
                lastTransporterConfigurationResult = result;
                passName = "Transporter names and links";
                nextName = "installed upgrades";
                postRotationConfigurationPhase = PostRotationConfigurationPhase.Upgrades;
                outcome = "post-rotation-transporters";
                break;
            case PostRotationConfigurationPhase.Upgrades:
                result = RunUpgradeConfigurationPass();
                lastUpgradeConfigurationResult = result;
                passName = "installed upgrades";
                nextName = "planter crop and Auto Harvest settings";
                postRotationConfigurationPhase = PostRotationConfigurationPhase.Planters;
                outcome = "post-rotation-upgrades";
                break;
            case PostRotationConfigurationPhase.Planters:
                result = RunPlanterConfigurationPass();
                lastPlanterConfigurationResult = result;
                planterMetadataMissingCount = result.MissingMetadata;
                passName = "planter crop and Auto Harvest settings";
                if (planIndex.StorageFilterEntries.Any(entry => IsQuantumFilterEndpoint(entry.DefId)))
                {
                    nextName = "Quantum Storage filters";
                    postRotationConfigurationPhase = PostRotationConfigurationPhase.QuantumStorage;
                }
                else
                {
                    nextName = null;
                    postRotationConfigurationPhase = PostRotationConfigurationPhase.None;
                }
                outcome = "post-rotation-planters";
                break;
            case PostRotationConfigurationPhase.QuantumStorage:
                result = RunQuantumStorageConfigurationPass();
                lastQuantumStorageConfigurationResult = result;
                passName = "Quantum Storage filters";
                nextName = null;
                postRotationConfigurationPhase = PostRotationConfigurationPhase.None;
                outcome = "post-rotation-quantum-storage";
                break;
            default:
                outcome = "post-rotation-none";
                return true;
        }

        lastStatus = "Post-rotation " + passName + " pass checked "
            + result.Planned + " planned building"
            + (result.Planned == 1 ? string.Empty : "s") + "; changed "
            + result.Changed + "; " + result.Pending + " still waiting.";
        if (result.Changed > 0) RecordActiveWorkRotationChange();
        if (!string.IsNullOrWhiteSpace(result.FirstWait))
            lastStatus += " First wait: " + result.FirstWait;
        if (result.Skipped > 0)
            lastStatus += " Skipped " + result.Skipped + ". " + result.FirstSkip;
        if (result.MissingMetadata > 0)
            lastStatus = AppendPlanterMetadataWarning(lastStatus);
        lastStatus += nextName == null
            ? " Returning to the room construction rotation."
            : " Next: " + nextName + ".";
        return nextName == null;
    }

    private string DescribePendingConfigurationCycle()
    {
        var categories = new List<string>();
        var details = new List<string>();
        AddConfigurationWaitSummary(categories, details, "production settings",
            lastProductionConfigurationResult);
        AddConfigurationWaitSummary(categories, details, "Transporter names or links",
            lastTransporterConfigurationResult);
        AddConfigurationWaitSummary(categories, details, "installed upgrades",
            lastUpgradeConfigurationResult);
        AddConfigurationWaitSummary(categories, details, "planter settings",
            lastPlanterConfigurationResult);
        AddConfigurationWaitSummary(categories, details, "Quantum Storage filters",
            lastQuantumStorageConfigurationResult);
        if (categories.Count == 0)
            return "Saved building settings remain incomplete, but the previous passes did not report an individual wait.";

        string status = "Waiting on " + string.Join("; ", categories) + ".";
        if (details.Count > 0)
            status += " First waits: " + string.Join(" ", details);
        return status;
    }

    private static void AddConfigurationWaitSummary(List<string> categories,
        List<string> details, string category, ConfigurationPassResult result)
    {
        if (result?.Pending <= 0) return;
        categories.Add(result.Pending + " building"
            + (result.Pending == 1 ? string.Empty : "s") + " for " + category);
        if (!string.IsNullOrWhiteSpace(result.FirstWait))
            details.Add(result.FirstWait);
    }

    private ConfigurationPassResult RunProductionConfigurationPass()
    {
        var result = new ConfigurationPassResult();
        var seen = new HashSet<int>();
        foreach (PlanEntry entry in planIndex.ProductionEntries.Where(item =>
                         item.Production != null
                         && !IsExternallyManagedProductionQueue(item.DefId))
                     .OrderBy(item => item.RoomId).ThenBy(item => item.Position))
        {
            result.Planned++;
            if (!IsEquipmentEntrySatisfied(entry))
            {
                RecordConfigurationWait(result, entry,
                    "is waiting for its building to be completed");
                continue;
            }
            Tile tile = ExistingAt(entry);
            if (tile == null || !seen.Add(tile.Id)) continue;
            if (AreProductionSettingsComplete(tile, entry.Production, out _)) continue;
            if (TryApplyProductionSettings(tile, entry.Production, out string problem))
                result.Changed++;
            if (!AreProductionSettingsComplete(tile, entry.Production, out string reason))
                RecordConfigurationWait(result, entry, problem ?? reason);
        }
        return result;
    }

    private ConfigurationPassResult RunTransporterConfigurationPass()
    {
        var result = new ConfigurationPassResult();
        var seen = new HashSet<int>();
        foreach (PlanEntry entry in planIndex.TransporterEntries
                     .OrderBy(item => item.RoomId).ThenBy(item => item.Position))
        {
            result.Planned++;
            if (!IsEquipmentEntrySatisfied(entry))
            {
                RecordConfigurationWait(result, entry,
                    "is waiting for its building to be completed");
                continue;
            }
            Tile tile = ExistingAt(entry);
            if (tile == null || !seen.Add(tile.Id)) continue;
            if (IsTransporterConfigurationComplete(tile, entry, out _)) continue;
            if (TryApplyTransporterConfiguration(tile, entry, out string problem))
                result.Changed++;
            if (!IsTransporterConfigurationComplete(tile, entry, out string reason))
                RecordConfigurationWait(result, entry, problem ?? reason);
        }
        return result;
    }

    private ConfigurationPassResult RunUpgradeConfigurationPass()
    {
        var result = new ConfigurationPassResult();
        var seen = new HashSet<int>();
        foreach (PlanEntry entry in planIndex.UpgradeEntries
                     .OrderBy(item => item.RoomId).ThenBy(item => item.Position))
        {
            result.Planned++;
            if (!IsEquipmentEntrySatisfied(entry))
            {
                RecordConfigurationWait(result, entry,
                    "is waiting for its building to be completed");
                continue;
            }
            Tile tile = ExistingAt(entry);
            if (tile == null || !seen.Add(tile.Id)) continue;
            if (AreUpgradeSettingsComplete(tile, entry, out _)) continue;
            if (TryOrderMissingUpgrades(tile, entry, out string problem))
                result.Changed++;
            if (!AreUpgradeSettingsComplete(tile, entry, out string reason))
                RecordConfigurationWait(result, entry, problem ?? reason);
        }
        return result;
    }

    private ConfigurationPassResult RunPlanterConfigurationPass()
    {
        var result = new ConfigurationPassResult();
        var seen = new HashSet<int>();
        foreach (PlanEntry entry in planIndex.PlanterEntries
                     .OrderBy(item => item.RoomId).ThenBy(item => item.Position))
        {
            result.Planned++;
            if (!IsEquipmentEntrySatisfied(entry))
            {
                RecordConfigurationWait(result, entry,
                    "is waiting for its planter to be completed");
                continue;
            }
            Tile tile = ExistingAt(entry);
            if (tile == null || !seen.Add(tile.Id)) continue;
            if (IsPlanterConfigurationComplete(tile, entry, out _)) continue;
            if (TryApplyPlanterConfiguration(tile, entry, out string problem))
                result.Changed++;
            if (!IsPlanterConfigurationComplete(tile, entry, out string reason))
                RecordConfigurationWait(result, entry, problem ?? reason);
        }
        result.MissingMetadata = CountConstructedPlantersWithoutSavedConfiguration();
        return result;
    }

    private int CountConstructedPlantersWithoutSavedConfiguration()
    {
        var seen = new HashSet<int>();
        int count = 0;
        foreach (PlanEntry entry in planIndex.EquipmentEntries.Where(item =>
                     item.Layer == WorldLayer.Objects
                     && !item.HasPlanterConfiguration))
        {
            if (!IsEquipmentEntrySatisfied(entry)) continue;
            Tile tile = ExistingAt(entry);
            if (tile?.IsConstructed != true || !seen.Add(tile.Id)) continue;
            if (tile.TryGetComponent(out PlanterComp _)) count++;
        }
        return count;
    }

    private string AppendPlanterMetadataWarning(string status)
    {
        if (planterMetadataMissingCount <= 0) return status;
        return status + " " + planterMetadataMissingCount + " constructed planter"
            + (planterMetadataMissingCount == 1 ? " has" : "s have")
            + " no saved crop or Auto Harvest settings in this blueprint. "
            + "If this blueprint was captured before PO4, recapture the original "
            + "constructed ship with the current version.";
    }

    private void RecordConfigurationWait(ConfigurationPassResult result,
        PlanEntry entry, string reason)
    {
        result.Pending++;
        result.FirstWait ??= ConfigurationStatus(entry,
            reason ?? "is waiting for its saved configuration");
    }

    private bool TryApplyProductionSettings(Tile tile, ProductionPlan plan,
        out string problem)
    {
        problem = null;
        if (IsExternallyManagedProductionQueue(tile?.DefinitionId)) return true;
        if (!tile.TryGetComponent(out MultiCrafterComp crafter))
        {
            problem = "cannot restore production settings because its production component is unavailable";
            return false;
        }
        CrafterConfig settings = crafter.Settings;
        if (settings == null || crafter.UI == null)
        {
            problem = "is waiting for its production controls to become ready";
            return false;
        }
        ProductionOrderPlan[] desired = plan.Orders.OrderBy(order => order.Order).ToArray();
        var craftables = new List<Craftable>(desired.Length);
        foreach (ProductionOrderPlan order in desired)
        {
            if (!Enum.IsDefined(typeof(CraftingDemandType), order.DemandType))
            {
                problem = "cannot restore recipe “" + order.CraftableId
                    + "” because its saved production mode is invalid";
                return false;
            }
            Craftable craftable = Craftable.Find(Hashes.S(order.CraftableId));
            if (craftable == null)
            {
                problem = "cannot restore missing recipe “" + order.CraftableId + "”";
                return false;
            }
            if (settings.CompatibleTypes?.Contains(craftable.Type) != true)
            {
                problem = "cannot use saved recipe “" + craftable.Id
                    + "” with this building definition";
                return false;
            }
            craftables.Add(craftable);
        }

        List<CraftingOrder> actualOrders = crafter.Orders;
        bool sameRecipes = (actualOrders?.Count ?? 0) == desired.Length;
        for (int i = 0; sameRecipes && i < desired.Length; i++)
            sameRecipes = actualOrders[i]?.Demand?.Craftable?.Id == desired[i].CraftableId;
        if (!sameRecipes)
        {
            if ((actualOrders?.Count ?? 0) > 0) crafter.UI.StopAll();
            for (int i = 0; i < desired.Length; i++)
            {
                var demand = CraftingDemand.CreateFor(craftables[i]);
                demand.Type = (CraftingDemandType)desired[i].DemandType;
                demand.AmountWanted = desired[i].AmountWanted;
                demand.SetBatchSize(Math.Max(1, desired[i].BatchSize));
                demand.ColorId = EmptyToNull(desired[i].ColorId);
                S.Query.CreateCraftingOrder.Ask(crafter, demand);
            }
            actualOrders = crafter.Orders;
            if ((actualOrders?.Count ?? 0) != desired.Length)
            {
                problem = "is waiting for its production order list to become ready";
                return false;
            }
        }

        settings.TaskPriority.Set(plan.TaskPriority);
        crafter.Operatable?.SetPriority(plan.TaskPriority);
        settings.IsIdleWarnOn = plan.IdleWarning;
        settings.IsIgnoreUnconfiguredOn = plan.IgnoreUnconfigured;
        if (plan.IgnoreUnconfigured || desired.Length > 0) crafter.UI.MarkConfigured();
        if (!plan.IdleWarning) crafter.UI.HideIdleNotification();

        for (int i = 0; i < desired.Length; i++)
        {
            CraftingOrder actual = actualOrders[i];
            ProductionOrderPlan expected = desired[i];
            if (actual?.Demand == null)
            {
                problem = "is waiting for production order " + (i + 1) + " to become ready";
                return false;
            }
            if ((int)actual.Demand.Type != expected.DemandType)
                actual.ChangeDemandType((CraftingDemandType)expected.DemandType);
            actual.Demand.AmountWanted = expected.AmountWanted;
            if (actual.Demand.BatchSize != expected.BatchSize)
                actual.UpdateBatchSize(Math.Max(1, expected.BatchSize));
            actual.Demand.ColorId = EmptyToNull(expected.ColorId);
            actual.SuppressDeficitWarning = expected.SuppressDeficitWarning;
            actual.State = expected.Paused
                ? CraftingOrderState.Paused : CraftingOrderState.InQueue;
            actual.Ping();
        }
        crafter.UI.UpdateProgressBar();
        crafter.UpdateExtraInfo();
        return true;
    }

    private bool TryApplyTransporterConfiguration(Tile tile, PlanEntry entry,
        out string problem)
    {
        problem = null;
        if (!tile.TryGetComponent(out TeleporterComp teleporter))
        {
            problem = "cannot restore its Transporter configuration because the component is unavailable";
            return false;
        }
        if (tile.TryGetComponent(out TileLabelComp label)
                && !SameOptionalText(label.Label, entry.TransporterLabel))
        {
            label.SetLabel(EmptyToNull(entry.TransporterLabel));
            S.Sig.LabelChanged.Send(label);
        }
        if (entry.TransporterOutboundPosition < 0)
        {
            if (teleporter.Outbound != null) teleporter.UnsetOutbound();
            return true;
        }
        PlanEntry targetEntry = planIndex.TransporterAt(
            entry.TransporterOutboundPosition);
        Tile targetTile = targetEntry == null ? null : ExistingAt(targetEntry);
        if (targetTile?.IsConstructed != true
                || !targetTile.TryGetComponent(out TeleporterComp target))
        {
            problem = "is waiting for linked Transporter at "
                + PositionText(entry.TransporterOutboundPosition) + " to be constructed";
            return false;
        }
        if (teleporter.Outbound != target) teleporter.SetOutbound(target);
        return true;
    }

    private static bool TryOrderMissingUpgrades(Tile tile, PlanEntry entry,
        out string problem)
    {
        problem = null;
        if (!tile.TryGetComponent(out UpgradesComp upgrades))
        {
            problem = "cannot restore installed upgrades because the component is unavailable";
            return false;
        }
        bool ordered = false;
        foreach (IGrouping<string, string> planned in entry.InstalledUpgradeSlots
                     .Where(id => !string.IsNullOrWhiteSpace(id))
                     .GroupBy(id => id, StringComparer.Ordinal))
        {
            string expected = planned.Key;
            int needed = planned.Count()
                - CountUpgrade(upgrades.Upgrades, expected)
                - CountUpgrade(upgrades.PendingUpgrades, expected);
            if (needed <= 0) continue;
            Upgrade upgrade = UpgradeRegistry.Get(expected);
            if (upgrade == null)
            {
                problem = "cannot restore missing upgrade definition “" + expected + "”";
                return false;
            }
            if (!upgrade.IsCompatibleWith(tile))
            {
                problem = "cannot restore “" + UpgradeName(expected)
                    + "” because it is no longer compatible with this building";
                return false;
            }
            if (!upgrade.CanInstallNow(tile))
            {
                problem = "cannot yet order “" + UpgradeName(expected)
                    + "” because its Core installation requirements are not met";
                return false;
            }
            for (int i = 0; i < needed; i++)
            {
                if (upgrades.FirstEmptySlot < 0)
                {
                    problem = "cannot restore “" + UpgradeName(expected)
                        + "” because no upgrade slot is available";
                    return false;
                }
                if (!upgrades.OrderUpgrade(upgrade))
                {
                    problem = "Core did not accept the “" + UpgradeName(expected)
                        + "” installation request";
                    return false;
                }
                ordered = true;
            }
        }
        if (!ordered)
        {
            problem = "is waiting for its queued upgrades to be installed";
            return false;
        }
        return true;
    }

    private bool TryApplyPlanterConfiguration(Tile tile, PlanEntry entry,
        out string problem)
    {
        problem = null;
        if (PlanterPlantDefIdField == null)
        {
            problem = "cannot restore planter settings because Core's crop setting is unavailable";
            return false;
        }
        if (!tile.TryGetComponent(out PlanterComp planter))
        {
            problem = "cannot restore planter settings because its planter component is unavailable";
            return false;
        }

        string currentPlant = GetPlanterPlantDefId(planter);
        string desiredPlant = EmptyToNull(entry.PlanterPlantDefId);
        if (desiredPlant == null)
        {
            if (planter.IsConfigured) planter.StopGrowing();
        }
        else if (!string.Equals(currentPlant, desiredPlant, StringComparison.Ordinal))
        {
            Def plantDef = The.Defs.TryGet(desiredPlant);
            if (plantDef == null)
            {
                problem = "cannot restore missing crop definition “" + desiredPlant + "”";
                return false;
            }
            if (!S.Research.IsDefUnlocked(plantDef))
            {
                problem = "is waiting for crop “" + plantDef.NameT + "” to be unlocked";
                return false;
            }
            PlanterComp.EnsureAvailablePlants();
            PlantComp plant = PlanterComp.AvailablePlants.FirstOrDefault(item =>
                item?.Def?.Id == desiredPlant);
            if (plant == null)
            {
                problem = "cannot restore crop “" + plantDef.NameT
                    + "” because Core does not list it as plantable";
                return false;
            }
            if (!planter.CanGrow(plant))
            {
                problem = "cannot grow saved crop “" + plantDef.NameT
                    + "” in this planter size";
                return false;
            }
            if (planter.IsConfigured) planter.StopGrowing();
            planter.StartGrowing(plant);
        }
        planter.IsAutoHarvest = entry.PlanterAutoHarvest;
        return true;
    }

    private static string GetPlanterPlantDefId(PlanterComp planter)
    {
        return PlanterPlantDefIdField?.GetValue(planter) as string;
    }

    private static int CountUpgrade(IEnumerable<string> upgrades, string id)
    {
        return upgrades?.Count(value => string.Equals(value, id,
            StringComparison.Ordinal)) ?? 0;
    }

    private string DescribeConfigurationWait(int roomId)
    {
        PlanRoom room = rooms.FirstOrDefault(item => item.Id == roomId);
        foreach (PlanEntry entry in planIndex.EntriesForRoom(roomId)
                     .Where(HasPlannedConfiguration).OrderBy(item => item.Position))
            if (IsEquipmentEntrySatisfied(entry)
                    && !IsPlannedConfigurationComplete(entry, out string reason))
                return ConfigurationStatus(entry, reason)
                    + " The next post-rotation configuration pass will retry it.";
        return (room?.Name ?? "The active room")
            + " is waiting for its saved building settings to be restored.";
    }

    private string ConfigurationStatus(PlanEntry entry, string detail)
    {
        PlanRoom room = rooms.FirstOrDefault(item => item.Id == entry.RoomId);
        Def def = The.Defs.TryGet(entry.DefId);
        return (room?.Name ?? "The active room") + ": "
            + (def?.NameT ?? entry.DefId) + " at " + PositionText(entry.Position)
            + " " + (detail ?? "is waiting for its saved configuration").TrimEnd('.') + ".";
    }

    private static string UpgradeName(string id)
    {
        return UpgradeRegistry.Get(id)?.Title ?? id;
    }

    private static bool SameOptionalText(string left, string right)
    {
        return string.Equals(EmptyToNull(left), EmptyToNull(right),
            StringComparison.Ordinal);
    }

    private static string EmptyToNull(string value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value;
    }
}

