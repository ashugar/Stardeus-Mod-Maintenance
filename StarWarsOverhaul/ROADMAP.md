# Star Wars Overhaul roadmap

Current status reconciled 4 December 2026. SWO **0.4.97 is installed**, including Porg; installation parity and rollback were verified. Phase 5 continues with the remaining pets. Gameplay/save-load and language fluency remain pending where not individually confirmed. The roadmap may change.

| Phase | Scope and current status |
| --- | --- |
| ~~1 — Equipment reskins and names~~ | Complete. Reskin and rename the native equipment set with Star Wars designs while preserving Core behavior. |
| ~~2 — Structural reskins and names~~ | Complete. Imperial floors, walls, doors, foundations and exterior hulls form the default structural set. |
| ~~3 — Robotic Beings~~ | Complete. Seven native robotic Being designs reskinned, with 95 robotic PNGs and localized labels installed. Native mechanics and layer layouts retained. The B'omarr-inspired Mindjar remains a deliberate cross-faction exception. |
| ~~4 — Additional content~~ | Complete for the approved scope. Additional equipment, definitions, recipes, market/research integration and 15-locale additions installed. Gungan, Sith Order, Kaminoan, Naboo and Genosian structural additions coexist with the Imperial/default set. Build sections distinguish neutral content and faction content; other mods' content remains neutral. Emblem decks removed from build availability. Individual asset refinement remains Phase 10. [Scrollable Research Cards](https://steamcommunity.com/sharedfiles/filedetails/?id=3847106222) is a separate required QoL dependency; the user confirmed its scrolling feature works. |
| 5 — Additional races, droids and pets | In progress. 17 organic race families installed as 20 species IDs, plus the gold Protocol Droid, 2-1B Medical Droid, GH-7 Analysis Droid, Pit Droid, ASP General Purpose Droid, GNK Power Droid, BD-series Droid, AP-5-style Inventory Droid, WDD Adminmech, KX Security Droid, IG-series Droid, B1 Battle Droid, B2 Super Battle Droid, Droideka, FX-7 Medical Assistant, Imperial Dark Trooper and BX Commando Droid, plus Porg as the first added pet. Organic candidate decisions are resolved for the current list. The 17 included main-list droid additions are installed. HK-series Assassin Droid and IG-100 MagnaGuard are explicitly excluded by the user; R-series is not duplicated. Loader remains on a separate model/family-overlap hold. Fifteen main pet candidates and three reserves still need creation, fitting, definitions, translations and approval. A generation failure alone is not a droid exclusion. |
| 6 — Factions | Map Adventurer, Capitalist, Old Earth, Pirate, Scavenger, Sentinel, and Virus to the Star Wars factions that best match their roles. Start with names for the existing factions, then add additional factions. Neutral/default affiliation metadata and configurable population-family eligibility provide groundwork; full faction mapping is not implemented. |
| 7 — Immersive raiding parties | Associate races with suitable equipment, enforce coherent equipment sets, and prevent incompatible races or factions from sharing a raiding party. Add missing equipment where needed. Current population integration is not completed faction/equipment segregation. |
| 8 — Droid personalization | Research individual droid colors. Start with a random color per droid. Aim for player-selected colors from an RGB palette, with a preset palette as the fallback. Retain color choices through save/load. |
| 8B — Sandbox faction tabs | Planned after the Phase 6 faction mapping. The original prepublication target was not completed; this feature remains future work. Organize Star Wars Overhaul assets in the Sandbox build windows under named faction tabs such as Clone Army and Remnant, in place of the mixed Spawn Object listing for those assets. |
| 9 — Reskin Buildings Per Faction | Alter each of the buildings to reflect the Faction they come from, while retaining Core definitions so players can understand what the buildings are supposed to represent. Buildings retain original behavior, just a new skin for each Faction. |
| 10 — In-game asset verification and refinement | After asset creation is complete, review each asset individually in-game, record inconsistencies, and fix them one at a time. Includes all retained garment/headwear fit, facing, coverage, positioning and provisional-view issues. See [Phase 10 review list](PHASE10-ASSET-REVIEW.md). |
| 11 — Code and resource cleanup | Deferred. Review code/resource lifecycles and investigate shutdown texture warnings and residual reload retention. Implement only evidence-backed, owner-scoped fixes after review; preserve native behavior and shared resources. See [Phase 11 cleanup scope](PHASE11-CODE-RESOURCE-CLEANUP.md). |

