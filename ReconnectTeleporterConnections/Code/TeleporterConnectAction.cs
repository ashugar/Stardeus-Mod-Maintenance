using System.Collections.Generic;
using Game.Constants;
using Game.Data;
using Game.Input;
using Game.Systems.UIUX;
using Game.Tools;
using Game.Utils;
using HarmonyLib;
using UnityEngine;

namespace ReconnectTeleporterConnections;

internal sealed class TeleporterConnectAction : BaseEntityAction
{
    internal static readonly TeleporterConnectAction ButtonFactory = new();
    public override string Id => ConnectToolAction.ActionId;

    internal WBase Create(Lifetime lifetime, RectTransform parent,
        int index, string icon)
    {
        var button = SpawnButton(lifetime, true, parent, index);
        button.LoadWithShortcut(ActionType.ShortcutEnergyConnect,
            icon, T.ToolConnect, ToolConnect.Start);
        return button;
    }
}

[HarmonyPatch(typeof(ConnectToolAction), "ApplyFor",
    new[] { typeof(GameState), typeof(Tile), typeof(EntityActionData) },
    new[] { ArgumentType.Normal, ArgumentType.Normal, ArgumentType.Out })]
internal static class TeleporterConnectActionPatch
{
    private static void Postfix(Tile tile,
        ref EntityActionData data, ref bool __result)
    {
        tile = EntityUtils.ParentObj(tile);
        if (tile?.IsActive != true || !tile.IsConstructed
            || tile.Teleporter == null || tile.ENode == null)
        {
            return;
        }

        string icon = tile.Definition.Preview;
        var action = TeleporterConnectAction.ButtonFactory;
        data = new EntityActionData(action, (life, parent, index) =>
            action.Create(life, parent, index, icon));
        __result = true;
    }
}

[HarmonyPatch(typeof(BottomBarHandler), "ShowEntityActions",
    new[] { typeof(List<EntityActionData>), typeof(bool) })]
internal static class TeleporterConnectOrderPatch
{
    private static void Prefix(List<EntityActionData> actions)
    {
        if (actions == null) return;

        int connectIndex = actions.FindIndex(action =>
            ReferenceEquals(action.Action, TeleporterConnectAction.ButtonFactory));
        if (connectIndex < 0) return;

        var connect = actions[connectIndex];
        actions.RemoveAt(connectIndex);
        int copyIndex = actions.FindIndex(action => action.Action is BuildACopyAction);
        int relocateIndex = actions.FindIndex(action => action.Action is RelocateTileAction);
        if (copyIndex < 0)
        {
            actions.Insert(relocateIndex < 0 ? connectIndex : relocateIndex, connect);
            return;
        }

        // A disabled Build a Copy can sort below an available Relocate.
        if (relocateIndex >= 0 && relocateIndex < copyIndex)
        {
            var relocate = actions[relocateIndex];
            actions.RemoveAt(relocateIndex);
            copyIndex--;
            actions.Insert(copyIndex + 1, relocate);
        }

        actions.Insert(copyIndex + 1, connect);
    }
}
