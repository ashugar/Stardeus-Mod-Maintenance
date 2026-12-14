using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using Game.Commands;
using Game.Components;
using Game.Data;
using Game.Utils;
using HarmonyLib;
using KL.Utils;

namespace ReconnectTeleporterConnections;

internal static class AutoRebuildRecoveryPatch
{
    internal static void Install(Harmony harmony)
    {
        try
        {
            var execute = AccessTools.DeclaredMethod(typeof(CmdRemoveTile),
                "Execute", Type.EmptyTypes);
            var copy = AccessTools.DeclaredMethod(typeof(EntityUtils),
                nameof(EntityUtils.CopyConfig), new[] { typeof(Tile), typeof(Tile) });
            if (execute == null || copy == null)
                throw new InvalidOperationException("Native rebuild methods unavailable");

            var instructions = PatchProcessor.GetOriginalInstructions(execute);
            var candidates = instructions
                .Where((instruction, index) => instruction.opcode == OpCodes.Ldftn
                    && index + 2 < instructions.Count
                    && instructions[index + 1].opcode == OpCodes.Newobj
                    && instructions[index + 1].operand is ConstructorInfo callback
                    && callback.DeclaringType == typeof(Action<Tile>)
                    && instructions[index + 2].opcode == OpCodes.Newobj
                    && instructions[index + 2].operand is ConstructorInfo placement
                    && placement.DeclaringType == typeof(CmdPlaceTile))
                .Select(instruction => instruction.operand).OfType<MethodInfo>()
                .Where(method => method.DeclaringType == typeof(CmdRemoveTile)
                    && !method.IsStatic && method.ReturnType == typeof(void)
                    && method.GetParameters().Select(p => p.ParameterType)
                        .SequenceEqual(new[] { typeof(Tile) })
                    && PatchProcessor.GetOriginalInstructions(method)
                        .Count(i => i.opcode == OpCodes.Ldfld
                            && i.operand is FieldInfo field
                            && field.DeclaringType == typeof(CmdRemoveTile)
                            && field.Name == "tileToRemove") > 0
                    && PatchProcessor.GetOriginalInstructions(method)
                        .Count(i => i.Calls(copy)) == 1)
                .ToArray();

            if (candidates.Length != 1)
                throw new InvalidOperationException("Native rebuild callback is ambiguous or missing");

            var postfix = AccessTools.DeclaredMethod(typeof(AutoRebuildRecoveryPatch),
                nameof(Postfix));
            harmony.Patch(candidates[0], postfix: new HarmonyMethod(postfix));
        }
        catch (Exception exception)
        {
            D.LogEx(exception, "RTC automatic rebuild provenance unavailable. Confirm replacements in Recovery.");
        }
    }

    private static void Postfix(Tile ___tileToRemove, Tile __0)
    {
        ReconnectTeleporterConnectionsSys.Instance?
            .RememberAutoRebuild(___tileToRemove, __0);
    }
}

public sealed partial class ReconnectTeleporterConnectionsSys
{
    private ConditionalWeakTable<Tile, TrackedTeleporter> removedTiles = new();
    private readonly Dictionary<int, int> autoRebuilds = new();
    private readonly HashSet<int> explicitOutboundChoices = new();
    private readonly HashSet<int> adoptedReplacementEntities = new();

    internal void RememberAutoRebuild(Tile source, Tile target)
    {
        if (source == null || target?.IsActive != true || target.Teleporter == null
            || target.Id <= 0 || loadedState == null || target.S != loadedState
            || !GameState.IsCurrent(loadedState)
            || source.Definition != target.Definition
            || !ReferenceEquals(loadedState.FindEntity<Tile>(target.Id), target)
            || !removedTiles.TryGetValue(source, out var record)
            || target.PosIdx != record.Position
            || !record.IsMissing || !records.TryGetValue(record.Id, out var current)
            || !ReferenceEquals(record, current))
            return;

        removedTiles.Remove(source);
        autoRebuilds[target.Id] = record.Id;
        if (target.IsConstructed) HandleBuiltTeleporter(target.Teleporter);
    }