## Current Phase 5 remaining scope

The organic candidate list is resolved for this pass. Twenty installed organic species IDs represent seventeen families; native Human remains the baseline. Seventeen additional droid types and Porg are installed. HK-series Assassin Droid and IG-100 MagnaGuard are excluded by explicit user decision, R-series is not duplicated, and Loader Droid remains only on a separate distinct-model/family-overlap hold.

Fifteen main pet candidates remain: Tooka Cat, Loth-cat, Voorpak, Convor, Kowakian Monkey-Lizard, Charhound, Vulptex, Kaadu, Eopie, Bantha, Tauntaun, Blurrg, Varactyl, Nexu and Rancor. The three separate research reserves are Massiff, Puffer Pig and Falumpaset. These are candidates, not installed content or promises of taming, riding, flight, breeding or unusual powers. Large footprints, species/faction naming and native behavior must be reviewed before each addition. Tooka and Loth-cat share related-family considerations.

Keep native job programming, no duplicate droid-family additions, neutral/default affiliation groundwork, concept approval, fitted Core comparisons and separate installation approval. The shared civilian-droid arrival pool remains deferred; only the documented existing Protocol allocation is active. No new arrival frequency is inferred from later droid installations.

## Work completed outside the numbered asset batches

- Population integration installed: transfers 25% of eligible Human weight to SWO families, splitting variants within families. Suitable civilian routes allocate 8% of that SWO share to Protocol Droids. Civilian Protocol Droids stay out of raid-tier choices. Existing Beings, explicit presets and other species pools are preserved.
- Tutorial stasis guard installed: ordinary scheduled/requested wake-ups wait for Make Stasis Area Survivable to complete. Emergency ejections and skipped/tutorial-free starts keep native behavior.
- AUMF 1.5.0 integration installed in 0.4.75: build-menu/headwear process hooks with per-world ownership cleanup. Population and stasis lifecycles were not migrated in that change.
- Controlled collection captures completed: retained Harmony history growth fell from 792 to 196 entries/reload; idle-adjusted process-private growth across ten reloads fell from 686.13 to 378.06 MiB. Collection-level observations do not assign RAM to individual mods or prove all residual growth is a leak. Cleanup remains deferred to Phase 11.
- Promotional collages created: clothing (76), Hat-slot equipment (32), Helmet-slot equipment (83), weapons (121), Suit-slot equipment (84), and 17 organic race-family representatives. Counts include the mod's reskinned Core items and added items. Race collage rebuilt directly from sprites and configured tints; it is an illustrative composition, not an in-game rendering test.
- User cleaned/accepted the helmet collage and copied selected images into SWO. User reports placing the accepted revised cover in SWO; the cover combines equipment/portraits, a Super Star Destroyer backdrop, softened purple/cyan framing and the v0.15 compatibility badge. The user subsequently published 0.4.75; no agent Workshop upload occurred. Installed additions after that publication, through current 0.4.97, await the user's next Workshop update. No new publication is claimed here.

## Remaining validation

Phase 10 retains the explicit per-asset issue list. Population route behavior, tutorial hold/release and pending manual requests, actual rendering, anatomy/medical behavior, job programming, localization fluency and save/load require their recorded gameplay checks. User preview approval, file checks and installed parity do not replace those checks.

Historical roadmap snapshots and release receipts retain their original versions, counts, approval states and phase numbers. Current status above supersedes older candidate counts; older references to asset-review Phase 9 map to today's Phase 10. They must not be mass-replaced with current 0.4.97 values.


