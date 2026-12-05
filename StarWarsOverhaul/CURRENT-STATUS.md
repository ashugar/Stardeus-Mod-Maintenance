# Star Wars Overhaul — current status

Updated 4 December 2026. Current installed release: **0.4.97**. Porg installation, file parity and rollback verification are complete. Fresh startup/gameplay/save-load remain pending. The user has not yet reported publishing this Workshop update; GitHub mirroring remains on hold.

## Installed content

- Phases 1–4 complete for the approved scope: native equipment/structure reskins, seven native robotic Being reskins, additional equipment and five additional faction structural sets.
- Phase 5 in progress: 17 organic race families / 20 organic species IDs plus Protocol Droid, 2-1B Medical Droid, GH-7 Analysis Droid, Pit Droid, ASP General Purpose Droid, GNK Power Droid, BD-series Droid, AP-5-style Inventory Droid, WDD Adminmech, KX Security Droid, IG-series Droid, B1 Battle Droid, B2 Super Battle Droid, Droideka, FX-7 Medical Assistant, Imperial Dark Trooper and BX Commando Droid, plus Porg as the first added pet. Human and native robotic baselines retained. All 17 included main-list droid additions are installed. Loader Droid remains on a separate model/family-overlap hold. HK-series Assassin Droid and IG-100 MagnaGuard are excluded by the user because enough battle droids are present; R-series is not duplicated. Fifteen main pet candidates and three reserves remain unimplemented. Prior image-generation failure alone is not a droid exclusion.
- Catalogued promotional selections: 76 Clothing-slot, 32 Hat-slot, 83 Helmet-slot, 121 Weapon-slot, 84 Suit-slot items, including reskinned Core counterparts. Names such as “helmet” do not override the native equipment-slot classification.
- Added race families: Wookiee, Ewok, Jawa, Gungan, Kaminoan, Twi'lek, Lasat, Geonosian, Umbaran, Trandoshan, Pau'an, Kel Dor, Zabrak, Pantoran, Kyuzo, Chiss and Bothan. Variants and candidate exclusions remain in the Phase 5 checklist.
- Neutral/default affiliation groundwork is planning metadata; full faction restrictions and raid equipment segregation remain Phases 6–7.
- Population selection and tutorial stasis safety installed in 0.4.73/0.4.74; AUMF 1.5.0 build-menu/headwear lifecycle integration installed in 0.4.75. Requires AUMF 1.5.0. Do not confuse these separate feature scopes.
- [Scrollable Research Cards](https://steamcommunity.com/sharedfiles/filedetails/?id=3847106222) is now a required separate dependency, alongside AUMF 1.5.0. The user previously confirmed its scrolling feature works; dependency declaration does not imply every current asset has been tested.

This documentation audit checked AUMF 1.5.0 and Scrollable Research Cards 1.1.0. The manifest GameVersion label is 0.15.26, matching the inspected Core build family (0.15.26.3276); the label is not a hard minimum-version gate or proof of gameplay testing. Dependency IDs and SWO release 0.4.97 are separate version surfaces. Existing Player.log loading lines identify the 0.4.97 SWO DLL and SRC 1.1.0 on Core 0.15.26.3276; those lines do not establish a completed startup or Porg feature test, and the newly declared mandatory dependency still needs a fresh load check.

## Current validation boundaries

The 0.4.97 installation copied 70 selected files: 23 replacements with verified rollback copies and 47 additions. Complete installed-file parity passed; all 12,460 unselected files were preserved. Source changes in the release build were version-only. This is installation evidence, not a game-startup, gameplay or save-safety guarantee.

User-confirmed Droideka acceptance covers visible rolling on completed floors and the final animation pace (six times the original phase rate). Firing, docking/repair and save/load still need their separate checks. Release-specific testing statements below retain their historical state.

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

## 0.4.94 — FX-7 Medical Assistant

Adds the approved reference-based FX-7 column chassis: tracked, flight and no-mobilizer views, native shadows and a dedicated preview icon. The corrected D tracks mirror U. Medical and Robotics start at 7–9 with affinity, with native Rescue and Task support; no Research, general Hauling or worn equipment. Native space rescue requires Fly and Carry, so the default Tracks configuration must be replaced with flight hardware for that work. Surgical patient transport remains another qualified hauler's job.

One narrowly scoped native incapability hook keeps FX-7-origin minds noncombatant through ordinary native training and part changes. It follows the mind through transfers and retains no world state. Other species/jobs and Droideka hooks are unchanged. If hook ownership or registration cannot be accepted, a warning reports the fallback to initial restrictions; arbitrary external direct attack calls are outside its scope. Native ML can still train an unusable combat skill; no training UI/queue changes are included.

Native robot anatomy, upkeep, docking, assembly costs/research and trade remain. Zero raid weights and neutral/default Phase 6 planning membership are included; civilian arrival rates remain unchanged. Seven translation additions in each of fifteen locales preserve prior rows. Build, focused source-fixture and independent art/data checks passed; fitted previews and installation approved by user. Fresh startup, surgery/robotic work, Rescue, mobilizer changes, training, transfers, docking and save/load remain pending, as does translation fluency. GitHub mirroring stays held until user Workshop publication, at most weekly. Installation and rollback evidence are recorded separately.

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

## 0.4.86 — B1 Battle Droid

Adds the approved B1 Battle Droid: 21 fitted head/body/state/shadow/icon PNGs, dedicated definitions and seven entries in each of 15 locales. Shooting starts at base generation input 7–9 with affinity; Hauling and native Task are unskilled support. Other 17 jobs, including Melee, Medical, Research and Rescue, start incapable. Native later learning, player priorities and part/mind changes remain. Weapon-only inventory and native Equipment need retained; no unrelated social/mood or Research ability additions.

Core Robot hardware, upkeep, assembly ingredients/time/energy/research and trade remain after identity substitution. Core-style Weapon rendering metadata restored before Head. Handgun, SMG and the existing B1 Separatist blaster rifle are legal under native robot rules; humanoid-only weapons retain normal robot-law restrictions. No extension of IG weapon-law exemption or sniper preference, no forced rifle/hard loadout filter and no new hooks. Zero raids, neutral/default Phase 6 planning append, no population or civilian arrival share changes.

Head/neck and torso/mobilizer joins corrected; reviews rebuilt from actual native Looks. Candidate checks: 138 focused data assertions, 57 independent checks, 21 sprites and final 49-file identity review. User approved previews and installation. Unarmed static composites do not prove equipped-weapon placement, hover/jitter or game lighting. Fresh startup, assembly/trade, Shooting/Hauling/Task, weapon policies/law, armed rendering, mobilizer states, upkeep, retraining and save/load remain pending, along with translation fluency. GitHub mirroring remains held until user Workshop publication and no more than weekly.

## 0.4.85 — IG-series assassin Droid

Adds the approved IG-series assassin droid: 21 fitted head/body/state/shadow/icon PNGs, dedicated definitions and seven entries in each of 15 locales. Shooting and Melee start at base generation input 7–9 with affinities. Hauling and native Task are unskilled support work; Medical, Research, Rescue and unrelated jobs start incapable. Native later learning and part/mind changes remain. The Weapon-only inventory and native Equipment need support weapon use without adding armor slots. Existing locale bytes are preserved; native trait keys use `trait.i_g_programming` and `.about`.

The IG-only weapon system permits native Weapon-slot items otherwise blocked by the humanoid-only robot weapon-law rule, while leaving other species and global weapon scores unchanged. Automatic selection prefers the reviewed native SniperRifle01 plus E17d, Kuruk, Fennec, Bossk, Amban and Tusken rifle peers; the Ewok bow and other weapons remain legal fallback choices. This categorical preference can select a weaker sniper over a stronger non-sniper. Native quality/hysteresis within each class, compatibility, availability and player equipment policies remain authoritative. A one-time manual equip can later be reconsidered if automatic selection stays enabled.

Two exact hooks use one AUMF process-lifetime group with weak per-world binding, membership/conflict guards and cheap IG-only entry checks. Initialization disarms prior bindings before failure; no reload unpatch/repatch churn or new save schema. A conflict/failure restores native weapon rules, which may drop an illegal weapon. Generic item tooltips can still state the broad robot-law restriction. No caregiver, self-destruct or other canon mechanic is added.

Native Robot body/hardware/upkeep, assembly ingredients/time/energy/research and trade are preserved. Head atlas and native tracked/floating/no-mobilizer appearances included; collar anchors corrected without changing native positioning metadata. Zero raids, neutral/default Phase 6 planning append, no population shares or civilian-pool change. User approved revised assassin profile and installation. Candidate checks: 137 focused and 170 independent data assertions, 21 art files, 34 implementer and 45 independent production-source callback assertions with controlled stubs; 61 reviewed candidate files. These are not real Harmony/AUMF or gameplay tests. Fresh startup, automatic/manual/pinned weapon policies, shooting/melee work, restrictions, acquisition/reservations, mobilizers/rendering, recruitment/Asimov transitions, repeated reload and equipped-weapon save/load remain pending, as does translation fluency. GitHub mirroring stays held until user Workshop publication and at most weekly.

## 0.4.84 — KX Security Droid

Adds the approved KX Security Droid: 21 fitted head/body/state/shadow/icon PNGs, dedicated definitions and seven entries in each of 15 locales. Native Hauling, Rescue and Task are the only initially capable worker jobs; all are unskilled, without invented skill, carrying or efficiency bonuses. Remaining jobs, including Melee and Shooting, initially incapable. Native later learning, mind transfer and part changes remain. No added security, patrol, slicing, Research or Social mechanics.

Space Rescue requires native Fly and Carry; Tracks supplies ground movement only, while MiniJet provides flight. Native patient transport uses Hauling and the usual reachability, destination and reservation rules. No initial combat programming does not remove native attack hardware such as BodySlam. Native robotic hardware, upkeep, assembly costs/time/energy/research and worker trade are preserved. Empty implant, no worn equipment slots or Equipment need, and no added mental-health/Fun needs. Head atlas and native tracked/floating/no-mobilizer appearances are included. Profile neck anchors were corrected without changing native positioning metadata.

Exact trait keys use `trait.k_x_programming` and `.about`; old translation bytes remain intact. Neutral/default Phase 6 metadata is appended with no population-share, raid or civilian-arrival change. Shared civilian-droid pool remains deferred. Candidate passed 137 focused data checks, 169 independent data checks, 21 sprite checks and 49 frozen hashes. User approved visual previews and installation. Fresh startup, actual Hauling/Task and flight-gated Rescue, assembly/trade, mobilizer/head/body rendering, upkeep, retraining and save/load remain pending, as does translation fluency. No new gameplay code or hooks. GitHub mirroring stays held until user Workshop publication and at most weekly.

## 0.4.83 — WDD Adminmech

Adds the approved cream-and-red WDD Adminmech: 17 body/state/shadow/icon PNGs, dedicated native definitions and seven entries in each of 15 locales. Research is the primary skilled specialty (base generation input 7-9 with affinity); Hauling and Task remain unskilled native work. Other worker jobs, including Melee and Shooting, start incapable. Native later training, mind transfer and part changes remain possible. No invented administration, slicing, stock-management, carrying or research-output bonus.

The compact chassis is body-only, using Core's native body-preview fallback and tracked/floating/no-mobilizer appearances. Native Robot hardware, robotic needs, research prerequisite, assembly ingredients/time/energy and worker trade are retained. Empty implant, no worn equipment or Equipment need, and no extra social/Fun needs. Exact trait localization keys use `trait.w_d_d_programming` and `.about`; old locale bytes remain intact. Neutral/default Phase 6 metadata is appended without altering population shares or civilian arrivals. The shared civilian-droid arrival pool remains deferred.

137 focused data checks, independent 56 data checks, 17 final sprite checks and all 45 frozen candidate hashes passed. User approved visual previews and installation; fresh startup, actual Research/Hauling/Task, assembly/trade, mobilizer/rendering, charge/upkeep, save/load and translation fluency remain pending. No new gameplay code or hooks. GitHub mirroring remains held until user Workshop publication and at most weekly.

## 0.4.82 — AP-5-style Inventory Droid

Adds the approved inventory droid: 21 fitted head/body/state/shadow/icon PNGs, dedicated definitions and seven additions in all 15 locales. Native Hauling and Task are the only initially capable worker jobs; both are unskilled, with no invented skill, speed or carrying bonus. Other worker jobs including Melee/Shooting start incapable. Native later learning, mind transfer and part changes remain available. No initial Social, Piloting or Research specialty and no new hooks.

Native Robot hardware, carrying/storage rules, upkeep, research prerequisite, assembly ingredients/time/energy and worker trade remain. Empty implant, no worn equipment or Equipment need; no added mental-health/Fun needs. Tracked/floating/no-mobilizer appearances follow native hardware. Exact localization keys use `trait.inventory_programming` and `.about`; existing locale bytes are retained. Neutral/default Phase 6 metadata is appended without changing existing populations or arrivals; shared civilian-droid pool remains deferred.

134 data checks and independent final hash/data/art review passed; user approved preview and installation. Fresh startup, native jobs, assembly/trade, rendering/mobilizers, save/load and translation fluency remain pending. GitHub mirroring stays held until user Workshop publication and at most weekly.

## 0.4.81 — BD-series Droid

Adds the approved BD-series research assistant: 21 fitted head/body/state/shadow/icon PNGs, dedicated native-equivalent definitions and seven additions in all 15 locales. Research input curve 7–9, Repairs 4–6, with Task and native unskilled Hauling support. Other worker jobs, including combat, start incapable; native later retraining, mind transfer and part changes remain. Native scheduling stays in charge. Research explicitly supplies Research as well as Manipulate; Repairs retains Build and SkilledLabor. No Expedition, Medical, Robotics or Social specialty, passive scanning, stims or hacking powers.

Native Robot hardware, upkeep, carrying, research prerequisite, assembly ingredients/time/energy and worker trade are retained. Empty implant, no worn equipment or Equipment need, no added mental-health/Fun needs. Tracked/floating/no-mobilizer appearances follow native hardware. Exact acronym localization keys are `trait.b_d_programming` and `.about`; all previous locale bytes remain preserved.

The candidate passed 135 static data checks, 69 independent data assertions and final 21-sprite review. User approved artwork and installation. Fresh startup, actual Research/Repairs/Task/Hauling work, assembly/trade, mobilizer/rendering, save/load and language fluency remain pending. Expedition crew eligibility and shared civilian-droid arrivals remain deferred; existing population shares stay unchanged. No new code behavior or hooks. GitHub mirroring remains held until user Workshop publication and no more than weekly.
## 0.4.80 — GNK Power Droid

Adds the approved GNK Power Droid with 17 fitted PNGs, an integrated body-only chassis, native species/programming, an assembly recipe and seven new keys in all 15 locales. Initial work is native internal Task and unskilled Hauling, without fabricated skill, carrying or output bonuses. Other worker jobs, including combat, start incapable; normal later training, mind transfer and hardware changes remain. No worn equipment slots, Equipment need, extra social/Fun needs or separate head atlas.

Eligible player-directed temporary connections use Core's existing robotic worker role: fixed 5 kW and 1 CPU while attending the target, subject to the native real Ship CPU, one-game-day and cancellation limits. Native batteries supply Recharge, the core supplies SkilledLabor, and carrying hardware remains native. Ordinary energy use continues; this is not proportional battery export or direct bot-to-bot charging. Existing native robots retain their own access to the command. Native assembly ingredients, time, energy, research prerequisites and worker trade are unchanged except the new product identity.

The candidate passed 134 static data checks and independent native/art review. Body-only tracked, floating and no-mobilizer appearances use native mobilizer behavior. Exact native acronym keys are `trait.g_n_k_programming` and `.about`; old locale bytes remain preserved. User approved previews and installation; actual startup, power-command operation/cleanup, hauling, acquisition, rendering, save/load and language fluency remain pending. Shared civilian-droid arrivals remain deferred and population shares unchanged. No new code behavior or Harmony hooks. GitHub mirroring stays on hold until user Workshop publication, no more than weekly.
## 0.4.79 — ASP General Purpose Droid

Adds the approved ASP General Purpose Droid with 21 fitted PNGs, native-equivalent species/chassis/programming, an assembly recipe and seven added keys in all 15 locales. Construction base generation input is 7–9 with a work affinity. Hauling is enabled as supporting native Unskilled work, without a skill curve or throughput bonus. Initial Construction, Hauling, Task and Rescue are allowed; combat and unrelated jobs start incapable. Native later retraining, mind transfer and hardware changes remain available. No worn equipment slots, artificial carrying/storage bonus or extra social/Fun features.

Native robot hardware, electricity/maintenance/temperature needs, trade and assembly requirements are retained; original Robot ingredients, time and energy are unchanged. Tracked/floating/no-mobilizer artwork follows the native mobilizer. Native ASP trait localization uses the verified acronym-derived keys `trait.a_s_p_programming` and `.about`; all prior locale bytes remain preserved. No new behavioral code or Harmony hooks.

The candidate passed 133 static data checks and independent native/art review. User approved previews and installation. Fresh startup, actual Construction/Hauling, assembly/trade, mobilizer changes, retraining, save/load, scaled visual fit and translation fluency remain pending. Shared civilian-droid arrivals remain deferred; existing population shares are unchanged. GitHub mirroring stays on hold until user Workshop publication, no more than weekly.
## 0.4.78 — Pit Droid

Adds the approved Pit Droid with 29 fitted PNGs, separate species/chassis/programming, native assembly recipe and seven added keys in all 15 locales. Repairs and Robotics base generation inputs 7–9 (both loved), Social 4–6. Initial Medical, Research, Melee/Shooting and unrelated jobs incapable; native later retraining/mind/part changes remain. No worn equipment slots. Conversation hardware plus native MentalHealth and Fun needs support social participation and play; no new sabotage or prank AI is added.

Native tracked/floating/no-mobilizer visuals remain hardware-driven. A species-only native visual component selects folded head/body art for actual dock membership (including charged rest), actual repair-station treatment, or living Discharged state. It restores current hardware appearance and preserves native rest/downed rotation, charge, repair, jobs, reservations and other species. No new Harmony hooks. Core Robot assembly ingredients/time/energy remain unchanged.

The candidate passed 135 data checks and 85 actual-source fixture checks with engine substitutes; native build passed. These are not gameplay tests. User approved fitted previews and installation; fresh startup, actual work/social/play behavior, assembly/trade, dock/repair/discharge/recovery, hardware changes, save/load and translation fluency remain pending. Shared civilian-droid arrivals remain deferred; existing population shares unchanged. GitHub mirroring remains held until user Workshop publication, no more than weekly.

## 0.4.77 — GH-7 Analysis Droid

Adds the approved GH-7 tracked/floating specialist with 21 fitted PNGs, separate species/chassis/programming, native assembly recipe and seven added keys in all 15 locales. Medical and Robotics base generation inputs 7–9 (both loved), Research 4–6. Initial Melee/Shooting and unrelated jobs incapable; native later training/mind/part changes remain. No worn equipment slots. Native robot hardware, needs, docking, trade and mobilizer behavior retained; Core Robot assembly costs/time/energy unchanged. No new Harmony behavior.

The shared civilian-droid arrival pool is deferred. Existing organic and Protocol population shares remain unchanged; GH-7 is not added to random capsule/survivor events, organic stasis or combat raids. User approved fitted previews and installation; fresh startup, actual work, assembly/trade, mobilizer changes, training and save/load remain pending. Translation fluency and runtime asset fit remain unverified. GitHub mirroring stays on hold until user Workshop publication, no more than weekly.

## 0.4.76 medical specialist

The 2-1B release contains 21 fitted PNGs, native-peer robotic definitions, Medical/Research/Robotics input curves, initial specialist programming and seven localized rows per locale. Native task requirements and later retraining remain. The user approved the three mobilizer-state comparison sheets and installation; actual startup, work, state changes, training, docking and save/load remain pending. No new custom population allocation or event hook is added. See README.md for the precise profile.

## Promotional artwork

User approved clothing, hats, weapons and suits collages, cleaned/accepted the helmet image, and accepted the directly composed tinted race collage. All 17 race representatives wear varied garments with exposed heads. The race composition applies palette values from the installed mod to base head/body sprites; it is not an exact runtime-rendering or fit test.

User approved the revised cover and reports copying it into SWO. It uses existing equipment/portraits, the family's purple/cyan frame, an Executor-class Super Star Destroyer backdrop and the v0.15 compatibility badge. A badge is presentation, not evidence of testing every game build.

The downloaded backdrop's provenance is recorded in the private promotional-art workspace and should be retained for future publication review. No claim of ownership of Star Wars imagery is made. Live media copies are user-managed; do not overwrite them with earlier generated drafts.

## Memory / lifecycle investigation

User-operated controlled tests completed. Collection-level retained Harmony history growth fell from 792 to 196 entries per reload; idle-adjusted private-process growth across ten reloads fell from 686.13 to 378.06 MiB. The measurements do not attribute memory bytes to any single mod. SWO still appeared in remaining contributor counts; residual memory growth and shutdown texture cleanup were not solved.

No texture/resource cleanup fix has been applied. User deferred further cleanup to Phase 11. Keep cleanup changes on hold.

## Pending validation and next work

Continue the remaining Phase 5 pets when requested; the main included droid list is complete, with only Loader on a separate hold. Preserve the explicit HK/IG-100 and duplicate R-series exclusions, job-specific programming, neutral/faction naming and preview-before-installation workflow. Shared civilian-droid arrivals remain planned separately; no new allocations are implied by later droid installation.

[Phase 10](PHASE10-ASSET-REVIEW.md) retains the explicit garment/headwear fit, facing and provisional-view issues, plus current in-game validation tasks. Native-body silhouettes, all poses/body types, eyes, equipment coverage, anatomy/medical behavior, job programming, actual arrival routes, stasis hold/release, save/load and translation fluency require their recorded checks. Static validation and artwork approval do not establish those behaviors. [Phase 11 cleanup](PHASE11-CODE-RESOURCE-CLEANUP.md) remains deferred.

See ROADMAP.md for every phase. Historical README entries and installation/rollback receipts remain snapshots; old versions in them are intentional.

## Historical documentation refresh checks (0.4.75)

- Current manifest ModVersion, project VersionPrefix, lifecycle ConsumerVersion and assembly identity reconciled without a version increase.
- Description remains below 8,000 characters, preserves every roadmap phase including 8B, and uses Steam-style [strike] markup for completed Phases 1–4.
- In the earlier 0.4.75 documentation refresh, manifest fields other than Description were preserved and code, definitions, translations, sprites and DLLs were unchanged. The 0.4.76 addition is described separately above.


## Publication and mirror policy

The latest user-confirmed Workshop publication is SWO 0.4.75; its GitHub snapshot was merged through PR 115. Installed additions after that snapshot, through current 0.4.97, await the user's next Workshop update. No publication or GitHub mirror is claimed by this documentation pass. Further mirrors occur only after a Workshop update, no more than once every seven days; no recurring automation is configured. Historical prepublication wording elsewhere describes earlier snapshots.