    private TrackedTeleporter CompleteAutoRebuild(TeleporterComp teleporter)
    {
        int entityId = teleporter.Entity.Id;
        if (!autoRebuilds.TryGetValue(entityId, out int recordId))
            return null;
        autoRebuilds.Remove(entityId);
        if (!records.TryGetValue(recordId, out var record) || !record.IsMissing)
            return null;

        AdoptReplacement(record, teleporter, "Core rebuilt this device");
        return record;
    }

    internal TeleporterComp FindRecoveryCandidate(TrackedTeleporter record)
    {
        if (loadedState == null || !GameState.IsCurrent(loadedState)
            || record?.IsMissing != true || record.Position <= 0
            || record.Position >= loadedState.GridSize) return null;
        var tile = loadedState.Map.Grids[Game.Constants.WorldLayer.Objects].Get(record.Position);
        var candidate = tile?.Teleporter;
        return IsConstructedTeleporter(candidate) && tile.PosIdx == record.Position
            && !adoptedReplacementEntities.Contains(tile.Id)
            ? candidate : null;
    }

    internal void ConfirmReplacement(int recordId, int candidateEntityId)
    {
        if (!records.TryGetValue(recordId, out var record)) return;
        var candidate = FindRecoveryCandidate(record);
        if (candidate?.Entity.Id != candidateEntityId) return;
        AdoptReplacement(record, candidate, "confirmed in Recovery");
        RestoreApplicableConnections();
        RefreshUi();
    }

    private void AdoptReplacement(TrackedTeleporter missing,
        TeleporterComp teleporter, string reason)
    {
        var fresh = FindByEntityId(teleporter.Entity.Id);
        if (fresh != null && fresh.Id != missing.Id)
        {
            if (explicitOutboundChoices.Remove(fresh.Id))
            {
                explicitOutboundChoices.Add(missing.Id);
                missing.DesiredOutboundId = fresh.DesiredOutboundId;
            }
            else if (fresh.DesiredOutboundId != 0)
            {
                missing.DesiredOutboundId = fresh.DesiredOutboundId;
            }
            foreach (var other in records.Values)
            {
                if (other.DesiredOutboundId == fresh.Id)
                    other.DesiredOutboundId = missing.Id;
            }
            foreach (var entry in history)
            {
                if (entry.PrimaryRecordId == fresh.Id) entry.PrimaryRecordId = missing.Id;
                if (entry.RelatedRecordId == fresh.Id) entry.RelatedRecordId = missing.Id;
            }
            if (dragBuildLinks.ContainsKey(teleporter.Entity.Id)
                || queuedDragBuilds.ContainsKey(teleporter.Entity.Id))
                missing.DesiredOutboundId = fresh.DesiredOutboundId;
            records.Remove(fresh.Id);
        }

        if (missing.DesiredOutboundId == missing.Id)
            missing.DesiredOutboundId = 0;
        adoptedReplacementEntities.Add(teleporter.Entity.Id);
        AttachReplacement(missing, teleporter, reason);
    }

    private void SaveAutoRebuilds(ComponentData data)
    {
        data.SetStringSet("AutoRebuilds", autoRebuilds.Select(pair =>
            $"{pair.Key}:{pair.Value}").ToArray());
        data.SetIntSet("ExplicitOutboundChoices", explicitOutboundChoices.ToArray());
        data.SetIntSet("AdoptedReplacementEntities", adoptedReplacementEntities.ToArray());
    }

    private void LoadAutoRebuilds(ComponentData data)
    {
        removedTiles = new ConditionalWeakTable<Tile, TrackedTeleporter>();
        autoRebuilds.Clear();
        explicitOutboundChoices.Clear();
        adoptedReplacementEntities.Clear();
        if (data == null) return;
        foreach (int id in data.GetIntSet("ExplicitOutboundChoices", Array.Empty<int>()))
            if (id > 0) explicitOutboundChoices.Add(id);
        foreach (int id in data.GetIntSet("AdoptedReplacementEntities", Array.Empty<int>()))
            if (id > 0) adoptedReplacementEntities.Add(id);
        foreach (string serialized in data.GetStringSet("AutoRebuilds", Array.Empty<string>()))
        {
            var pair = serialized.Split(':');
            if (pair.Length == 2 && int.TryParse(pair[0], out int entityId)
                && int.TryParse(pair[1], out int recordId) && entityId > 0 && recordId > 0)
                autoRebuilds[entityId] = recordId;
        }
    }
}