## Historical phase increments

The release notes below preserve the planning and validation state at each release, rather than describing the current remaining list.

## 0.4.76 Phase 5 increment

The user approved 2-1B fitted sprites, definitions, specialist programming and translations for installation with rollback. One more droid is complete at the creation/approved-installation stage; the remaining list is 16 included droid candidates plus the separate Loader hold, 16 creature candidates and three pet reserves. Actual gameplay and save/load validation remain pending. Earlier image-generation failures do not exclude remaining droid candidates. The published 0.4.75 snapshot remains the GitHub mirror until the user publishes again and the seven-day minimum mirror interval is met.

## Shared civilian-droid arrival pool

Planned later at user direction. Preserve current arrival rates until that policy is designed; GH-7 currently uses native assembly/trade paths, not automatic civilian event allocation.



## 0.4.78 Phase 5 increment

Pit Droid creation and installation approved: native repair/robotics/social profile, social/play needs, tracked/floating and state-selected folded visuals. Source, build and isolated fixture checks passed; native gameplay/save-load validation remains pending. Shared civilian-droid arrival pool remains deferred.

## 0.4.79 Phase 5 increment

ASP General Purpose Droid creation and installation approved: native Construction-primary and unskilled Hauling-support profile, tracked/floating/no-mobilizer artwork, native assembly/trade and fifteen-locale additions. Static checks passed; native gameplay, rendering, save/load and translation fluency remain pending. Shared civilian-droid arrival pool remains deferred.

## 0.4.80 Phase 5 increment

GNK Power Droid creation and installation approved: integrated tracked/floating/no-mobilizer box artwork, native temporary power-support Task and unskilled Hauling, no initial combat, native assembly/trade and fifteen-locale additions. Core's temporary connection provides 5 kW and 1 CPU within its existing limits; no new energy-transfer mechanic. Static checks passed; power-task operation, gameplay, rendering, save/load and language fluency remain pending. Shared civilian-droid arrivals remain deferred.

## 0.4.81 Phase 5 increment

BD-series Droid creation and installation approved: tracked/floating/no-mobilizer artwork, native Research-primary and Repairs-secondary programming with Task/Hauling, no initial combat, native assembly/trade and fifteen-locale additions. No Expedition or fictional scanning/stim/hacking mechanic. Static checks passed; fresh native tasks, acquisition, rendering, mobilizer transitions, save/load and language fluency remain pending. Shared civilian-droid arrivals remain deferred.

## 0.4.82 — AP-5-style Inventory Droid

Adds the approved inventory droid: 21 fitted head/body/state/shadow/icon PNGs, dedicated definitions and seven additions in all 15 locales. Native Hauling and Task are the only initially capable worker jobs; both are unskilled, with no invented skill, speed or carrying bonus. Other worker jobs including Melee/Shooting start incapable. Native later learning, mind transfer and part changes remain available. No initial Social, Piloting or Research specialty and no new hooks.

Native Robot hardware, carrying/storage rules, upkeep, research prerequisite, assembly ingredients/time/energy and worker trade remain. Empty implant, no worn equipment or Equipment need; no added mental-health/Fun needs. Tracked/floating/no-mobilizer appearances follow native hardware. Exact localization keys use `trait.inventory_programming` and `.about`; existing locale bytes are retained. Neutral/default Phase 6 metadata is appended without changing existing populations or arrivals; shared civilian-droid pool remains deferred.

134 data checks and independent final hash/data/art review passed; user approved preview and installation. Fresh startup, native jobs, assembly/trade, rendering/mobilizers, save/load and translation fluency remain pending. GitHub mirroring stays held until user Workshop publication and at most weekly.


## 0.4.83 — WDD Adminmech

Adds the approved cream-and-red WDD Adminmech: 17 body/state/shadow/icon PNGs, dedicated native definitions and seven entries in each of 15 locales. Research is the primary skilled specialty (base generation input 7-9 with affinity); Hauling and Task remain unskilled native work. Other worker jobs, including Melee and Shooting, start incapable. Native later training, mind transfer and part changes remain possible. No invented administration, slicing, stock-management, carrying or research-output bonus.

