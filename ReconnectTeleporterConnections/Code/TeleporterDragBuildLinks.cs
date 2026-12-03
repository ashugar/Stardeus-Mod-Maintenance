using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Game.Components;
using Game.Data;

namespace ReconnectTeleporterConnections;

public sealed partial class ReconnectTeleporterConnectionsSys
{
    private const string DragBuildSaveKey = "DragBuildLinks";
    private readonly Dictionary<int, (int Destination, int PreviousOutbound)>
        dragBuildLinks = new();
    private readonly Dictionary<int, object> queuedDragBuilds = new();

    internal object BeginDragBuild(GameState state, int sourceId)
    {
        if (!ReferenceEquals(loadedState, state) || sourceId <= 0) return null;
        CancelDragBuild(sourceId);
        var token = new object();
        queuedDragBuilds[sourceId] = token;
        return token;
    }

    private void CancelDragBuild(int sourceId)
    {
        queuedDragBuilds.Remove(sourceId);
        dragBuildLinks.Remove(sourceId);
    }

    internal void RememberDragBuild(GameState state, Tile source, Tile placed,
        int previousOutbound, object token)
    {
        if (!ReferenceEquals(loadedState, state) || !GameState.IsCurrent(state)
            || token == null || !queuedDragBuilds.TryGetValue(source.Id, out var queued)
            || !ReferenceEquals(queued, token))
        {
            return;
        }

        queuedDragBuilds.Remove(source.Id);
        if (!IsConstructedTeleporter(source.Teleporter)
            || source.Teleporter.outboundId != previousOutbound
            || placed?.IsActive != true || placed.Teleporter == null
            || source.Id <= 0 || placed.Id <= 0 || source.Id == placed.Id
            || !ReferenceEquals(state.FindEntity<Tile>(placed.Id), placed))
        {
            return;
        }

        dragBuildLinks[source.Id] = (placed.Id, previousOutbound);
        if (placed.IsConstructed) CompleteDragBuildLinks(placed.Id);
    }

    private void CompleteDragBuildLinks(int destinationId = 0)
    {
        if (dragBuildLinks.Count == 0) return;
        foreach (var entry in dragBuildLinks.ToArray())
        {
            if (destinationId != 0 && entry.Value.Destination != destinationId)
                continue;

            var source = loadedState.FindEntity<Tile>(entry.Key)?.Teleporter;
            var target = loadedState.FindEntity<Tile>(entry.Value.Destination)?.Teleporter;
            if (!IsConstructedTeleporter(source) || target?.Tile?.IsActive != true
                || source.outboundId != entry.Value.PreviousOutbound)
            {
                dragBuildLinks.Remove(entry.Key);
                continue;
            }

            if (!IsConstructedTeleporter(target)) continue;
            dragBuildLinks.Remove(entry.Key);
            source.SetOutbound(target);
        }
    }

    private void ForgetDragBuildLinks(int entityId)
    {
        CancelDragBuild(entityId);
        foreach (var entry in dragBuildLinks.ToArray())
        {
            if (entry.Value.Destination == entityId)
                dragBuildLinks.Remove(entry.Key);
        }
    }

    private void SaveDragBuildLinks(ComponentData data) =>
        data.SetStringSet(DragBuildSaveKey, dragBuildLinks.Select(entry =>
            FormattableString.Invariant(
                $"{entry.Key},{entry.Value.Destination},{entry.Value.PreviousOutbound}"))
            .ToArray());

    private void LoadDragBuildLinks(ComponentData data)
    {
        dragBuildLinks.Clear();
        queuedDragBuilds.Clear();
        if (data == null) return;
        foreach (string entry in data.GetStringSet(DragBuildSaveKey, Array.Empty<string>()))
        {
            string[] parts = entry?.Split(',');
            if (parts?.Length == 3
                && TryReadId(parts[0], out int source) && source > 0
                && TryReadId(parts[1], out int destination) && destination > 0
                && source != destination
                && TryReadId(parts[2], out int previous) && previous >= 0)
            {
                dragBuildLinks[source] = (destination, previous);
            }
        }
    }

    private static bool TryReadId(string text, out int id) =>
        int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out id);
}
