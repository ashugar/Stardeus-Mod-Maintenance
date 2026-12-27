# Equipment Status Preview 1.0.0

Compare a replacement with the gear a crew member is wearing before issuing an equip order. The preview uses the game’s quality-adjusted item stats.

## Using the preview

1. Enable Equipment Status Preview in the Mods menu.
2. Select a crew member and open **Management → Equipment**.
3. Select a slot and hover over a compatible item. The equipped item appears on the left and the candidate on the right.
4. For a group, check the highest and lowest available qualities. Open the group and hover over a specific choice to compare the item the game would equip.

An empty slot shows only the candidate. Hovering over the equipped item itself shows its current stats and ownership information. The game’s normal incompatibility messages, equip orders and cancel controls still apply.

## Reading the colors

| Candidate value | Meaning | Example |
| --- | --- | --- |
| Green | Improvement | Cooldown falls from 4 to 3 |
| Red | Reduction | Resistance falls from +5% to +3% |
| Neutral | No visible difference or no reliable match | Two values round to the same percentage |

Lower charge time, cooldown and minimum range count as improvements. Combat-only effects are compared separately from always-active modifiers. **Missing** shows supported effects that disappear when you switch. Losing a penalty can be an improvement.

The panel shows item effects, including attack methods, armor, abilities and modifiers when available. It does not predict the final outcome of combat or a crew member’s total stats. Modded gear that exposes standard game stats uses the same preview. Custom effects may have no comparable value.

## Compatibility

One package includes builds for Stardeus v0.15 and v1.0. The game selects the matching library. The mod uses the game’s bundled Harmony library and adds no save data or settings. It replaces the full Codex hover on equipped and selectable gear, so crafting and storage details remain in the Codex.

If the panel closes after a window resize, move off the row and hover again. When reporting an issue, include the game version, item names and qualities, and a screenshot of the comparison.