The compact chassis is body-only, using Core's native body-preview fallback and tracked/floating/no-mobilizer appearances. Native Robot hardware, robotic needs, research prerequisite, assembly ingredients/time/energy and worker trade are retained. Empty implant, no worn equipment or Equipment need, and no extra social/Fun needs. Exact trait localization keys use `trait.w_d_d_programming` and `.about`; old locale bytes remain intact. Neutral/default Phase 6 metadata is appended without altering population shares or civilian arrivals. The shared civilian-droid arrival pool remains deferred.

137 focused data checks, independent 56 data checks, 17 final sprite checks and all 45 frozen candidate hashes passed. User approved visual previews and installation; fresh startup, actual Research/Hauling/Task, assembly/trade, mobilizer/rendering, charge/upkeep, save/load and translation fluency remain pending. No new gameplay code or hooks. GitHub mirroring remains held until user Workshop publication and at most weekly.


## 0.4.84 — KX Security Droid

Adds the approved KX Security Droid: 21 fitted head/body/state/shadow/icon PNGs, dedicated definitions and seven entries in each of 15 locales. Native Hauling, Rescue and Task are the only initially capable worker jobs; all are unskilled, without invented skill, carrying or efficiency bonuses. Remaining jobs, including Melee and Shooting, initially incapable. Native later learning, mind transfer and part changes remain. No added security, patrol, slicing, Research or Social mechanics.

Space Rescue requires native Fly and Carry; Tracks supplies ground movement only, while MiniJet provides flight. Native patient transport uses Hauling and the usual reachability, destination and reservation rules. No initial combat programming does not remove native attack hardware such as BodySlam. Native robotic hardware, upkeep, assembly costs/time/energy/research and worker trade are preserved. Empty implant, no worn equipment slots or Equipment need, and no added mental-health/Fun needs. Head atlas and native tracked/floating/no-mobilizer appearances are included. Profile neck anchors were corrected without changing native positioning metadata.

Exact trait keys use `trait.k_x_programming` and `.about`; old translation bytes remain intact. Neutral/default Phase 6 metadata is appended with no population-share, raid or civilian-arrival change. Shared civilian-droid pool remains deferred. Candidate passed 137 focused data checks, 169 independent data checks, 21 sprite checks and 49 frozen hashes. User approved visual previews and installation. Fresh startup, actual Hauling/Task and flight-gated Rescue, assembly/trade, mobilizer/head/body rendering, upkeep, retraining and save/load remain pending, as does translation fluency. No new gameplay code or hooks. GitHub mirroring stays held until user Workshop publication and at most weekly.


## 0.4.85 — IG-series assassin Droid

Adds the approved IG-series assassin droid: 21 fitted head/body/state/shadow/icon PNGs, dedicated definitions and seven entries in each of 15 locales. Shooting and Melee start at base generation input 7–9 with affinities. Hauling and native Task are unskilled support work; Medical, Research, Rescue and unrelated jobs start incapable. Native later learning and part/mind changes remain. The Weapon-only inventory and native Equipment need support weapon use without adding armor slots. Existing locale bytes are preserved; native trait keys use `trait.i_g_programming` and `.about`.

The IG-only weapon system permits native Weapon-slot items otherwise blocked by the humanoid-only robot weapon-law rule, while leaving other species and global weapon scores unchanged. Automatic selection prefers the reviewed native SniperRifle01 plus E17d, Kuruk, Fennec, Bossk, Amban and Tusken rifle peers; the Ewok bow and other weapons remain legal fallback choices. This categorical preference can select a weaker sniper over a stronger non-sniper. Native quality/hysteresis within each class, compatibility, availability and player equipment policies remain authoritative. A one-time manual equip can later be reconsidered if automatic selection stays enabled.

