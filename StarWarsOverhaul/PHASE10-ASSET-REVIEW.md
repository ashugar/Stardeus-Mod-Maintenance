# Phase 10 — In-game asset verification and refinement

The 11 December 2026 review list carries forward to SWO **0.6.10**. This is pending work, not a claim that all assets have been tested or that every listed concern is a confirmed runtime defect.

Older release notes call this asset-review phase “Phase 9.” Those historical references now map here. Phase 9 is **Reskin Buildings Per Faction**, retaining native building behavior. The full plan is in [ROADMAP.md](ROADMAP.md).

## Explicit user-deferred visual concerns

| Asset or group | Review required |
| --- | --- |
| Clan Wren helmet | Review both horizontal side views for a face-down side-profile reading and the more elongated, bullet-like helmet shape. Check against the matching armor and Core poses. Keep the provisional rear helmet views on the helmet review list as well. These were accepted provisionally, not declared corrected. |
| Gungan battle cap | Check cap/head fit against the non-human head outline. The user suggested a Gungan-only downward head-position adjustment as a possible remedy; do not move shared headwear or other races without a separately reviewed need. |
| Kaminoan garments | Review Nala Se-style clinical garment, Taun We-style administrative gown and Lama Su-style formal robe alignment and coverage on both Kaminoan variants. |
| Twi'lek garments | Review Free Ryloth vest/wraps and Hera-style pilot coveralls. Preview misalignment was explicitly deferred. |
| Umbaran pressure suit | Review garment alignment. The user identified this as an equipment issue rather than a racial-head issue. |
| Bossk-style flight suit | Review fit on Trandoshan bodies. Accepted baseball-cap and combat-helmet fit is separate evidence. |
| Tion Medon administrator robe and Grand Inquisitor armor | Review coverage, exposed torso areas and horizontal collar separation on Pau'an bodies. Preserve the approved Pau'an head/cap adjustments. |
| Bo Keevil-style pilot suit | Review Kel Dor garment alignment. Preserve approved race-specific head and cap positions. |
| Jedi outer robe | In `H_U`, the current artwork shows the back where the front should be shown. Check all body types and other facings during correction. |
| Maul dark tunic and Nightbrother warrior wraps | Review Zabrak coverage and pose/body-type alignment. The tan horn appearance was accepted. |
| Riyo Chuchi-inspired robes and ceremonial headpiece | Review Pantoran garment/headpiece fit while preserving the approved racial cap positioning. |
| Embo outfit | Review Kyuzo fit. Preserve the accepted Kyuzo-specific baseball-cap and Embo-hat `D` adjustments. |
| Sith Order structural red accents | Optional brightness revisit after the user's play evaluation. The set was approved and installed; this is not an instruction to darken it automatically. |

## Current Porg validation

Porg was installed in 0.4.97. The approved whole-creature appearance, hidden `H_D` feet and viewer-facing `H_U` were retained. Static canvas, alpha, reference and file checks passed; actual movement, floor contact, downed/resting presentation, scene lighting, pet bed use and anatomy UI have not been established in-game.

Check the current Porg icon, all eight poses, scale beside Core pets, petting, pet-bowl eating, sleeping, cloning, trader availability, starting-pet setup and save/load. Silent vocal events are intentional in the current release; no Porg call recordings are included. Adapted native pet anatomy and movement contributions are an engine scaffold, not new bird physiology or flight mechanics. A failed in-game observation should be recorded before choosing a correction.

## Whole-catalogue verification

Review each asset individually, recording the installed version, item/species ID, pose, body type, equipment combination and a reproducible observation. Check normal and horizontal facings, animation/state changes, tint and eyes, transparency/fringe, canvas margins, floor contact, shared headwear and garment coverage. Review long weapons and effects at their native grips/canvases rather than stretching native mechanics to match artwork.

Separate visual acceptance from startup, research/crafting/trade discovery, native job/medical behavior, population routes, tutorial stasis hold/release, localization fluency and save/load. Passing a file check or approving a preview does not complete those gameplay checks.

The user confirmed visible Droideka rolling on completed floors and accepted its final animation pace. Keep that acceptance; firing, docking/repair and save/load still need independent scenario coverage.

No Phase 10 repair is authorized merely by this list. Preserve Core behavior, player state, approved racial positioning and unaffected artwork while reviewing one issue at a time.

## Phase 5 follow-up

Review all 19 pets in standing and resting poses. Check K-9 charging and repair, Massiff and Puffer Pig pet interactions, and Falumpaset hauling with a healthy base speed of 75% and capacity of 20. Verify save/load and revisit scale after the Core pet update.
