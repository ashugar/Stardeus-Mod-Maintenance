using System.Linq;
using Game;
using Game.CodeGen;
using Game.Commands;
using Game.Components;
using Game.Constants;
using Game.Data;
using Game.Systems.UIUX;
using Game.Tools;
using HarmonyLib;

namespace ReconnectTeleporterConnections;

[HarmonyPatch(typeof(ToolConnect), "ShowBuildConnectorChoice",
    new[] { typeof(ElectricNodeComp), typeof(Tile) })]
internal static class TeleporterBuildChoicePatch
{
    private static bool Prefix(ElectricNodeComp connector, Tile targetTile)
    {
        if (connector?.Tile?.Teleporter == null
            || targetTile?.Definition.LayerId != WorldLayer.Floor)
        {
            return true;
        }

        GameState state = A.S;
        int position = targetTile.PosIdx;
        var choices = QuickChoice.Create(T.ObjectsDevicesTeleporter);
        foreach (var def in The.Defs.Defs.Values
            .Where(def => IsBuildChoice(state, def))
            .OrderBy(def => def.NameT).ThenBy(def => def.Id))
        {
            choices.AddIconButton(def.NameT, new QuickChoice.IconButton
            {
                Icon = def.PreviewSprite,
                OnClick = () =>
                {
                    if (!GameState.IsCurrent(state) || !IsBuildChoice(state, def)
                        || !ReferenceEquals(EntityUtils.GetTopmostParentTile(position), targetTile))
                    {
                        return;
                    }

                    var prototype = EntityUtils.CreatePrototype<Tile>(def);
                    state.CmdQ.Enqueue(new CmdPlaceTile(position, prototype,
                        warn: true, instant: A.InstantBuild));
                },
                AutoClose = true,
            });
        }

        if (choices.Count > 0) state.UIQuery.ShowQuickChoice.Ask(choices);
        return false;
    }

    private static bool IsBuildChoice(GameState state, Def def) =>
        ToolPlaceTiles.CanShowInBuildMenu(def) && def.IsConstructable
        && def.HasComponent(ComponentIdH.Teleporter)
        && state.Research.IsDefUnlocked(def);
}