Two exact hooks use one AUMF process-lifetime group with weak per-world binding, membership/conflict guards and cheap IG-only entry checks. Initialization disarms prior bindings before failure; no reload unpatch/repatch churn or new save schema. A conflict/failure restores native weapon rules, which may drop an illegal weapon. Generic item tooltips can still state the broad robot-law restriction. No caregiver, self-destruct or other canon mechanic is added.

Native Robot body/hardware/upkeep, assembly ingredients/time/energy/research and trade are preserved. Head atlas and native tracked/floating/no-mobilizer appearances included; collar anchors corrected without changing native positioning metadata. Zero raids, neutral/default Phase 6 planning append, no population shares or civilian-pool change. User approved revised assassin profile and installation. Candidate checks: 137 focused and 170 independent data assertions, 21 art files, 34 implementer and 45 independent production-source callback assertions with controlled stubs; 61 reviewed candidate files. These are not real Harmony/AUMF or gameplay tests. Fresh startup, automatic/manual/pinned weapon policies, shooting/melee work, restrictions, acquisition/reservations, mobilizers/rendering, recruitment/Asimov transitions, repeated reload and equipped-weapon save/load remain pending, as does translation fluency. GitHub mirroring stays held until user Workshop publication and at most weekly.


## 0.4.86 — B1 Battle Droid

Adds the approved B1 Battle Droid: 21 fitted head/body/state/shadow/icon PNGs, dedicated definitions and seven entries in each of 15 locales. Shooting starts at base generation input 7–9 with affinity; Hauling and native Task are unskilled support. Other 17 jobs, including Melee, Medical, Research and Rescue, start incapable. Native later learning, player priorities and part/mind changes remain. Weapon-only inventory and native Equipment need retained; no unrelated social/mood or Research ability additions.

Core Robot hardware, upkeep, assembly ingredients/time/energy/research and trade remain after identity substitution. Core-style Weapon rendering metadata restored before Head. Handgun, SMG and the existing B1 Separatist blaster rifle are legal under native robot rules; humanoid-only weapons retain normal robot-law restrictions. No extension of IG weapon-law exemption or sniper preference, no forced rifle/hard loadout filter and no new hooks. Zero raids, neutral/default Phase 6 planning append, no population or civilian arrival share changes.

Head/neck and torso/mobilizer joins corrected; reviews rebuilt from actual native Looks. Candidate checks: 138 focused data assertions, 57 independent checks, 21 sprites and final 49-file identity review. User approved previews and installation. Unarmed static composites do not prove equipped-weapon placement, hover/jitter or game lighting. Fresh startup, assembly/trade, Shooting/Hauling/Task, weapon policies/law, armed rendering, mobilizer states, upkeep, retraining and save/load remain pending, along with translation fluency. GitHub mirroring remains held until user Workshop publication and no more than weekly.


## 0.4.93 — Double the current Droideka animation rate

At the user's request, doubles the 0.4.92 rolling animation rate from 3x to 6x the original phase rate. Only RollingAnimationRate changes from 3.0 to 6.0. Travel speed, native movement callbacks, world identity, reversal/freeze/wrap handling, combat/grounding/ownership guards, stats and artwork are unchanged. Version surfaces and release notes are synchronized.

The new pace requires user visual acceptance. The prior visible rolling confirmation does not establish firing, docking/repair or save/load validation. GitHub mirroring remains held until user Workshop publication. Selective installation and rollback evidence are recorded separately.

## 0.4.92 — Faster Droideka rolling animation

User confirmed that the 0.4.91 rolling mechanics are visible and working. This update multiplies only distance-driven visual phase advance by 3.0. Travel speed, drive stats, paths, collision, damage, programming, stationary firing, world identity and ownership guards are unchanged. All four facings and reversals use the same multiplier; blocked/nonmovement states still do not advance. Approved sprites and native movement callbacks remain unchanged.

The earlier rolling failure is user-confirmed resolved at the visible movement level. Firing, docking/repair and save/load are not thereby validated. The new animation pace still needs user visual acceptance. GitHub mirroring remains held until user Workshop publication; installation and rollback evidence are recorded separately.

