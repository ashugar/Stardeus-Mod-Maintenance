# Star Wars Overhaul — current status

Release **0.6.10** · 26 December 2026

## 0.6.10 — NPC factions and dual-version support

Phase 6B.1.C7 closed on 26 December 2026 with player acceptance of dual-version compatibility. Seven NPC factions use new names and insignias. Five have faction-specific organic populations for eligible hostile encounters. See the [roadmap](ROADMAP.md) for the mappings and [README](README.md) for dependencies and controls.

The 0.15 and 1.0 libraries share a save format. On 1.0 the mod uses danger thresholds, current research aliases and native inline icons. Existing droid manufacturing exemptions still require a prior grant. Economy values and research costs are unchanged.

### Validation scope

- The development candidate ran on 1.0.0-rc18.3291 with save and reload, and on 0.15.28.3278 in a shorter existing-colony session. Both selected the matching library and registered the five population profiles.
- These sessions predate the 0.6.10 release rebuild. Registration alone cannot confirm every encounter distribution. A qualifying legacy manufacturing grant and full coverage of rare encounters remain unverified.
- Phase 9 droid chamber presentation and tutorial changes, Phase 10 artwork review and Phase 11 resource cleanup remain future work.

## 0.6.9 — Player factions and droid research

The release includes changes through Phase 6A.9.5.1. Starting profiles control crew setup, workers, civilian arrivals, structures, research, equipment and manufacturing. The Separatist start uses droids in place of biological sleepers. NPC faction conversion was still in planning at that milestone.

