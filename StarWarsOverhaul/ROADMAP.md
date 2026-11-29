# Star Wars Overhaul roadmap

Current status updated 29 November 2026. SWO 0.4.75; no version increase for this documentation/artwork update. Completed means the agreed creation/installation scope is complete, not that every asset has passed individual in-game review. The roadmap may change as objectives develop.

| Phase | Scope and current status |
| --- | --- |
| ~~1 — Equipment reskins and names~~ | Complete. Reskin and rename the native equipment set with Star Wars designs while preserving Core behavior. |
| ~~2 — Structural reskins and names~~ | Complete. Imperial floors, walls, doors, foundations and exterior hulls form the default structural set. |
| ~~3 — Robotic Beings~~ | Complete. Seven native robotic Being designs reskinned, with 95 robotic PNGs and localized labels installed. Native mechanics and layer layouts retained. The B'omarr-inspired Mindjar remains a deliberate cross-faction exception. |
| ~~4 — Additional content~~ | Complete for the approved scope. Additional equipment, definitions, recipes, market/research integration and 15-locale additions installed. Gungan, Sith Order, Kaminoan, Naboo and Genosian structural additions coexist with the Imperial/default set. Build sections distinguish neutral content and faction content; other mods' content remains neutral. Emblem decks removed from build availability. Individual asset refinement remains Phase 10. Scrollable Research Cards is a separate, user-confirmed working QoL mod; its Workshop publication and intended SWO requirement remain pending. |
| 5 — Additional races, droids and pets | In progress. 17 organic race families installed as 20 species IDs, plus the gold Protocol Droid. Organic candidate decisions are resolved for the current list. Remaining droid and pet candidates, including Porg, still need creation, fitting, definitions, translations and approval. Droids previously rejected only because image generation failed remain viable. Duplicate-family exclusions and feasibility holds remain as recorded in the Phase 5 checklist. |
| 6 — Factions | Map Adventurer, Capitalist, Old Earth, Pirate, Scavenger, Sentinel, and Virus to the Star Wars factions that best match their roles. Start with names for the existing factions, then add additional factions. Neutral/default affiliation metadata and configurable population-family eligibility provide groundwork; full faction mapping is not implemented. |
| 7 — Immersive raiding parties | Associate races with suitable equipment, enforce coherent equipment sets, and prevent incompatible races or factions from sharing a raiding party. Add missing equipment where needed. Current population integration is not completed faction/equipment segregation. |
| 8 — Droid personalization | Research individual droid colors. Start with a random color per droid. Aim for player-selected colors from an RGB palette, with a preset palette as the fallback. Retain color choices through save/load. |
| 8B — Sandbox faction tabs | Planned before Workshop publication, after the Phase 6 faction mapping. Organize Star Wars Overhaul assets in the Sandbox build windows under named faction tabs such as Clone Army and Remnant, in place of the mixed Spawn Object listing for those assets. |
| 9 — Reskin Buildings Per Faction | Alter each of the buildings to reflect the Faction they come from, while retaining Core definitions so players can understand what the buildings are supposed to represent. Buildings retain original behavior, just a new skin for each Faction. |
| 10 — In-game asset verification and refinement | After asset creation is complete, review each asset individually in-game, record inconsistencies, and fix them one at a time. Includes all retained garment/headwear fit, facing, coverage, positioning and provisional-view issues. See PHASE10-ASSET-REVIEW.md. |
| 11 — Code and resource cleanup | Deferred. Review code/resource lifecycles and investigate shutdown texture warnings and residual reload retention. Implement only evidence-backed, owner-scoped fixes after review; preserve native behavior and shared resources. See PHASE11-CODE-RESOURCE-CLEANUP.md. |

## Work completed outside the numbered asset batches

- Population integration installed: transfers 25% of eligible Human weight to SWO families, splitting variants within families. Suitable civilian routes allocate 8% of that SWO share to Protocol Droids. Civilian Protocol Droids stay out of raid-tier choices. Existing Beings, explicit presets and other species pools are preserved.
- Tutorial stasis guard installed: ordinary scheduled/requested wake-ups wait for Make Stasis Area Survivable to complete. Emergency ejections and skipped/tutorial-free starts keep native behavior.
- AUMF 1.5.0 integration installed in 0.4.75: build-menu/headwear process hooks with per-world ownership cleanup. Population and stasis lifecycles were not migrated in that change.
- Controlled collection captures completed: retained Harmony history growth fell from 792 to 196 entries/reload; idle-adjusted process-private growth across ten reloads fell from 686.13 to 378.06 MiB. Collection-level observations do not assign RAM to individual mods or prove all residual growth is a leak. Cleanup remains deferred to Phase 11.
- Promotional collages created: clothing (76), Hat-slot equipment (32), Helmet-slot equipment (83), weapons (121), Suit-slot equipment (84), and 17 organic race-family representatives. Counts include the mod's reskinned Core items and added items. Race collage rebuilt directly from sprites and configured tints; it is an illustrative composition, not an in-game rendering test.
- User cleaned/accepted the helmet collage and copied selected images into SWO. User reports placing the accepted revised cover in SWO; the cover combines equipment/portraits, a Super Star Destroyer backdrop, softened purple/cyan framing and the v0.15 compatibility badge. No Workshop upload occurred in this chat.

## Remaining validation

Phase 10 retains the explicit per-asset issue list. Population route behavior, tutorial hold/release and pending manual requests, actual rendering, anatomy/medical behavior, job programming, localization fluency and save/load require their recorded gameplay checks. User preview approval, file checks and installed parity do not replace those checks.

Historical roadmap snapshots and release receipts retain their original versions and phase numbers. They must not be mass-replaced with 0.4.75 or the current phase numbering.