## 0.4.91 — Droideka world-readiness and rolling callback repair

The 0.4.90 user test confirmed valid identity, loaded assets, completed-floor operational checks and pending movement, but world-hook readiness was false and the native animation callback never ran. Exact Core code initializes systems before a new game's GameId increment, invalidating the earlier captured binding. Native non-animated robot looks also skip Animate during ordinary movement.

This repair binds the Droideka world after the native post-load/new-world signal, verifying the exact current system/state, final identity, complete hook membership and ownership. The binding remains fail-closed during initialization. A strictly checked ordinary-movement callback receives native travel distance after the native position update, independently of IsAnimated. Native motion instructions, animation settings, paths and orders remain unchanged; no broad teleport observer or displacement guess is used. All combat, grounded firing, provider-lifetime, docking and stasis safeguards remain.

Approved sprites and translations are unchanged. Bounded diagnostic records remain for the verification pass. Fresh 0.4.91 startup, the drafted four-direction floor test, stop/deploy, safe firing and save/load still require user verification. Installation and rollback evidence are recorded separately. GitHub mirroring remains held until user Workshop publication.

## 0.4.90 — Temporary Droideka rolling diagnostic

The user confirmed the 0.4.89 Sandbox icon repair, but moving Droidekas still remain deployed on completed floors while orienting correctly and leaving native drive trails. Exact native investigation has not proven the remaining failing state. This build adds bounded observations through existing callbacks to identify that condition; it is not a confirmed rolling repair.

Diagnostic records distinguish callback execution, current-body identity, readiness, operational checks, moving-state selection, look ownership and applied frames. World/body limits reserve first-motion information. Observations do not change movement, combat, grounding, docking, storage/stasis, ownership, jobs, saves or artwork. After a fresh user floor-move-and-stop test, inspect Player.log before deciding on a corrective change. GitHub mirroring remains held until user Workshop publication. Deployment and rollback evidence are recorded separately.

## 0.4.89 — Droideka icon and rolling repair

Repairs the Sandbox PreviewIcon reference to the existing Icons/Droideka artwork and supplies Core-named alternate body frames (_1 before the facing). Asset readiness follows native loaded texture-quality dimensions and pixels-per-unit, retaining all required state/coarse checks. Animation frames use component-owned copies with native part scale; shared sprites remain unchanged. Rolling circumference follows the rendered wheel size at the active quality, including Core's integer PPU behavior. Asset failures report one bounded reason instead of silently disabling the state.

The 0.4.88 user test exposed the missing icon and deployed sliding; its log confirms Droideka safety hooks loaded. The repair preserves approved artwork and all combat, grounding, docking, storage/stasis and ownership guards. No jobs, damage, speed, armor, population shares, save format or other beings change. Fresh 0.4.89 startup, folding/rolling, firing, docking and save/load require user verification. Installation/rollback evidence is recorded separately; GitHub remains held until user Workshop publication.

## 0.4.88 — Droideka

Adds the approved deployed tripod and folded rolling chassis, including the revised six-phase overhead Up/Down running surface and unchanged approved Left/Right wheel animation. Six Up/Down phases map into twelve runtime slots without changing movement logic. Ground-only drive uses 1.5 times native Tracks' healthy speed input; native quality/state limits remain. Raw body armor increases ten percent over the selected battle-droid baseline (Sharp/Piercing/Blunt 2.2, Energy 0.55), with no shield, extra hit points or resistance bonus.

Initial Shooting 7–9 with affinity and secondary Melee 4–6 are the only starting work roles. Personal needs/idle/docking remain native. The visible twin cannons share one aggregate SMG-equivalent attack and native single-muzzle effect. Entry and emission guards require stationary supported ground and stop firing during movement, carrying, docking, repair or discharge. No worn equipment slots. Storage/stasis reconstruction preserves the existing body-owned cannon through explicit ownership release/rebind, without duplicate attacks.