Enable [Auto Utilities Mod Framework](https://steamcommunity.com/sharedfiles/filedetails/?id=3776751765) 1.5.0 or later, [Scrollable Research Cards](https://steamcommunity.com/sharedfiles/filedetails/?id=3847106222) and [Construction Sections](https://steamcommunity.com/sharedfiles/filedetails/?id=3860792697). Construction Sections 1.5.0 introduced schema 8. Use 1.5.1 or later for the stacked tab fix.

### Evidence and remaining checks

- Development builds passed controlled checks for worker restoration, 64 simulated profile roundtrips, 20 cloning recipes, 397 equipment entries across eight profiles and droid manufacturing entitlements.
- Gameplay covered the five Tier 3 droid research purchases, Protocol and 2-1B manufacturing and assembly, and Auto Factory availability. The original research entitlement was correctly absent in a colony without that research.
- Construction Sections 1.5.1 registered seven tabs, 41 sections and 1,075 assignments in the reviewed session. Gameplay confirmed stacked icons. User preferences and available space can change the layout.
- Still to verify in play are a qualifying legacy droid save, advanced combat research, queued production across reloads, repeated colony switches, fresh and legacy Separatist progression, trader transactions and sustained performance. The development observations predate the 0.6.9 release rebuild.

Earlier entries record the scope and validation status of each build at the time.

## 0.5.1 — Performance and compatibility

Species headwear and Rancor integrations reuse strict compatibility checks while the relevant Harmony entries stay unchanged. When a tracked entry changes, SWO checks it again. If the registry cannot be verified, SWO runs fresh checks.

This update also handles late TACC registration, separates equipment eligibility from preference and checks the relevant Expanded Traits, LocalLog and Hotel and Hospitality callbacks individually. The optional mods retain control of their own behavior.

Custom Start and Custom Scenario include starting-faction selection and persistence through Phase 6A.3. Quick Start is unchanged.

## Phase 5 complete

Phase 5 is complete. SWO adds 17 organic families (20 species IDs), 17 droid types and 19 pets. The seven native robot reskins belong to Phase 3.

Phase 6 covers faction mapping. Shared civilian-droid arrivals and reserve candidates remain separate proposals. Revisit pet sizes and roles after the Core pet update. Phase 10 retains individual asset review and Phase 11 cleanup remains deferred.

## Phase 6 compatibility review · 13 December 2026

The five compatibility steps are complete. Earlier release notes below describe the checks used at the time, including identity checks that have since been replaced.

- **Equipment.** SWO checks equipment eligibility separately from IG preference. Expanded Traits and Trait and Clothing Compatibility (TACC) keep their own selection behavior. A late TACC registration is reviewed during setup or load. An unverified selector leaves preference inactive while independently valid eligibility remains available.
- **LocalLog.** SWO accepts the optional combat observer only in its reviewed role. An incompatible observer fails the affected Rancor safety check. LocalLog retains control of logging.
- **Hotel and Hospitality.** Seven optional callbacks cover headwear placement, active drinks, guest targeting, two rescue-truce checks, service stock and bar crafting. SWO checks method behavior, signature, owner, role, priority and ordering. A peer rebuild alone does not require a new approval.
- **Harmony.** Species headwear and Rancor checks share a one-time review of registry locking, publication of fresh entries and readback. Unchanged target entries reuse prior strict checks of code metadata. A changed entry requires revalidation. World and actor state remain live. If registry guarantees cannot be established, both consumers use fresh strict checks. A cache warning alone does not mean a feature is disabled.

### Combined regression results

The 0.5.0 development build passed offline checks for late registration, absent peers, conflicting hooks, recovery, cache invalidation and strict fallback. Eight mixed scenarios exercised eligibility, preference, headwear and the combat observer together using simulated registry entries. These tests do not run guest services or simulate gameplay.

The game log for the 0.5.0 development build confirmed both fast paths armed at startup. After save loading it confirmed headwear binding, Rancor habitat and safety readiness, equipment eligibility and IG preference. The player reported steady performance at 3×. These observations cover the tested save and mod combination only. They do not measure individual cache hits or certify every encounter.

For troubleshooting, check Player.log for “SpeciesHeadwear compatibility fast path armed” and “Rancor hook revision fast path armed”. On a fallback, check subsequent world readiness messages before diagnosing a feature failure. A callback refusal warrants checking the named integration separately.

## Phase 5 release history

## 0.4.122 — Falumpaset

- 19 added pets and 17 added droids. Falumpaset uses native Pig jobs plus Hauling at 75% normal base movement speed and twice the base carrying capacity (20), pet beds, petting, pet trade and Clone Pig research. No equipment or random stasis allocation.
- Eight poses, Sandbox icon, organic anatomy and 30 entries per language across 15 languages.
- Startup, spawning, movement, resting, cloning, pet interactions and save/load await gameplay validation. K-9 and Massiff runtime checks remain pending. GitHub mirroring and Phase 11 cleanup remain on hold.

## 0.4.121 — Puffer Pig

- 18 added pets and 17 added droids. Puffer Pig uses native Pig jobs, pet beds, petting, pet trade and Clone Pig research. No equipment or random stasis allocation.
- Eight poses, Sandbox icon, organic anatomy and 30 entries per language across 15 languages.
- Startup, spawning, movement, resting, cloning, pet interactions and save/load await gameplay validation. K-9 and Massiff runtime checks remain pending. GitHub mirroring and Phase 11 cleanup remain on hold.

## 0.4.120 — Massiff

- 17 added pets and 17 added droids. Massiff uses native Dog jobs, pet beds, petting, pet trade and Clone Dog research. No equipment or random stasis allocation.
- Eight poses, Sandbox icon, organic anatomy and 30 entries per language across 15 languages.
- Startup, spawning, movement, resting, cloning, pet interactions and save/load await gameplay validation. K-9 runtime checks remain pending. GitHub mirroring and Phase 11 cleanup remain on hold.

## 0.4.119 — K-9 robotic Pet

Adds K-9 as the sixteenth Pet addition, using the approved eight-pose mechanical canine artwork fitted alongside Core Dog at native canvas scale. Its native Dog-style Hauling/Melee/Rescue/Social/Task profile uses a small four-legged Robotic/Animal/Pet body, no equipment inventory and no humanoid work specialties.

K-9 has a torso control core and one MiniCell battery. Native Electricity/Maintenance/Temperature needs, charging, Bot Dock use and robotic repair replace biological food, organs and pet-bed sleep. The control unit is MiniCore-derived hardware with basic DumbLabor programming; its replacement recipe retains the native DumbCore manufacturing template. It is assembled under existing robotic research and uses native Pet trade gates, including the nonbiological colony-size condition. Existing Rancor any-Pet consumption rules remain applicable. No new AI hook, dependency, population share, raid selection or faction restriction is added; neutral/default Phase 6 planning metadata only gains K9.

The 71 approved fitting files are retained exactly: 47 JSON, 15 existing-language CSV additions and 9 PNGs. Source/data/art checks and independent fitting review passed, and the user approved installation. The DLL rebuild changes only the release version token from 0.4.118 to 0.4.119; the accepted Rancor validation cache, notices, species cap offsets and H&H compatibility logic are preserved. Prior 0.4.118 active-Rancor FPS and notification validation remains evidence for that prior build, not new K-9 runtime acceptance.

Controlled installation/rollback and build evidence are recorded separately. Fresh definition load, assembly/trade visibility, movement and horizontal/medical presentation, charging/depletion/dock assignment, repair, petting/Fun, absence of unwanted food/sleep actions, part replacement and save/load remain pending. Translations are not native-speaker proofread. GitHub mirroring stays on hold until Workshop publication; Phase 11 cleanup remains deferred.

## Compatibility restoration checklist — Items 1–10 complete

| Item | Completed scope |
| --- | --- |
| 1 | Species-specific cap fitting with H&H 1.0.260, retaining approved offsets and the revision-cache performance fix. |
| 2 | Crafting-order/local-stock compatibility. |
| 3 | Bar-crafting compatibility. |
| 4 | Guest combat-target protection. |
| 5 | Rescue-target protection. |
| 6 | Rescue combat-start protection. |
| 7 | Exact active-drink transfer compatibility rule. |
| 8 | Habitat preparation and composed compatibility wiring. |
| 9 | Release identity synchronized at 0.4.118 across manifest, project, runtime consumer and compiled assembly/file/product versions. |
| 10 | README, current status and roadmap reconciled with installed content and scoped user validation. |

The user confirmed stable foreground FPS through Items 1–8. After the active-Rancor validation repair in 0.4.118, the user restarted Stardeus and reported 150+ FPS at 1× and 99+ FPS at 3× with a Rancor in a correctly equipped enclosure. Pet consumption/removal, its fanfare and the Rancor Log entry are user-confirmed working. This validates that reported scenario; it does not establish every enclosure transition, feeding relationship, H&H guest/rescue interaction, combat/stun case, repeated reload or save/load behavior. Those broader gameplay checks remain pending, together with the existing Phase 10 asset review and Phase 11 cleanup.

The 0.4.118 validated DLL was retained without rebuilding for the earlier documentation closeout. The 0.4.119 K-9 batch above has its own version-only rebuild. GitHub mirroring remains on hold until the user publishes a Workshop update; this release has not been published by the assistant.

## 0.4.118 — Active Rancor validation and consumption notices

The user confirmed stable foreground FPS through isolated compatibility Items 1–8 and successful pet consumption/removal. Once a Rancor was active, FPS fell to about 1 at 3× and 4 at 1× while paused FPS remained 160+. Source review found full Harmony validation repeated before the readiness tick-cache return (60+ GetPatchInfo calls per Ready invocation), plus repeated guest metadata reads. This identifies avoidable work, not a measured attribution of all slowdown.

This release reuses strict Rancor hook validation and guest patch metadata only while exact reviewed Harmony target revisions remain unchanged. Same-tick changes revalidate; races/errors refuse, and unavailable private capability falls back to strict checks. Current world/actors, housing, combat-pattern flags and actual H&H policy decisions remain live. The accepted species cap fast path is unchanged, H&H stays optional, and Items 1–8 remain included.

Successful native pet elimination now records the named pet in the Rancor Log and sends a native fanfare. Failed elimination emits neither notice; reporting errors cannot change successful removal. No corpse/byproduct behavior changes. New text is provided in all 15 existing languages.

Build and 342 focused diagnostic checks passed; controlled installation and independent complete file/rollback parity were verified. The user confirmed a fresh 0.4.118 restart, stable active-Rancor FPS and successful consumption notices. Broader gameplay and save/load validation remain pending. GitHub mirroring remains on hold until Workshop publication; Phase 11 cleanup remains deferred.


## Installed content

- Phases 1–4 complete for the approved scope: native equipment/structure reskins, seven native robotic Being reskins, additional equipment and five additional faction structural sets.
- Phase 5 is complete. SWO adds 17 organic families (20 species IDs), 17 droid types and 19 pets. The seven native robot reskins belong to Phase 3.
- Pets include Porg, Tooka/Loth-cat, Voorpak, Convor, Kowakian Monkey-Lizard, Charhound, Vulptex, Kaadu, Eopie, Bantha, Tauntaun, Blurrg, Varactyl, Nexu, Rancor, K-9, Massiff, Puffer Pig and Falumpaset.
- Catalogued promotional selections: 76 Clothing-slot, 32 Hat-slot, 83 Helmet-slot, 121 Weapon-slot, 84 Suit-slot items, including reskinned Core counterparts. Names such as “helmet” do not override the native equipment-slot classification.
- Added race families: Wookiee, Ewok, Jawa, Gungan, Kaminoan, Twi'lek, Lasat, Geonosian, Umbaran, Trandoshan, Pau'an, Kel Dor, Zabrak, Pantoran, Kyuzo, Chiss and Bothan. Variants and candidate exclusions remain in the Phase 5 checklist.
- Neutral/default affiliation groundwork is planning metadata; full faction restrictions and raid equipment segregation remain Phases 6–7.
- Population selection and tutorial stasis safety installed in 0.4.73/0.4.74; AUMF 1.5.0 build-menu/headwear lifecycle integration installed in 0.4.75. Requires AUMF 1.5.0. Do not confuse these separate feature scopes.
- See the dependency list above for the current release.

## Historical validation boundaries

The 0.4.97 installation copied 70 selected files: 23 replacements with verified rollback copies and 47 additions. Complete installed-file parity passed; all 12,460 unselected files were preserved. Source changes in the release build were version-only. This is installation evidence, not a game-startup, gameplay or save-safety guarantee.

User-confirmed Droideka acceptance covers visible rolling on completed floors and the final animation pace (six times the original phase rate). Firing, docking/repair and save/load still need their separate checks. Release-specific testing statements below retain their historical state.

## Earlier compatibility and release notes

At 0.4.119, the approved Rancor content and active-map/direct-participant guards are retained in 0.4.119, with reviewed H&H compatibility, revision-based hook validation and success-only consumption notices. Installation, rollback and the user-confirmed FPS/notification scenario are recorded separately. The main pet candidate list is covered, while Phase 5 remains in progress for the shared civilian-droid pool, research reserves and pending validation. Historical entries below retain their exact earlier wording.

## 0.4.116 — Rancor activity applicability

Rancor activity checks use the native component index for the entire active map, including open space, and reject unrelated actors, targets and food deliveries before costly compatibility or habitat validation. Relevant encounters retain fresh safety and GuestDeck checks; first introduction and already-admitted transaction cleanup remain separate. No native social/needs behavior is replaced.

The 0.4.115 user test reported about 165 FPS paused, about 45 FPS at 3x initially, and later spikes to 10–15 FPS. This repair requires fresh startup, comparable FPS, Rancor gameplay and save/load checks; controlled validation is not evidence that those spikes are resolved. Texture cleanup remains deferred to Phase 11, and GitHub mirroring remains held until Workshop publication.

## 0.4.115 — No-Rancor encounter fast path

The 0.4.114 startup markers confirmed integration activation, but user testing then reported roughly70FPS falling to10–15FPS at3x before any Rancor was introduced. Source and installed Harmony inspection identified avoidable global work: ordinary combat callbacks repeatedly entered Rancor validation, including metadata deserialization and population traversal.

The encounter accessor now uses Core's exact-world component index to bypass this work when no Rancor habitat components exist, after settling any residual owned encounter state once. No custom registry or periodic polling is introduced. Introduction readiness still works before the first animal exists, and positive-presence compatibility, guest/rescue truce and safety checks remain intact. Admitted conversion-suppression frames survive cleanup until their existing native finalizers unwind; fresh encounter eligibility does not survive cleanup. No asset, definition, fitting, save-schema or balance change.

Build and isolated tests must be recorded against the final artifact; they do not establish recovered FPS. A matched user-started test with the same no-Rancor save, camera, focus and3x speed remains required. Actual Rancor gameplay, GuestDeck interactions and real save/load remain pending. GitHub mirroring stays held; texture/resource cleanup remains Phase11.

## 0.4.114 — Narrow GuestDeck compatibility

Repairs SWO's overly exclusive Rancor introduction checks for the reviewed GuestDeck bar and local-stock prefixes, and accepts the current reviewed spa appearance callback alongside the earlier supported tuple. Each exception is restricted to exact targets, callback kind, owner, signature, assembly identity, binary hash, module identity, token and ordering. Unknown or changed integrations still require review; no automatic fingerprint refresh or global guard bypass is added.

The same review identified GuestDeck target and combat-start protections shared with Rancor safety. Scoped peer checks preserve those protections before encounter preparation and direct pet consumption, including current-world validation and refusal on unavailable or changed policy. GuestDeck remains unmodified; its bar decisions, stock binding, guest/rescue truce, clothing offsets and hidden-hat behavior retain ownership. Existing species cap adjustments and other SWO features are preserved.

This addresses the 0.4.113 startup refusal, not proof of successful loading of the repaired build. Fresh startup must confirm introduction/habitat hooks and the final world binding before introducing Rancors. GuestDeck/Rancor interactions, cap/spa appearance and real save/load still need user-started validation. Native gameplay and all existing asset-review boundaries remain; texture cleanup stays Phase 11. GitHub mirroring remains held until user Workshop publication.

## 0.4.113 — Rancor confined companion

Adds eight approved fitted Rancor views and an icon, thirty-slot Pig-derived anatomy and thirteen own part families. Two legs preserve the native .55 healthy movement budget; arms do not add locomotion. Bite and hand melee, tougher physical skin and native biological stun handling are retained. Artwork and anatomy callouts use provisional Core Pig scale/offsets pending the Core Pet Update review. Fifteen locales append 33 keys each while preserving all prior bytes; native-language proofreading remains pending.

The assigned native bed determines an enclosed room of any shape containing at least 64 tiles and a reachable compatible pet food bowl. Self-directed movement and attacks remain in the enclosure; invalid housing warns and waits near the last valid bed, with a spawn fallback before first housing. External carrying/storage/expeditions stay native. Active suitable-food delivery to any compatible bowl in that room protects the worker; only positive accepted transfer earns friendship. Friendship is not permanent immunity. Other pets are consumed by native elimination at reachable close contact without a new corpse, organs or materials from that transaction; existing unrelated drops remain untouched.

Custom registered native combat supports peaceful and active-combat encounters while preserving factions, native scheduling, real manual orders, retaliation and bounded retry behavior. Reviewed Droideka shared hooks and the exact current LocalLog observer are allowed narrowly. No broad foreign-owner exemption or other-mod change. Native training/jobs, needs, trade/cloning and pet discovery remain, with no equipment or new arrival rates.

Fitted artwork and controlled rollback installation are user approved. Source review, build, selected binary/API and bounded automated checks passed on the approved candidate; this release rebuild changes only version tokens in code/project. Actual Harmony emission and owners, room/bed/bowl transitions, delivery/aggression/clean predation, native stun, medical presentation and real save/load remain pending. Missing behavior/bootstrap cannot guarantee confinement: verify fresh startup readiness before introducing Rancors. File rollback does not migrate saves containing new species or part identities. GitHub mirroring remains held until user Workshop publication; texture cleanup stays Phase 11.

Fifteen added pets now cover the main pet candidate list. Phase 5 remains in progress for the deferred shared civilian-droid pool, research reserves and outstanding validation; it is not marked complete automatically.

## 0.4.112 — Nexu companion

Adds eight approved fitted Nexu sprites and preview icon, thirty-slot native Cat-derived anatomy, thirteen own part families, three native name lists and thirty appended keys in each of fifteen locales. Provisional native Cat scale (.7) and offsets remain selected until the Core Pet Update review. Native Melee/Social/Task jobs, Carnivore diet and IdleHide/RideBot/AnimalEat behavior remain intact, alongside native needs, Bite, FreeWill, sounds, trade, cloning, pet discovery and zero stasis weight. Eleven terminal anatomy-preview callout endpoints are adjusted; labels, intermediate routes and anatomy remain native. No new equipment slots, powers or arrival frequency are introduced. Source changes are release-version tokens only; current weapon/headwear and Convor fixes remain intact.

Fourteen added pets are included; Rancor is the remaining main candidate, with Massiff, Puffer Pig and Falumpaset as research reserves. Fitted artwork and controlled installation are user approved. Independent staged checks establish data/art/reference evidence only. Fresh .112 startup, movement/injury, petting, bed/carry/medical fit, native jobs and eating, trade, cloning and save/load remain pending, alongside native-speaker proofreading. Phase 11 cleanup remains deferred. GitHub mirroring stays held until user Workshop publication; this private candidate is unpublished.

## 0.4.111 — Varactyl companion

Adds eight approved fitted Varactyl sprites and preview icon, thirty-slot native Dog-derived anatomy with thirteen own part families, three native name lists and thirty appended keys in each of fifteen locales. Refined L/R overhead cameras and exact H_D-derived resting rotations preserve the approved appearance. Provisional native Dog scale and offsets remain selected; size and function review is deferred until the Core Pet Update. Long-tail frame fitting makes the torso smaller than Dog; adult lore scale is not claimed.

Native Dog needs, Hauling/Melee/Rescue/Social/Task jobs, four .165 locomotor contributors with .66 cap, Bite, carry capacity, FreeWill, sounds, generic food behavior, trade, cloning, pet discovery and zero stasis weight are retained. Body compatibility remains native TargetSpecies; other native biological gates are preserved. Thirty terminal anatomy-preview callout endpoints are fitted, retaining label positions and intermediate routes. No riding, climbing, flight, herbivore-only diet, new event rate or equipment slots. Neutral/default affiliation remains planning metadata. Source changes are release-version tokens only; current weapon/headwear and Convor fixes remain intact.

Thirteen added pets are included; two main candidates remain: Nexu and Rancor, plus Massiff, Puffer Pig and Falumpaset as research reserves. Fitted artwork and controlled installation are user approved. Independent staged data/art/reference checks passed; these do not establish game loading, medical/surgery behavior or save/load. Fresh .111 startup, movement/injury, petting, bed/carry/medical fit, trade, cloning and save/load remain pending, along with native-speaker proofreading. Phase 11 cleanup remains deferred. GitHub mirroring stays held until user Workshop publication; this private candidate is unpublished.

## 0.4.110 — Blurrg companion

Adds the approved eight fitted Blurrg sprites and preview icon, Pig-based companion definitions, three native name lists and 24 appended keys in each of fifteen locales. The true two-leg body has 24 slots and no front shoulder/arm/hand chains. Each Blurrg hind leg contributes .275 nominal movement with .55 source cap, preserving the healthy Pig aggregate; loss of one leg removes half that nominal contribution. Compensated legs are Blurrg-only donors; other custom part families retain native Biological compatibility. Native donor legs retain their own values, with no surgery override or automatic stat repair.

Pig needs, native jobs, FreeWill/Bite, sounds, trade, cloning, pet discovery and zero stasis weight remain as staged. No riding, hauling extension, new event rate or equipment slots. Neutral/default affiliation remains planning metadata. Source changes are release-version tokens only; all current weapon/headwear compatibility fixes are preserved.

Twelve added pets are included; three main candidates remain: Varactyl, Nexu and Rancor, plus Massiff, Puffer Pig and Falumpaset as research reserves. Fitted artwork and controlled installation are user approved. Prior 0.4.109 startup verified the weapon/headwear hook groups; equipment selection, cap/spa appearance and save/load gameplay remain pending. This rebuilt 0.4.110 binary requires fresh startup and Blurrg movement, injury/surgery, petting, bed/carry/medical fit, trade, cloning and save/load checks. Locales await native-speaker proofreading. All pet sizes/functions remain subject to review after an actual Core Pet Update. Phase 11 cleanup remains deferred. GitHub mirroring stays held until user Workshop publication; this private candidate is unpublished.

## 0.4.109 — Scoped weapon and species-headwear compatibility

Restores the guarded SWO weapon integration alongside the exact reviewed Expanded Traits and Trait and Clothing Compatibility prefixes. IG, Imperial Dark Trooper and BX retain their established humanoid-weapon permission; sniper preference remains IG-only. SWO defers when another prefix skipped the native comparison, preserving that mod's chosen result. Native equipment quality, slot rules, player policies and all other species remain unchanged.

Permits the exact reviewed Hotel and Hospitality spa-position postfix alongside SWO's approved eight-species hat adjustments. Hospitality owns Clothing offsets; SWO continues to own only its fitted Hat offset. Existing directional deltas, idempotence, weak ownership and conditional restoration remain unchanged; Hospitality's intentional spa headwear hiding is preserved.

Approval is restricted to reviewed handler identities, binaries and registration metadata on these two targets. Unknown/changed patches still disable the affected group. The shared global compatibility helper and process/world lifecycle remain unchanged; no foreign mod is modified. The existing combined weapon group remains conservative: an unknown comparison patch can still disable both legality and preference, with native illegal-weapon drops possible. Runtime acceptance is pending for this candidate, including fresh startup, equipment selection, caps/spa appearance and save/load.

The prior 0.4.108 clean-session log verified successful startup and removal of the Convor missing-component failure; it does not validate this new binary or Convor gameplay. Asset counts, definitions, translations, dependencies and the Workshop Description remain unchanged. Texture/resource cleanup stays deferred to Phase 11. GitHub mirroring remains held until the user publishes a Workshop update. Installation parity and rollback are recorded separately.

## 0.4.108 — Convor component definition repair

Corrects the Convor Being definition's component reference from `ConvorVisualComp` to Core's registered ID `ConvorVisual`. The compiled class and its SelfInit prototype registration were already present. Core removes the `Comp` suffix when naming a BaseComponent, as also used by SWO's Pit Droid and Droideka definitions. This single data-key mismatch caused the observed 0.4.107 Convor definition error, marked SWO runtime-broken and led to skipped patches and misleading later dependency-resolution messages. AUMF and Scrollable Research Cards had loaded successfully in that captured session.

No presentation, flight, ground fallback, anatomy, assets, population, recipes, translations, dependency or lifecycle behavior is intentionally changed. Existing C#/project edits are release-version tokens only. The ModInfo Description, including its embedded full roadmap, remains unchanged. ROADMAP.md receives this hotfix note; phase scope and content counts are unchanged. Installed content remains eleven added pets and four main pet candidates plus three reserves. Historical release entries are preserved exactly.

This is a native component-ID repair, not proof of fresh startup or Convor movement. After controlled installation, a new user-started process must load SWO without the missing-component error and exercise Convor ground/flight appearance and save/load. IG-weapon and directional cap-fitting guard warnings remain separate findings; deferred shutdown texture/resource cleanup is not changed. GitHub mirroring remains held until user Workshop publication. File parity, backups and completion are recorded by the installation receipt rather than inferred from this prepared release entry.

## 0.4.107 — Tauntaun noncombat cold-adapted hauler

Adds eight fitted whole-pet sprites and an icon using the approved reference-based, face-corrected design. L/R use refined overhead views; D has the overlapping caption removed without shortening the tail. U and all resting poses retain the approved source. Full 256-pixel RGBA frames use native Dog scale/offsets and uniform silhouette fitting. Long-tail fitting makes the torso smaller; physical height relative to Humans and engine/bed/carried/medical fit remain unverified. Review all pet sizes/functions after an actual Core Pet Update; no release timing or future dependency is assumed.

The native Dog-derived anatomy retains all 30 slots: two small forearms, two hindlegs and tail. Forearms provide no locomotion; each hindleg supplies .40 with a .80 source compound limit versus Dog's four .165 sources totaling .66 (about21% greater nominal contribution, not measured travel speed or a universal prosthetic cap). The torso has nonzero Celsius temperature-comfort sources −80/+15, with native state/quality and temperature conditions retained. This is cold adaptation and heat susceptibility, not immunity. Altered torso, forearm, hindleg and jaw parts are species-scoped. Unlisted health, costs, organ functions and native replacement behavior remain unchanged.

Starting jobs are Hauling/Social/Task. Native Pacifist is forced for generated minds, Flee is the default, jaw Bite is removed, gear is unavailable; Carry10, Chew/Vocalize and DumbLabor remain. Noncombat follows the native generated mind/body profile, not an immutable ban after foreign mind/trait/part changes. Generic Pet/start/trade and CloneDog integration, neutral/default planning, stasis0, native needs/petting/beds and Dog sounds are retained. No riding, custom audio, new event rates, functional C#/Harmony or cleanup changes. Fifteen locales append 30 keys each, preserving prior bytes; proofreading remains pending.

Fitting/profile and installation are user approved; this private release is prepared for controlled installation, with the live receipt authoritative for completion. Source/static checks passed (164 native/source/locale, 308 graph/model/pin and387 independent assertions). Existing C#/project changes are exact-byte version replacements only. Fresh startup, actual movement/injury/hauling/combat refusal/temperature exposure, poses/tint/icon, trade/cloning, medical/surgery, save/load and language fluency remain pending. GitHub mirroring stays held until user Workshop publication; latest confirmed publication/mirror remains0.4.97, PR#123.

## 0.4.106 — Bantha native Pig companion

Adds eight fitted whole-pet poses and a dedicated icon. Approved v6 artwork supplies D/U and H_D/H_U/H_R, retaining four north-pointing H_R legs and the approved head orientation. Refined L/R use overhead views; H_L uses a separate soles-visible four-leg resting source. Its paw-like pads are visible in the user-approved fitted preview. Full 256-pixel RGBA frames preserve native Pig scale/offsets through uniform fitting. Apparent size, engine poses and floor/bed/carried/medical fit remain pending.

Native Pig Melee/Social/Task programming, needs, sounds, four-limb anatomy (30 slots), 13 part identities, 11 grow-part recipes and ClonePig research/costs are retained. Equipment remains unavailable. Fifteen locales append 30 keys each while preserving prior bytes. Neutral/default planning and stasis0 follow existing SWO pet policy. Generic Pet/start/trade eligibility is source-supported; stasis-bound wakeup selection and the Cat-specific pet event are not expanded. No riding, hauling role, manufactured-food production, horn attack or functional code change. Revisit pet sizes/functions after the future Core Pet Update arrives; no release date or dependency is assumed.

Fitting and installation are approved; this private release is prepared for controlled installation, with the live receipt authoritative for completion. Static checks passed (164 native/source/locale, 248 graph/integration and 341 independent assertions). Existing C#/project changes are exact-byte version replacements only. Fresh startup, poses/tint/icon, pet needs/tasks/sounds, trade/cloning, medical/surgery and save/load remain pending, as does native-speaker proofreading. GitHub mirroring stays held until user Workshop publication; latest confirmed publication/mirror remains0.4.97, PR#123.

## 0.4.105 — Eopie native Pig companion

Adds the approved eight whole-pet poses and dedicated icon. Refined active side views use the overhead camera and horizontal views lie on their flank. Full 256-pixel RGBA frames retain native Pig scale/offsets; the longer neck occupies more of the frame, so the torso appears smaller. Actual floor, bed, carried and medical-overlay fit remains pending.

Native Pig Melee/Social/Task programming, needs, sounds, four-limb anatomy (30 slots), 13 part identities, 11 grow-part recipes and ClonePig research/costs are retained. Equipment remains unavailable. Fifteen locales append 30 keys each while preserving prior bytes. Neutral/default planning and stasis0 follow existing SWO pet policy. Generic Pet/start/trade selection expands; stasis-bound wakeup selection and the Cat-specific pet event are not expanded. No riding, hauling role, new powers or functional code change.

Fitting and installation are approved; this private release is prepared for controlled installation, with the live receipt authoritative for completion. Static checks passed (164 native/source/locale, 248 graph/integration and 299 independent assertions). Existing C#/project changes are exact-byte version replacements only. Fresh startup, poses/tint/icon, pet needs/tasks, trade/cloning, medical/surgery and save/load remain pending, as does native-speaker proofreading. GitHub mirroring stays held until user Workshop publication; latest confirmed publication/mirror remains0.4.97, PR#123.

## 0.4.104 — Kaadu two-legged native Dog companion

Adds the approved eight whole-pet poses and icon, including corrected overhead D/U and static side-view foot-reference fitting. Native Dog Hauling/Melee/Rescue/Social/Task programming, Carry10, DumbLabor, calls, needs, petting/beds, trade and CloneDog research/costs are retained. Two real Hip→Leg→Foot chains give 23 anatomy slots with no shoulder/arm/hand/tail placeholders. Nine retained part identities and seven native grow-part recipes preserve native global sizes, health/resistance and corresponding costs/time/energy.

Each new Kaadu leg contributes .33 instead of native Dog's four .165 sources, keeping the native .66 cap and StateMul1. TargetSpecies compatibility restricts these adjusted legs to Kaadu, containing the movement change; other retained parts keep native compatibility and incoming replacements retain their own rules/stats. Hip loss disables the descendant leg; foot loss has no direct leg-source movement effect, as in Dog. These are source-reviewed contracts and contribution models, not final engine speed or surgery proof. Reduced anatomy is not equal biomass; no compensatory size, health or cost changes are added. No riding, special power, physical2m guarantee or functional code change.

Twenty-two new keys in each of fifteen locales preserve prior bytes and anatomical fallback rules; proofreading remains pending. Neutral/default planning and stasis0 follow existing SWO added-pet policy. Generic Pet discovery expands without a new dedicated event/raider/civilian rate patch.

Fitting and installation are approved. This private release is prepared for controlled installation; the live receipt records completion and file parity. Source/static checks passed (146 native/source, 227 graph/model and 112 independent assertions). Existing code/project changes are exact-byte version replacements only. Fresh startup, corrected poses/ground/bed/carried fit, medical connectors, actual movement/injury/surgery, compatible replacements/prosthetics, native companion tasks, cloning/trade and save/load remain pending. GitHub mirroring stays held until user Workshop publication; latest confirmed publication/mirror remains0.4.97, PR#123.

## 0.4.103 — Vulptex native Dog companion

Adds eight approved crystal-fox whole-pet poses and a dedicated icon, native Dog Hauling/Melee/Rescue/Social/Task programming, carrying, physical and companion needs, sounds, petting/beds, trade, cloning and eligible random starting-pet selection. Native Dog anatomy, jaw Carry10, brain DumbLabor and injury/movement stats remain native. Eleven compatible Dog grow-part recipes and CloneDog costs/research are preserved. Equipment stays unavailable. The crystalline coat is artwork only: no armor, resistance, resource output, special shader or lore power is added. Reference-source default tint resolves white; engine appearance remains pending.

Thirty lookup keys in each of fifteen locales preserve prior translation bytes. Anatomical descriptions use native descriptions or localized part labels, never species companion prose. Native-speaker proofreading remains pending. Neutral/default affiliation metadata is future groundwork, not Rebel-exclusive ownership. Stasis chance is deliberately zero under SWO's added-pet policy instead of Core Dog0.05; generic Pet discovery expands without a new event/raider/civilian rate edit.

Fitting and installation are approved. This private release is prepared for controlled installation; the live receipt records completion and file parity. Static/source checks passed (164 native/source, 253 graph and 391 independent assertions); they do not establish gameplay. Existing code/project changes are exact-byte version replacements only. Fresh startup, active/rest poses, native pet mechanics, medical connector alignment, trade/cloning/grow-part operations and save/load remain pending. GitHub mirroring remains held until the user publishes the Workshop update; latest confirmed publication/mirror remains0.4.97, PR#123.

## 0.4.102 — Charhound native Dog companion

Adds eight approved whole-pet poses and a dedicated icon, native Dog Hauling/Melee/Rescue/Social/Task programming, physical and companion needs, carrying, petting/beds, trade, cloning and eligible random starting-pet selection. Native Dog sounds, jaw Carry10, brain DumbLabor and injury/movement properties are retained. Eleven Dog grow-part recipe counterparts and CloneDog research/costs stay native. Equipment remains unavailable. No fire breath, heat immunity, custom shader, armor bonus or new gameplay code is added; ember markings are artwork only.

Thirty new lookup keys in each of fifteen locales preserve prior translation bytes. Anatomical description fallback uses localized part labels, never companion prose; native-speaker proofreading remains pending. Neutral/default affiliation metadata is groundwork only. Stasis chance is deliberately zero under SWO's added-pet policy rather than Core Dog0.05; generic Pet discovery expands without a new event/raider/civilian pool or rate edit.

Fitting and installation are approved. This private release is prepared for controlled installation; the live receipt records completion and file parity. Static/source checks passed (164 native/source, 253 graph and 391 independent assertions); they do not establish gameplay. Existing code/project changes are byte-preserving release-version replacements only. Fresh startup, active/rest poses, native pet hauling/rescue/carrying and other mechanics, medical connector alignment, trade/cloning/grow-part operations and save/load remain pending. GitHub mirroring stays held until the user publishes the Workshop update; the latest confirmed publication/mirror remains0.4.97, PR#123.

## 0.4.101 — Kowakian Monkey-Lizard companion pet

Adds eight approved whole-pet poses and a dedicated icon, native Cat companion Melee/Social/Task programming, needs, petting/beds, trade, cloning and eligible random starting-pet selection. Two arm/hand chains, two leg/foot chains and tail retain native Cat functional anatomy; eleven native grow-part recipe counterparts keep native costs. Equipment slots stay empty and no worker profile, special mischief code or population rate edit is added. Direct stasis weight remains zero; generic pet discovery expands naturally.

Thirty lookup keys per locale across fifteen locales preserve prior translation bytes. Missing native anatomical descriptions now fall back to localized anatomical labels rather than species companion prose; the reviewed correction covers 108 descriptions in twelve locales. Cat-specific calls are silent and generic flesh impacts remain. Native-speaker proofreading remains pending.

The user approved fitting and installation with rollback. This release is privately prepared for controlled installation; installation/parity evidence is recorded separately. Data/static checks passed (130 native-copy, 253 graph and 107 independent-authored validation checks), with an independent final manifest/translation review. No new gameplay code is added; the existing DLL is rebuilt only to synchronize release metadata. Fresh startup, eight-pose rendering, native pet mechanics, medical connector alignment, trade/cloning, body-part operations and save/load remain pending. GitHub mirroring is held until the user publishes the Workshop update. The latest user-confirmed publication/mirror remains 0.4.97, PR #123.

## 0.4.100 — Convor native-flight companion pet

Adds approved Convor ground/rest and flight artwork, native companion needs, petting/beds, cloning/trade and starting-pet eligibility. Native flight remains available while able; legs-only ground fallback has one-quarter healthy movement budget before native modifiers. Partial wing damage follows Core ability aggregation. No equipment or worker jobs are added.

ConvorVisualComp and ConvorMotionSample provide presentation only, with no new Harmony hooks or Droideka edits. Native two-phase distance animation owns wing cadence. Sampled takeoff discovery may wait until the next tick; a silent still-moving stall may retain wings until the second tick without displacement. Pause/stalls provide no hard wall-time guarantee. Native save-root normalization is source/policy reviewed; actual save/load remains pending.

653 data assertions and 133 actual-source policy assertions passed in staged preparation, separate from gameplay. Fresh startup/atlas loading, animation/scale, injuries and ground fallback, blocked/teleport/carry/rest states, previews/surgery, lifecycle/world reload, save/load and locale fluency remain pending. Fitting and installation are user approved with rollback; this package is privately prepared and not yet installed. Prior 0.4.99 is installed, unpublished. Published 0.4.97 was mirrored through PR #123; 0.4.98/0.4.99/0.4.100 remain under the GitHub hold until Workshop publication.

## 0.4.99 — Voorpak six-legged companion pet

Adds the approved Voorpak appearance: eight transparent 256-pixel poses and a dedicated Sandbox icon. Six real whole-leg slots (Leg_L1/L2/L3 and Leg_R1/R2/R3) attach through native fallback to Body, without Hip, Shoulder, Arm, Hand, Foot or Tail slots. Each leg includes its visible bird-like foot. Six movement contributions retain the healthy 0.88 cap and normalized aggregate limb hit weight; injury thresholds, surgery units and hit distribution differ from Cat. This is not exact Cat injury or combat equivalence. Native medical-card layout still needs in-game review.

Native Cat Melee/Social/Task jobs and curves, biological Animal/Pet needs, petting and beds are retained. Jaw Bite is the only supplied attack; generic AnimalEat, empty equipment slots and no worker profile are used. No Scratch multiplication, Carnivore, IdleHide, RideBot or special powers are added. Attack/pain vocal lists are intentionally empty; generic impact sounds remain. Five part-growing recipes preserve their native peer costs, and whole-pet cloning preserves CloneCat costs and research. Body/Head recipes are not invented where Core has no peer.

Native Cat trade values are retained. Voorpak joins native random starting-pet eligibility; direct stasis weight remains zero and dedicated species-request events remain deferred. Neutral/default affiliation is Phase 6 planning metadata. Eighteen new populated lookup keys in each of fifteen locales preserve prior translation bytes; three ordinary Cat name pools are namespaced for Voorpak. Native-speaker fluency remains pending.

Source/data/art and independent staged reviews passed (258 final native-data assertions). The user approved fitting and installation with rollback. Fresh startup, atlas/icon loading, eight poses, medical UI, six-leg injury/removal/replacement and movement, feeding/needs/petting/beds, trade/cloning and save/load remain pending. Installation/parity evidence is separate. Version-only lifecycle handshake metadata is rebuilt; no gameplay C# is added. The user-published 0.4.97 snapshot was mirrored through PR #123; 0.4.98 and 0.4.99 await Workshop publication, and GitHub mirroring remains on hold.

## 0.4.98 — Tooka / Loth-cat companion pet

Adds the approved single Tooka / Loth-cat whole-creature appearance as a separate neutral companion pet. Eight transparent 256-pixel poses and a dedicated Sandbox icon preserve the approved cream/spotted fur, fuller tail, long ears, flat muzzle, bird-like feet and corrected horizontal head directions. Native Cat scale, offsets and functional anatomy remain intact; the approved lateral projections differ from Core's shallower overhead presentation.

Native Cat Melee/Social/Task, needs, petting, beds, IdleHide, RideBot, AnimalEat, Carnivore and Cat sounds are retained. No equipment or worker profile is added. Trade uses native Cat Pet stock settings and cloning reuses native CloneCat costs and research. Core's random starting-pet pool includes the new species; direct stasis weight remains zero and dedicated species-request events are not added. Thirteen species-targeted Cat body-part counterparts retain native mechanics, with front/rear foot labels reflecting the artwork. Neutral/default affiliation remains planning metadata.

Thirty lookup rows in each of fifteen locales preserve prior translation bytes, and three native Cat name pools are retained under the new species namespace. Source/data/art and independent reviews passed; the user approved fitting and installation. Fresh startup/atlas loading, movement/horizontal states, needs/interactions, anatomy display, cloning/trade and save/load remain pending, as does localization fluency. Installation/parity/rollback evidence is separate. GitHub mirroring remains on hold until the user publishes the next Workshop update.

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

The unpublished 0.5.2 candidate was renumbered to 0.6.9 to reflect Phase 6A.9. Gameplay and save formats are unchanged by this correction. The maintainer requested a GitHub mirror of 0.6.9 before Workshop publication. Workshop publication is pending. The usual publication trigger and seven-day minimum interval apply to future mirrors.