Native robot parts, upkeep, assembly/trade and later learning remain; no population or arrival-share change. Nine translation additions in each of fifteen locales. The private build and focused binary/source/model/data/art checks passed; fresh game startup, movement/fire interruption, docking/repair/discharge, stasis/storage, part/mind changes and save/load remain pending. Visual previews and installation approved by user. Actual copying and rollback evidence are recorded separately. GitHub mirroring stays on hold until user Workshop publication, at most weekly.

## 0.4.87 — B2 Super Battle Droid

Adds the approved B2 Super Battle Droid: 17 fitted integrated-body/state/shadow/icon PNGs, dedicated definitions and seven entries in each of 15 locales. Shooting starts at base generation input 7–9 with Shooting-only affinity; Melee is secondary at 4–6 without affinity. Native Task remains internal/unskilled support. Other 17 jobs, including Hauling, Medical and Research, start incapable. Native later learning, player priorities and part/mind changes remain.

Core Robot body, 13-slot hardware, upkeep, assembly ingredients/time/energy/research and trade remain after identity substitution. Weapon-only equipment and native Equipment need remain. Body-only appearance removes only Head, retains exact native Weapon rendering metadata and uses native Head-to-body preview fallback. No new head atlas, intrinsic wrist cannon, armor/strength bonus, forced loadout or extension of IG weapon-law/sniper logic. Ordinary robot weapon restrictions remain. Zero raids, neutral/default Phase 6 planning append, no population/civilian arrival share changes.

Candidate checks: 137 focused data assertions, 85 independent checks, 17 sprites and final 45-file identity review. User approved previews and installation. All body/track joins reviewed. Unarmed static composites do not prove equipped-weapon placement, hover/jitter or game lighting. Fresh startup, assembly/trade, Shooting/Melee/Task, weapon policies/law, armed rendering, mobilizer states, upkeep, retraining and save/load remain pending, along with translation fluency. GitHub mirroring remains held until user Workshop publication and no more than weekly.



## 0.4.94 — FX-7 Medical Assistant

Adds the approved reference-based FX-7 column chassis: tracked, flight and no-mobilizer views, native shadows and a dedicated preview icon. The corrected D tracks mirror U. Medical and Robotics start at 7–9 with affinity, with native Rescue and Task support; no Research, general Hauling or worn equipment. Native space rescue requires Fly and Carry, so the default Tracks configuration must be replaced with flight hardware for that work. Surgical patient transport remains another qualified hauler's job.

One narrowly scoped native incapability hook keeps FX-7-origin minds noncombatant through ordinary native training and part changes. It follows the mind through transfers and retains no world state. Other species/jobs and Droideka hooks are unchanged. If hook ownership or registration cannot be accepted, a warning reports the fallback to initial restrictions; arbitrary external direct attack calls are outside its scope. Native ML can still train an unusable combat skill; no training UI/queue changes are included.

Native robot anatomy, upkeep, docking, assembly costs/research and trade remain. Zero raid weights and neutral/default Phase 6 planning membership are included; civilian arrival rates remain unchanged. Seven translation additions in each of fifteen locales preserve prior rows. Build, focused source-fixture and independent art/data checks passed; fitted previews and installation approved by user. Fresh startup, surgery/robotic work, Rescue, mobilizer changes, training, transfers, docking and save/load remain pending, as does translation fluency. GitHub mirroring stays held until user Workshop publication, at most weekly. Installation and rollback evidence are recorded separately.



## 0.4.97 — Porg companion pet

Adds the approved Porg whole-creature pet: eight transparent body frames and a dedicated preview icon, fitted at small-to-medium-dog presence with the approved upright and horizontal views. H_D feet remain hidden and H_U looks toward the viewer. Native Dog scale/offset and functional pet body statistics are retained; Porg-labelled parts adapt the native anatomy, including its abstract limb movement contributions and disposal yields. This is not a new bird physiology or flight simulation.

Native Biological/Animal/Pet flags, companion Melee/Social/Task jobs, needs, petting, bed/bowl use, Animal cloning through the existing CloneDog research and native Dog costs, and Pet trader stock are integrated. No equipment or industrial worker profile is granted. Porg enters Core's uniform random starting-pet pool; its direct stasis weight is zero, and existing species-specific personal pet-request quests are unchanged. Attack/pain vocal arrays are intentionally silent; generic impact effects remain. No bird voice recordings are added.

Thirty lookup additions in each of fifteen locales preserve all prior translation bytes; three Porg name-pool files retain ordinary native pet names. Neutral/default affiliation is planning metadata. Approved appearance and fitted comparisons passed source/data/art review; installation was approved by the user. Actual startup, movement/ground contact, petting, eating, beds, anatomy UI, cloning, trade, starting selection and save/load remain pending, as does translation fluency. Installation/rollback evidence is separate. GitHub mirroring remains held until user Workshop publication.

## 0.4.96 — BX Commando Droid

Adds the approved grey/copper BX combat droid: four shared heads, tracked/flight/no-mobilizer bodies, native shadows and a dedicated preview icon. Native robot anatomy, needs, stats, assembly/research costs, trade and docking remain. Tracks are the native default; flight artwork follows fitted flight hardware. No Dark Trooper Mini Jet override or special armor bonus is applied.

Shooting and Melee start at 7–9 with affinity; Expedition starts at 4–6, with native Task support. Other jobs start unavailable under native retraining. The single Weapon slot supports the 121 inspected Core/SWO weapons' physical-fit requirements through the existing guarded shared integration. BX keeps native weapon choice; sniper preference remains IG-only. No additional hook or equipment slot is introduced.

Seven new keys in each of fifteen locales preserve existing rows. Neutral/default planning membership is included; faction restrictions and population/event shares remain unchanged. Fitted artwork and installation approved by user. Build and focused/independent checks passed. Actual startup/registration, equipping/firing/melee, Expedition boarding/return, hardware changes, docking and save/load remain pending, as does translation fluency. GitHub mirroring stays held until user Workshop publication. Installation and rollback evidence are recorded separately.

## 0.4.95 — Imperial Dark Trooper

Adds the approved reference-based combat droid with four shared heads, tracked/flight/no-mobilizer body views, native shadows and a dedicated icon. Tracked and no-mobilizer appearances retain visibly destroyed jetpacks; flight packs are intact. Lower armor in the no-mobilizer side views is completed from the approved flight artwork. Native robot anatomy, needs, stats, assembly/research costs, trade and docking remain.

Shooting and Melee start at 7–9, Expedition at 4–6, with native Task support; other jobs start unavailable under native retraining. One native Weapon slot supports all 121 inspected Core/SWO weapons' physical-fit requirements. Shared weapon integration keeps the existing owner/targets and IG-only sniper preference; Dark Troopers retain native weapon choice. Weapon world bindings refresh on native AfterLoadState for fresh-world identity.

The default mobilizer is Mini Jet, protected by native generation settings without permanently granting Fly. A narrowly scoped fresh-ID-zero activation rule supplies an initial missing/different mobilizer, preserves existing part state and wounds, and refreshes appearance after successful activation. Installed wounded Mini Jets, later damage, player swaps and registered existing entities remain untouched. Pre-registered dormant data, already loaded custom slots and factories bypassing activation are not a universal every-event guarantee. Ownership/framework failure logs a native-default fallback. No periodic repair, new shield or armor bonus is added.

Seven new translation keys in each of fifteen locales preserve existing rows. Neutral/default planning membership is included; faction restrictions and population shares remain separate work. Build and focused/independent checks passed; artwork and installation approved by user. Actual startup/registration, weapons, Expedition boarding/return, normal/damaged spawns, mobilizer transitions, docking, reload/save-load and translation fluency remain pending. GitHub mirroring remains held until user Workshop publication. Installation and rollback evidence are recorded separately.

