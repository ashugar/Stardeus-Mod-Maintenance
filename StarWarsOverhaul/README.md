# Star Wars Overhaul

Release **0.6.10** · 26 December 2026

## Stardeus 0.15 and 1.0

One Workshop subscription covers both branches. Stardeus selects the matching library and configuration. Keep a separate save for each branch and back up a colony before migrating it. Loading a newer save in an older game is unsupported.

## NPC factions

Seven existing factions now have Star Wars names, descriptions and insignias. Hover over a small faction icon in the Codex or Diplomacy to enlarge it. The 0.15 Galaxy Map also supports ship badge previews. The 1.0 map uses its native faction text.

The Rebel Alliance, Trade Federation, Galactic Republic, Hutt Cartel and Salvager's Guild draw from different organic species pools in ordinary raids, hostile crew remnants and hostile derelict survivor encounters. Individual groups vary. The player's starting faction does not set the enemy population. Friendly rescues, gifts and scripted species choices retain their existing rules.

## Starting factions and construction

Choose a faction in Custom Start or a Custom Scenario. Your choice applies to that colony and shapes crew, stasis, civilian arrivals, available structures, equipment and production. Choose **None** for unrestricted faction access. Quick Start skips faction selection. Existing saves without a starting faction use None.

Open Construction to find **Shipyard**, **Engineering**, **Command Deck**, **Crew Deck**, **Tactical**, **Foundry** and **Medbay**. Expand the available styles in Shipyard to compare floors, walls, doors and hulls. Under **Edit → Edit layout → Tabs**, Automatic follows the requested stacked layout when space allows. Compact places icons beside the text.

## Droid research and manufacturing

Six research cards group Construction, Medical, Transport, Support, Battle and Advanced Battle Droids. The Protocol Droid and 2-1B Medical Droid now have manufacturing recipes. Older colonies that completed the original R-Series research retain manufacturing access to previously unlocked models. The two new recipes require their respective research.

## Required mods

Enable [Auto Utilities Mod Framework](https://steamcommunity.com/sharedfiles/filedetails/?id=3776751765) 1.5.0 or later, [Scrollable Research Cards](https://steamcommunity.com/sharedfiles/filedetails/?id=3847106222) and [Construction Sections](https://steamcommunity.com/sharedfiles/filedetails/?id=3860792697). Construction Sections 1.5.0 introduced schema 8. Use 1.5.1 or later for the stacked tab fix.

See the [roadmap](ROADMAP.md) for planned faction equipment and encounter work. See [validation and compatibility](CURRENT-STATUS.md) for outstanding checks.

## Changelog

### 0.6.10 — NPC factions and dual-version support · 26 December 2026

- **NPC factions.** Seven existing factions gained Star Wars names, descriptions, flags and insignias. Their internal IDs and existing save references stayed intact.
- **Faction previews.** Hovering over a small faction icon in the Codex or Diplomacy now shows an enlarged insignia. Inline icons also changed. The 0.15 Galaxy Map retains ship badge previews, while 1.0 uses its native faction text.
- **Hostile crews.** The Rebel Alliance, Trade Federation, Galactic Republic, Hutt Cartel and Salvager's Guild gained distinct organic species pools for ordinary raids, hostile crew remnants and hostile derelict survivors. Friendly rescues, gifts and forced species choices kept their existing rules.
- **Branch support.** A single package now serves Stardeus 0.15 and 1.0. The 1.0 update adapted trader and loot thresholds, droid research migration and Rancor combat alerts. It preserved the existing balance values and previously earned manufacturing access.

### 0.6.9 — Player factions and droid research · 23 December 2026

Version 0.5.1 introduced faction selection and saved the choice with each colony. Version 0.6.9 put that choice into effect across crew generation, construction, equipment and production. The development candidate numbered 0.5.2 became 0.6.9 before publication to reflect the completion of Phase 6A.9.

#### Crew, stasis and recruitment · 6A.4–6A.5

- Initial Crew and stasis previews, individual rerolls and group rerolls began using the selected faction's species pool. Starting crew generation also accounts for job coverage.
- Civilian recruits, sleepers and other non-hostile arrivals began following the colony's population profile. The Salvager's Guild reserves 10% of its organic family selection for families outside its main roster.
- **None** keeps unrestricted faction access. Colonies without a saved faction default to None. Quick Start still skips the selector.

#### Construction, equipment and production · 6A.6–6A.7

Faction choice determines which themed building sets appear alongside shared construction options.

| Starting faction | Available themed sets |
|---|---|
| Rebel Alliance | Imperial, Gungan, Naboo |
| Trade Federation | Imperial |
| Galactic Republic | Imperial, Sith Order, Kaminoan |
| Hutt Cartel | Geonosian |
| Salvager's Guild | Geonosian |
| Imperial Remnant | Imperial |
| Separatist Droid Army | Imperial, Sith Order |
| None | All six sets |

Equipment access now follows faction and species rules across research, crafting and trader purchases. Shared equipment remains available where permitted. Trader offers are filtered for the buyer without changing the trader's inventory.

#### Separatist Droid Army · 6A.8

- Each biological sleeper slot receives a dormant droid. The starting worker allocation uses one robot and one drone.
- Equipment is limited to weapons. Pets, including K-9, are excluded.
- Droid colonies skip the introductory bed and food production lessons. The Stasis Array still uses the standard atmosphere tutorial.

#### Progression and manufacturing · 6A.9–6A.9.4

- Updated starting worker restoration, biological cloning recipes and equipment availability across faction profiles.
- Split droid manufacturing into six research cards. The five Tier 3 cards follow Improved Robotic Parts. Advanced Battle Droids requires both Battle Droids and Advanced Robotic Parts.

| Research card | Tier | Manufacturing unlocks |
|---|---|---|
| Construction | 3 | R-Series, ASP, Pit Droid, K-9 |
| Medical | 3 | 2-1B, GH-7, FX-7 |
| Transport | 3 | AP-5, KX, GNK |
| Support | 3 | BD-series, WDD Adminmech, Protocol Droid |
| Battle | 3 | B1, B2, Droideka |
| Advanced Battle | 4 | BX Commando, IG-series, Imperial Dark Trooper |

**Existing colonies.** Qualifying saves that completed the original R-Series research retained manufacturing access to the 13 models moved to other cards. Research tooltips explain this access. The migration grants no research credit. The two new recipes still require Medical for the 2-1B and Support for the Protocol Droid.

#### Construction menu · 6A.9.5–6A.9.5.1

Added seven themed tabs with custom icons, faction banners, colors and collapsible sections. Shipyard groups faction-specific hulls, floors, walls and doors. Construction Sections 1.5.1 or later supports the stacked icon layout. Compact mode keeps icons beside the labels.

Earlier entries record the scope and validation status of each build at the time.

## 0.5.1 — Performance and compatibility

Species headwear and Rancor integrations reuse strict compatibility checks while the relevant Harmony entries stay unchanged. When a tracked entry changes, SWO checks it again. If the registry cannot be verified, SWO runs fresh checks.

This update also handles late TACC registration, separates equipment eligibility from preference and checks the relevant Expanded Traits, LocalLog and Hotel and Hospitality callbacks individually. The optional mods retain control of their own behavior.

Custom Start and Custom Scenario include starting-faction selection and persistence through Phase 6A.3. Quick Start is unchanged.

## Phase 5 complete

Phase 5 is complete. SWO adds 17 organic families (20 species IDs), 17 droid types and 19 pets. The seven native robot reskins belong to Phase 3.

Phase 6 covers faction mapping. Shared civilian-droid arrivals and reserve candidates remain separate proposals. Revisit pet sizes and roles after the Core pet update. Phase 10 retains individual asset review and Phase 11 cleanup remains deferred.

## Optional mod compatibility · 13 December 2026

Equipment eligibility, IG preference, species headwear and Rancor safety have separate checks. Expanded Traits, TACC, LocalLog and Hotel and Hospitality remain optional. SWO checks the behavior and ordering of the callbacks it relies on. A late TACC registration can temporarily leave IG preference inactive while equipment eligibility remains available.

If Harmony registry caching is unavailable, SWO repeats strict checks. Check the subsequent readiness messages in Player.log to see which integrations are active. See [current status](CURRENT-STATUS.md) for the combined regression results. Older release notes describe earlier compatibility rules.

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


A Star Wars overhaul for Stardeus: equipment, faction-style structures, robotic designs, organic races and a growing collection of droids and pets, built around native mechanics.

## Content and earlier validation

Phases 1–5 are complete for the approved scope. The 19 pets are Porg, Tooka/Loth-cat, Voorpak, Convor, Kowakian Monkey-Lizard, Charhound, Vulptex, Kaadu, Eopie, Bantha, Tauntaun, Blurrg, Varactyl, Nexu, Rancor, K-9, Massiff, Puffer Pig and Falumpaset.

Tooka and Loth-cat share one appearance. HK-series and IG-100 were excluded by choice. Loader remains on hold for possible family overlap. The existing R-series was retained.

Porg's controlled 0.4.97 installation completed with verified file parity and rollback copies. The 0.4.109 startup verified the weapon/headwear hook groups. Porg gameplay and save/load remain pending. The historical 0.4.113 startup refused Rancor initialization and species cap fitting; later startup verified the restored integrations, and the user confirmed the 0.4.118 active-Rancor test described above. The user did confirm visible Droideka rolling and accepted the final six-times-original animation rate; that narrow acceptance does not establish firing, docking or save/load behavior.

See [current status](CURRENT-STATUS.md), the [full roadmap](ROADMAP.md), [Phase 10 asset review](PHASE10-ASSET-REVIEW.md) and [deferred Phase 11 cleanup](PHASE11-CODE-RESOURCE-CLEANUP.md).

The release entries below preserve historical candidate, approval and validation states. They are not current pending-content lists. Older asset-review references to Phase 9 now belong to Phase 10; Phase 9 is building reskins per faction.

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

## 0.4.100 â€” Convor native-flight companion pet

Adds approved Convor ground/rest and flight artwork, native companion needs, petting/beds, cloning/trade and starting-pet eligibility. Native flight remains available while able; legs-only ground fallback has one-quarter healthy movement budget before native modifiers. Partial wing damage follows Core ability aggregation. No equipment or worker jobs are added.

ConvorVisualComp and ConvorMotionSample provide presentation only, with no new Harmony hooks or Droideka edits. Native two-phase distance animation owns wing cadence. Sampled takeoff discovery may wait until the next tick; a silent still-moving stall may retain wings until the second tick without displacement. Pause/stalls provide no hard wall-time guarantee. Native save-root normalization is source/policy reviewed; actual save/load remains pending.

653 data assertions and 133 actual-source policy assertions passed in staged preparation, separate from gameplay. Fresh startup/atlas loading, animation/scale, injuries and ground fallback, blocked/teleport/carry/rest states, previews/surgery, lifecycle/world reload, save/load and locale fluency remain pending. Fitting and installation are user approved with rollback; this package is privately prepared and not yet installed. Prior 0.4.99 is installed, unpublished. Published 0.4.97 was mirrored through PR #123; 0.4.98/0.4.99/0.4.100 remain under the GitHub hold until Workshop publication.

## 0.4.99 â€” Voorpak six-legged companion pet

Adds the approved Voorpak appearance: eight transparent 256-pixel poses and a dedicated Sandbox icon. Six real whole-leg slots (Leg_L1/L2/L3 and Leg_R1/R2/R3) attach through native fallback to Body, without Hip, Shoulder, Arm, Hand, Foot or Tail slots. Each leg includes its visible bird-like foot. Six movement contributions retain the healthy 0.88 cap and normalized aggregate limb hit weight; injury thresholds, surgery units and hit distribution differ from Cat. This is not exact Cat injury or combat equivalence. Native medical-card layout still needs in-game review.

Native Cat Melee/Social/Task jobs and curves, biological Animal/Pet needs, petting and beds are retained. Jaw Bite is the only supplied attack; generic AnimalEat, empty equipment slots and no worker profile are used. No Scratch multiplication, Carnivore, IdleHide, RideBot or special powers are added. Attack/pain vocal lists are intentionally empty; generic impact sounds remain. Five part-growing recipes preserve their native peer costs, and whole-pet cloning preserves CloneCat costs and research. Body/Head recipes are not invented where Core has no peer.

Native Cat trade values are retained. Voorpak joins native random starting-pet eligibility; direct stasis weight remains zero and dedicated species-request events remain deferred. Neutral/default affiliation is Phase 6 planning metadata. Eighteen new populated lookup keys in each of fifteen locales preserve prior translation bytes; three ordinary Cat name pools are namespaced for Voorpak. Native-speaker fluency remains pending.

Source/data/art and independent staged reviews passed (258 final native-data assertions). The user approved fitting and installation with rollback. Fresh startup, atlas/icon loading, eight poses, medical UI, six-leg injury/removal/replacement and movement, feeding/needs/petting/beds, trade/cloning and save/load remain pending. Installation/parity evidence is separate. Version-only lifecycle handshake metadata is rebuilt; no gameplay C# is added. The user-published 0.4.97 snapshot was mirrored through PR #123; 0.4.98 and 0.4.99 await Workshop publication, and GitHub mirroring remains on hold.

## 0.4.98 â€” Tooka / Loth-cat companion pet

Adds the approved single Tooka / Loth-cat whole-creature appearance as a separate neutral companion pet. Eight transparent 256-pixel poses and a dedicated Sandbox icon preserve the approved cream/spotted fur, fuller tail, long ears, flat muzzle, bird-like feet and corrected horizontal head directions. Native Cat scale, offsets and functional anatomy remain intact; the approved lateral projections differ from Core's shallower overhead presentation.

Native Cat Melee/Social/Task, needs, petting, beds, IdleHide, RideBot, AnimalEat, Carnivore and Cat sounds are retained. No equipment or worker profile is added. Trade uses native Cat Pet stock settings and cloning reuses native CloneCat costs and research. Core's random starting-pet pool includes the new species; direct stasis weight remains zero and dedicated species-request events are not added. Thirteen species-targeted Cat body-part counterparts retain native mechanics, with front/rear foot labels reflecting the artwork. Neutral/default affiliation remains planning metadata.

Thirty lookup rows in each of fifteen locales preserve prior translation bytes, and three native Cat name pools are retained under the new species namespace. Source/data/art and independent reviews passed; the user approved fitting and installation. Fresh startup/atlas loading, movement/horizontal states, needs/interactions, anatomy display, cloning/trade and save/load remain pending, as does localization fluency. Installation/parity/rollback evidence is separate. GitHub mirroring remains on hold until the user publishes the next Workshop update.

## 0.4.97 â€” Porg companion pet

Adds the approved Porg whole-creature pet: eight transparent body frames and a dedicated preview icon, fitted at small-to-medium-dog presence with the approved upright and horizontal views. H_D feet remain hidden and H_U looks toward the viewer. Native Dog scale/offset and functional pet body statistics are retained; Porg-labelled parts adapt the native anatomy, including its abstract limb movement contributions and disposal yields. This is not a new bird physiology or flight simulation.

Native Biological/Animal/Pet flags, companion Melee/Social/Task jobs, needs, petting, bed/bowl use, Animal cloning through the existing CloneDog research and native Dog costs, and Pet trader stock are integrated. No equipment or industrial worker profile is granted. Porg enters Core's uniform random starting-pet pool; its direct stasis weight is zero, and existing species-specific personal pet-request quests are unchanged. Attack/pain vocal arrays are intentionally silent; generic impact effects remain. No bird voice recordings are added.

Thirty lookup additions in each of fifteen locales preserve all prior translation bytes; three Porg name-pool files retain ordinary native pet names. Neutral/default affiliation is planning metadata. Approved appearance and fitted comparisons passed source/data/art review; installation was approved by the user. Actual startup, movement/ground contact, petting, eating, beds, anatomy UI, cloning, trade, starting selection and save/load remain pending, as does translation fluency. Installation/rollback evidence is separate. GitHub mirroring remains held until user Workshop publication.

## 0.4.96 â€” BX Commando Droid

Adds the approved grey/copper BX combat droid: four shared heads, tracked/flight/no-mobilizer bodies, native shadows and a dedicated preview icon. Native robot anatomy, needs, stats, assembly/research costs, trade and docking remain. Tracks are the native default; flight artwork follows fitted flight hardware. No Dark Trooper Mini Jet override or special armor bonus is applied.

Shooting and Melee start at 7â€“9 with affinity; Expedition starts at 4â€“6, with native Task support. Other jobs start unavailable under native retraining. The single Weapon slot supports the 121 inspected Core/SWO weapons' physical-fit requirements through the existing guarded shared integration. BX keeps native weapon choice; sniper preference remains IG-only. No additional hook or equipment slot is introduced.

Seven new keys in each of fifteen locales preserve existing rows. Neutral/default planning membership is included; faction restrictions and population/event shares remain unchanged. Fitted artwork and installation approved by user. Build and focused/independent checks passed. Actual startup/registration, equipping/firing/melee, Expedition boarding/return, hardware changes, docking and save/load remain pending, as does translation fluency. GitHub mirroring stays held until user Workshop publication. Installation and rollback evidence are recorded separately.

## 0.4.95 â€” Imperial Dark Trooper

Adds the approved reference-based combat droid with four shared heads, tracked/flight/no-mobilizer body views, native shadows and a dedicated icon. Tracked and no-mobilizer appearances retain visibly destroyed jetpacks; flight packs are intact. Lower armor in the no-mobilizer side views is completed from the approved flight artwork. Native robot anatomy, needs, stats, assembly/research costs, trade and docking remain.

Shooting and Melee start at 7â€“9, Expedition at 4â€“6, with native Task support; other jobs start unavailable under native retraining. One native Weapon slot supports all 121 inspected Core/SWO weapons' physical-fit requirements. Shared weapon integration keeps the existing owner/targets and IG-only sniper preference; Dark Troopers retain native weapon choice. Weapon world bindings refresh on native AfterLoadState for fresh-world identity.

The default mobilizer is Mini Jet, protected by native generation settings without permanently granting Fly. A narrowly scoped fresh-ID-zero activation rule supplies an initial missing/different mobilizer, preserves existing part state and wounds, and refreshes appearance after successful activation. Installed wounded Mini Jets, later damage, player swaps and registered existing entities remain untouched. Pre-registered dormant data, already loaded custom slots and factories bypassing activation are not a universal every-event guarantee. Ownership/framework failure logs a native-default fallback. No periodic repair, new shield or armor bonus is added.

Seven new translation keys in each of fifteen locales preserve existing rows. Neutral/default planning membership is included; faction restrictions and population shares remain separate work. Build and focused/independent checks passed; artwork and installation approved by user. Actual startup/registration, weapons, Expedition boarding/return, normal/damaged spawns, mobilizer transitions, docking, reload/save-load and translation fluency remain pending. GitHub mirroring remains held until user Workshop publication. Installation and rollback evidence are recorded separately.

## 0.4.94 â€” FX-7 Medical Assistant

Adds the approved reference-based FX-7 column chassis: tracked, flight and no-mobilizer views, native shadows and a dedicated preview icon. The corrected D tracks mirror U. Medical and Robotics start at 7â€“9 with affinity, with native Rescue and Task support; no Research, general Hauling or worn equipment. Native space rescue requires Fly and Carry, so the default Tracks configuration must be replaced with flight hardware for that work. Surgical patient transport remains another qualified hauler's job.

One narrowly scoped native incapability hook keeps FX-7-origin minds noncombatant through ordinary native training and part changes. It follows the mind through transfers and retains no world state. Other species/jobs and Droideka hooks are unchanged. If hook ownership or registration cannot be accepted, a warning reports the fallback to initial restrictions; arbitrary external direct attack calls are outside its scope. Native ML can still train an unusable combat skill; no training UI/queue changes are included.

Native robot anatomy, upkeep, docking, assembly costs/research and trade remain. Zero raid weights and neutral/default Phase 6 planning membership are included; civilian arrival rates remain unchanged. Seven translation additions in each of fifteen locales preserve prior rows. Build, focused source-fixture and independent art/data checks passed; fitted previews and installation approved by user. Fresh startup, surgery/robotic work, Rescue, mobilizer changes, training, transfers, docking and save/load remain pending, as does translation fluency. GitHub mirroring stays held until user Workshop publication, at most weekly. Installation and rollback evidence are recorded separately.

## 0.4.93 â€” Double the current Droideka animation rate

At the user's request, doubles the 0.4.92 rolling animation rate from 3x to 6x the original phase rate. Only RollingAnimationRate changes from 3.0 to 6.0. Travel speed, native movement callbacks, world identity, reversal/freeze/wrap handling, combat/grounding/ownership guards, stats and artwork are unchanged. Version surfaces and release notes are synchronized.

The new pace requires user visual acceptance. The prior visible rolling confirmation does not establish firing, docking/repair or save/load validation. GitHub mirroring remains held until user Workshop publication. Selective installation and rollback evidence are recorded separately.

## 0.4.92 â€” Faster Droideka rolling animation

User confirmed that the 0.4.91 rolling mechanics are visible and working. This update multiplies only distance-driven visual phase advance by 3.0. Travel speed, drive stats, paths, collision, damage, programming, stationary firing, world identity and ownership guards are unchanged. All four facings and reversals use the same multiplier; blocked/nonmovement states still do not advance. Approved sprites and native movement callbacks remain unchanged.

The earlier rolling failure is user-confirmed resolved at the visible movement level. Firing, docking/repair and save/load are not thereby validated. The new animation pace still needs user visual acceptance. GitHub mirroring remains held until user Workshop publication; installation and rollback evidence are recorded separately.

## 0.4.91 â€” Droideka world-readiness and rolling callback repair

The 0.4.90 user test confirmed valid identity, loaded assets, completed-floor operational checks and pending movement, but world-hook readiness was false and the native animation callback never ran. Exact Core code initializes systems before a new game's GameId increment, invalidating the earlier captured binding. Native non-animated robot looks also skip Animate during ordinary movement.

This repair binds the Droideka world after the native post-load/new-world signal, verifying the exact current system/state, final identity, complete hook membership and ownership. The binding remains fail-closed during initialization. A strictly checked ordinary-movement callback receives native travel distance after the native position update, independently of IsAnimated. Native motion instructions, animation settings, paths and orders remain unchanged; no broad teleport observer or displacement guess is used. All combat, grounded firing, provider-lifetime, docking and stasis safeguards remain.

Approved sprites and translations are unchanged. Bounded diagnostic records remain for the verification pass. Fresh 0.4.91 startup, the drafted four-direction floor test, stop/deploy, safe firing and save/load still require user verification. Installation and rollback evidence are recorded separately. GitHub mirroring remains held until user Workshop publication.

## 0.4.90 â€” Temporary Droideka rolling diagnostic

The user confirmed the 0.4.89 Sandbox icon repair, but moving Droidekas still remain deployed on completed floors while orienting correctly and leaving native drive trails. Exact native investigation has not proven the remaining failing state. This build adds bounded observations through existing callbacks to identify that condition; it is not a confirmed rolling repair.

Diagnostic records distinguish callback execution, current-body identity, readiness, operational checks, moving-state selection, look ownership and applied frames. World/body limits reserve first-motion information. Observations do not change movement, combat, grounding, docking, storage/stasis, ownership, jobs, saves or artwork. After a fresh user floor-move-and-stop test, inspect Player.log before deciding on a corrective change. GitHub mirroring remains held until user Workshop publication. Deployment and rollback evidence are recorded separately.

## 0.4.89 â€” Droideka icon and rolling repair

Repairs the Sandbox PreviewIcon reference to the existing Icons/Droideka artwork and supplies Core-named alternate body frames (_1 before the facing). Asset readiness follows native loaded texture-quality dimensions and pixels-per-unit, retaining all required state/coarse checks. Animation frames use component-owned copies with native part scale; shared sprites remain unchanged. Rolling circumference follows the rendered wheel size at the active quality, including Core's integer PPU behavior. Asset failures report one bounded reason instead of silently disabling the state.

The 0.4.88 user test exposed the missing icon and deployed sliding; its log confirms Droideka safety hooks loaded. The repair preserves approved artwork and all combat, grounding, docking, storage/stasis and ownership guards. No jobs, damage, speed, armor, population shares, save format or other beings change. Fresh 0.4.89 startup, folding/rolling, firing, docking and save/load require user verification. Installation/rollback evidence is recorded separately; GitHub remains held until user Workshop publication.

## 0.4.88 â€” Droideka

Adds the approved deployed tripod and folded rolling chassis, including the revised six-phase overhead Up/Down running surface and unchanged approved Left/Right wheel animation. Six Up/Down phases map into twelve runtime slots without changing movement logic. Ground-only drive uses 1.5 times native Tracks' healthy speed input; native quality/state limits remain. Raw body armor increases ten percent over the selected battle-droid baseline (Sharp/Piercing/Blunt 2.2, Energy 0.55), with no shield, extra hit points or resistance bonus.

Initial Shooting 7â€“9 with affinity and secondary Melee 4â€“6 are the only starting work roles. Personal needs/idle/docking remain native. The visible twin cannons share one aggregate SMG-equivalent attack and native single-muzzle effect. Entry and emission guards require stationary supported ground and stop firing during movement, carrying, docking, repair or discharge. No worn equipment slots. Storage/stasis reconstruction preserves the existing body-owned cannon through explicit ownership release/rebind, without duplicate attacks.

Native robot parts, upkeep, assembly/trade and later learning remain; no population or arrival-share change. Nine translation additions in each of fifteen locales. The private build and focused binary/source/model/data/art checks passed; fresh game startup, movement/fire interruption, docking/repair/discharge, stasis/storage, part/mind changes and save/load remain pending. Visual previews and installation approved by user. Actual copying and rollback evidence are recorded separately. GitHub mirroring stays on hold until user Workshop publication, at most weekly.

## 0.4.87 â€” B2 Super Battle Droid

Adds the approved B2 Super Battle Droid: 17 fitted integrated-body/state/shadow/icon PNGs, dedicated definitions and seven entries in each of 15 locales. Shooting starts at base generation input 7â€“9 with Shooting-only affinity; Melee is secondary at 4â€“6 without affinity. Native Task remains internal/unskilled support. Other 17 jobs, including Hauling, Medical and Research, start incapable. Native later learning, player priorities and part/mind changes remain.

Core Robot body, 13-slot hardware, upkeep, assembly ingredients/time/energy/research and trade remain after identity substitution. Weapon-only equipment and native Equipment need remain. Body-only appearance removes only Head, retains exact native Weapon rendering metadata and uses native Head-to-body preview fallback. No new head atlas, intrinsic wrist cannon, armor/strength bonus, forced loadout or extension of IG weapon-law/sniper logic. Ordinary robot weapon restrictions remain. Zero raids, neutral/default Phase 6 planning append, no population/civilian arrival share changes.

Candidate checks: 137 focused data assertions, 85 independent checks, 17 sprites and final 45-file identity review. User approved previews and installation. All body/track joins reviewed. Unarmed static composites do not prove equipped-weapon placement, hover/jitter or game lighting. Fresh startup, assembly/trade, Shooting/Melee/Task, weapon policies/law, armed rendering, mobilizer states, upkeep, retraining and save/load remain pending, along with translation fluency. GitHub mirroring remains held until user Workshop publication and no more than weekly.

## 0.4.86 â€” B1 Battle Droid

Adds the approved B1 Battle Droid: 21 fitted head/body/state/shadow/icon PNGs, dedicated definitions and seven entries in each of 15 locales. Shooting starts at base generation input 7â€“9 with affinity; Hauling and native Task are unskilled support. Other 17 jobs, including Melee, Medical, Research and Rescue, start incapable. Native later learning, player priorities and part/mind changes remain. Weapon-only inventory and native Equipment need retained; no unrelated social/mood or Research ability additions.

Core Robot hardware, upkeep, assembly ingredients/time/energy/research and trade remain after identity substitution. Core-style Weapon rendering metadata restored before Head. Handgun, SMG and the existing B1 Separatist blaster rifle are legal under native robot rules; humanoid-only weapons retain normal robot-law restrictions. No extension of IG weapon-law exemption or sniper preference, no forced rifle/hard loadout filter and no new hooks. Zero raids, neutral/default Phase 6 planning append, no population or civilian arrival share changes.

Head/neck and torso/mobilizer joins corrected; reviews rebuilt from actual native Looks. Candidate checks: 138 focused data assertions, 57 independent checks, 21 sprites and final 49-file identity review. User approved previews and installation. Unarmed static composites do not prove equipped-weapon placement, hover/jitter or game lighting. Fresh startup, assembly/trade, Shooting/Hauling/Task, weapon policies/law, armed rendering, mobilizer states, upkeep, retraining and save/load remain pending, along with translation fluency. GitHub mirroring remains held until user Workshop publication and no more than weekly.

## 0.4.85 â€” IG-series assassin Droid

Adds the approved IG-series assassin droid: 21 fitted head/body/state/shadow/icon PNGs, dedicated definitions and seven entries in each of 15 locales. Shooting and Melee start at base generation input 7â€“9 with affinities. Hauling and native Task are unskilled support work; Medical, Research, Rescue and unrelated jobs start incapable. Native later learning and part/mind changes remain. The Weapon-only inventory and native Equipment need support weapon use without adding armor slots. Existing locale bytes are preserved; native trait keys use `trait.i_g_programming` and `.about`.

The IG-only weapon system permits native Weapon-slot items otherwise blocked by the humanoid-only robot weapon-law rule, while leaving other species and global weapon scores unchanged. Automatic selection prefers the reviewed native SniperRifle01 plus E17d, Kuruk, Fennec, Bossk, Amban and Tusken rifle peers; the Ewok bow and other weapons remain legal fallback choices. This categorical preference can select a weaker sniper over a stronger non-sniper. Native quality/hysteresis within each class, compatibility, availability and player equipment policies remain authoritative. A one-time manual equip can later be reconsidered if automatic selection stays enabled.

Two exact hooks use one AUMF process-lifetime group with weak per-world binding, membership/conflict guards and cheap IG-only entry checks. Initialization disarms prior bindings before failure; no reload unpatch/repatch churn or new save schema. A conflict/failure restores native weapon rules, which may drop an illegal weapon. Generic item tooltips can still state the broad robot-law restriction. No caregiver, self-destruct or other canon mechanic is added.

Native Robot body/hardware/upkeep, assembly ingredients/time/energy/research and trade are preserved. Head atlas and native tracked/floating/no-mobilizer appearances included; collar anchors corrected without changing native positioning metadata. Zero raids, neutral/default Phase 6 planning append, no population shares or civilian-pool change. User approved revised assassin profile and installation. Candidate checks: 137 focused and 170 independent data assertions, 21 art files, 34 implementer and 45 independent production-source callback assertions with controlled stubs; 61 reviewed candidate files. These are not real Harmony/AUMF or gameplay tests. Fresh startup, automatic/manual/pinned weapon policies, shooting/melee work, restrictions, acquisition/reservations, mobilizers/rendering, recruitment/Asimov transitions, repeated reload and equipped-weapon save/load remain pending, as does translation fluency. GitHub mirroring stays held until user Workshop publication and at most weekly.

## 0.4.84 â€” KX Security Droid

Adds the approved KX Security Droid: 21 fitted head/body/state/shadow/icon PNGs, dedicated definitions and seven entries in each of 15 locales. Native Hauling, Rescue and Task are the only initially capable worker jobs; all are unskilled, without invented skill, carrying or efficiency bonuses. Remaining jobs, including Melee and Shooting, initially incapable. Native later learning, mind transfer and part changes remain. No added security, patrol, slicing, Research or Social mechanics.

Space Rescue requires native Fly and Carry; Tracks supplies ground movement only, while MiniJet provides flight. Native patient transport uses Hauling and the usual reachability, destination and reservation rules. No initial combat programming does not remove native attack hardware such as BodySlam. Native robotic hardware, upkeep, assembly costs/time/energy/research and worker trade are preserved. Empty implant, no worn equipment slots or Equipment need, and no added mental-health/Fun needs. Head atlas and native tracked/floating/no-mobilizer appearances are included. Profile neck anchors were corrected without changing native positioning metadata.

Exact trait keys use `trait.k_x_programming` and `.about`; old translation bytes remain intact. Neutral/default Phase 6 metadata is appended with no population-share, raid or civilian-arrival change. Shared civilian-droid pool remains deferred. Candidate passed 137 focused data checks, 169 independent data checks, 21 sprite checks and 49 frozen hashes. User approved visual previews and installation. Fresh startup, actual Hauling/Task and flight-gated Rescue, assembly/trade, mobilizer/head/body rendering, upkeep, retraining and save/load remain pending, as does translation fluency. No new gameplay code or hooks. GitHub mirroring stays held until user Workshop publication and at most weekly.

## 0.4.83 â€” WDD Adminmech

Adds the approved cream-and-red WDD Adminmech: 17 body/state/shadow/icon PNGs, dedicated native definitions and seven entries in each of 15 locales. Research is the primary skilled specialty (base generation input 7-9 with affinity); Hauling and Task remain unskilled native work. Other worker jobs, including Melee and Shooting, start incapable. Native later training, mind transfer and part changes remain possible. No invented administration, slicing, stock-management, carrying or research-output bonus.

The compact chassis is body-only, using Core's native body-preview fallback and tracked/floating/no-mobilizer appearances. Native Robot hardware, robotic needs, research prerequisite, assembly ingredients/time/energy and worker trade are retained. Empty implant, no worn equipment or Equipment need, and no extra social/Fun needs. Exact trait localization keys use `trait.w_d_d_programming` and `.about`; old locale bytes remain intact. Neutral/default Phase 6 metadata is appended without altering population shares or civilian arrivals. The shared civilian-droid arrival pool remains deferred.

137 focused data checks, independent 56 data checks, 17 final sprite checks and all 45 frozen candidate hashes passed. User approved visual previews and installation; fresh startup, actual Research/Hauling/Task, assembly/trade, mobilizer/rendering, charge/upkeep, save/load and translation fluency remain pending. No new gameplay code or hooks. GitHub mirroring remains held until user Workshop publication and at most weekly.

## 0.4.82 â€” AP-5-style Inventory Droid

Adds the approved inventory droid: 21 fitted head/body/state/shadow/icon PNGs, dedicated definitions and seven additions in all 15 locales. Native Hauling and Task are the only initially capable worker jobs; both are unskilled, with no invented skill, speed or carrying bonus. Other worker jobs including Melee/Shooting start incapable. Native later learning, mind transfer and part changes remain available. No initial Social, Piloting or Research specialty and no new hooks.

Native Robot hardware, carrying/storage rules, upkeep, research prerequisite, assembly ingredients/time/energy and worker trade remain. Empty implant, no worn equipment or Equipment need; no added mental-health/Fun needs. Tracked/floating/no-mobilizer appearances follow native hardware. Exact localization keys use `trait.inventory_programming` and `.about`; existing locale bytes are retained. Neutral/default Phase 6 metadata is appended without changing existing populations or arrivals; shared civilian-droid pool remains deferred.

134 data checks and independent final hash/data/art review passed; user approved preview and installation. Fresh startup, native jobs, assembly/trade, rendering/mobilizers, save/load and translation fluency remain pending. GitHub mirroring stays held until user Workshop publication and at most weekly.

## 0.4.81 â€” BD-series Droid

Adds the approved BD-series research assistant: 21 fitted head/body/state/shadow/icon PNGs, dedicated native-equivalent definitions and seven additions in all 15 locales. Research input curve 7â€“9, Repairs 4â€“6, with Task and native unskilled Hauling support. Other worker jobs, including combat, start incapable; native later retraining, mind transfer and part changes remain. Native scheduling stays in charge. Research explicitly supplies Research as well as Manipulate; Repairs retains Build and SkilledLabor. No Expedition, Medical, Robotics or Social specialty, passive scanning, stims or hacking powers.

Native Robot hardware, upkeep, carrying, research prerequisite, assembly ingredients/time/energy and worker trade are retained. Empty implant, no worn equipment or Equipment need, no added mental-health/Fun needs. Tracked/floating/no-mobilizer appearances follow native hardware. Exact acronym localization keys are `trait.b_d_programming` and `.about`; all previous locale bytes remain preserved.

The candidate passed 135 static data checks, 69 independent data assertions and final 21-sprite review. User approved artwork and installation. Fresh startup, actual Research/Repairs/Task/Hauling work, assembly/trade, mobilizer/rendering, save/load and language fluency remain pending. Expedition crew eligibility and shared civilian-droid arrivals remain deferred; existing population shares stay unchanged. No new code behavior or hooks. GitHub mirroring remains held until user Workshop publication and no more than weekly.
## 0.4.80 â€” GNK Power Droid

Adds the approved GNK Power Droid with 17 fitted PNGs, an integrated body-only chassis, native species/programming, an assembly recipe and seven new keys in all 15 locales. Initial work is native internal Task and unskilled Hauling, without fabricated skill, carrying or output bonuses. Other worker jobs, including combat, start incapable; normal later training, mind transfer and hardware changes remain. No worn equipment slots, Equipment need, extra social/Fun needs or separate head atlas.

Eligible player-directed temporary connections use Core's existing robotic worker role: fixed 5 kW and 1 CPU while attending the target, subject to the native real Ship CPU, one-game-day and cancellation limits. Native batteries supply Recharge, the core supplies SkilledLabor, and carrying hardware remains native. Ordinary energy use continues; this is not proportional battery export or direct bot-to-bot charging. Existing native robots retain their own access to the command. Native assembly ingredients, time, energy, research prerequisites and worker trade are unchanged except the new product identity.

The candidate passed 134 static data checks and independent native/art review. Body-only tracked, floating and no-mobilizer appearances use native mobilizer behavior. Exact native acronym keys are `trait.g_n_k_programming` and `.about`; old locale bytes remain preserved. User approved previews and installation; actual startup, power-command operation/cleanup, hauling, acquisition, rendering, save/load and language fluency remain pending. Shared civilian-droid arrivals remain deferred and population shares unchanged. No new code behavior or Harmony hooks. GitHub mirroring stays on hold until user Workshop publication, no more than weekly.
## 0.4.79 â€” ASP General Purpose Droid

Adds the approved ASP General Purpose Droid with 21 fitted PNGs, native-equivalent species/chassis/programming, an assembly recipe and seven added keys in all 15 locales. Construction base generation input is 7â€“9 with a work affinity. Hauling is enabled as supporting native Unskilled work, without a skill curve or throughput bonus. Initial Construction, Hauling, Task and Rescue are allowed; combat and unrelated jobs start incapable. Native later retraining, mind transfer and hardware changes remain available. No worn equipment slots, artificial carrying/storage bonus or extra social/Fun features.

Native robot hardware, electricity/maintenance/temperature needs, trade and assembly requirements are retained; original Robot ingredients, time and energy are unchanged. Tracked/floating/no-mobilizer artwork follows the native mobilizer. Native ASP trait localization uses the verified acronym-derived keys `trait.a_s_p_programming` and `.about`; all prior locale bytes remain preserved. No new behavioral code or Harmony hooks.

The candidate passed 133 static data checks and independent native/art review. User approved previews and installation. Fresh startup, actual Construction/Hauling, assembly/trade, mobilizer changes, retraining, save/load, scaled visual fit and translation fluency remain pending. Shared civilian-droid arrivals remain deferred; existing population shares are unchanged. GitHub mirroring stays on hold until user Workshop publication, no more than weekly.
## 0.4.78 â€” Pit Droid

Adds the approved Pit Droid with 29 fitted PNGs, separate species/chassis/programming, native assembly recipe and seven added keys in all 15 locales. Repairs and Robotics base generation inputs 7â€“9 (both loved), Social 4â€“6. Initial Medical, Research, Melee/Shooting and unrelated jobs incapable; native later retraining/mind/part changes remain. No worn equipment slots. Conversation hardware plus native MentalHealth and Fun needs support social participation and play; no new sabotage or prank AI is added.

Native tracked/floating/no-mobilizer visuals remain hardware-driven. A species-only native visual component selects folded head/body art for actual dock membership (including charged rest), actual repair-station treatment, or living Discharged state. It restores current hardware appearance and preserves native rest/downed rotation, charge, repair, jobs, reservations and other species. No new Harmony hooks. Core Robot assembly ingredients/time/energy remain unchanged.

The candidate passed 135 data checks and 85 actual-source fixture checks with engine substitutes; native build passed. These are not gameplay tests. User approved fitted previews and installation; fresh startup, actual work/social/play behavior, assembly/trade, dock/repair/discharge/recovery, hardware changes, save/load and translation fluency remain pending. Shared civilian-droid arrivals remain deferred; existing population shares unchanged. GitHub mirroring remains held until user Workshop publication, no more than weekly.

## 0.4.77 â€” GH-7 Analysis Droid

Adds the approved GH-7 tracked/floating specialist with 21 fitted PNGs, separate species/chassis/programming, native assembly recipe and seven added keys in all 15 locales. Medical and Robotics base generation inputs 7â€“9 (both loved), Research 4â€“6. Initial Melee/Shooting and unrelated jobs incapable; native later training/mind/part changes remain. No worn equipment slots. Native robot hardware, needs, docking, trade and mobilizer behavior retained; Core Robot assembly costs/time/energy unchanged. No new Harmony behavior.

The shared civilian-droid arrival pool is deferred. Existing organic and Protocol population shares remain unchanged; GH-7 is not added to random capsule/survivor events, organic stasis or combat raids. User approved fitted previews and installation; fresh startup, actual work, assembly/trade, mobilizer changes, training and save/load remain pending. Translation fluency and runtime asset fit remain unverified. GitHub mirroring stays on hold until user Workshop publication, no more than weekly.

## 0.4.76 â€” 2-1B Medical Droid

Adds the approved 2-1B medical specialist as a neutral/default robotic species with 21 fitted body/head/state/shadow/preview sprites and additions in all 15 locales. Medical base generation curve 7â€“9, Research 4â€“6 and Robotics 5â€“7; native generation adjustments and later learning remain in charge. Research uses the actual Research and Manipulate capabilities. Medical treats biological patients; Robotics treats robotic patients.

Initial programming permits Medical, Research, Robotics, Hauling, Rescue and Task. Other worker jobs, including Melee and Shooting, start incapable. This is initial programming, not a permanent combat safeguard. Native training, mind transfer and part changes remain possible. No worn equipment or weapon slots. Functional native robot parts remain despite the armless/legless artwork; default implant is empty as in Core Robot_Default.

Tracks/MiniTracks use the grounded body; a Fly-granting mobilizer selects the floating body; all mobilizers removed selects the explicit no-mobilizer body. Native head scale and offset are retained. Native Robot protection, energy, maintenance and temperature mechanics remain. No new immunity, special treatment mechanic or job-priority override is added.

Normal Robot research prerequisite and Worker trade settings are retained. Existing population/event policy and Protocol Droid civilian allocation are unchanged. The user approved fitted previews and installation; fresh startup, actual patient/research tasks, mobilizer/docking behavior, training/mind/part changes, localization fluency and save/load remain pending gameplay checks. Phase 10 asset review and Phase 11 cleanup remain deferred.

This release was prepared privately. GitHub remains at the previously published Workshop snapshot until the user publishes an update and authorizes the next permitted mirror; no automatic mirror or Workshop upload occurs.

## Historical release notes

The entries below retain their original versions and evidence boundaries. Older references to Phase 9 asset review now map to Phase 10. Statements that tests were pending describe those release snapshots; consult CURRENT-STATUS.md for later evidence and remaining checks.

## 0.4.75 AUMF lifecycle integration

Requires Auto Utilities Mod Framework 1.5.0. Build-menu sections and species headwear fitting retain process hooks with exact-world cleanup. Population integration and independent stasis tutorial safety retain their existing lifecycle. Assets, fit policy, population policy and tutorial rules are unchanged. Startup, reload and gameplay validation remain pending; no memory or FPS saving is established.

## 0.4.72 - Protocol Droid

Adds the approved gold Protocol Droid with native Social specialty, Hauling support, MentalHealth/Fun and initial noncombat programming. Other worker jobs are initially incapable; native retraining, mind transfer and part changes remain available. No worn equipment slots; carrying and surgical parts remain separate. Native Fly/grounded/all-removed mobilizer selection uses floating, tracked and no-mobilizer body states. Approved head offset is lowered four pixels. No new DLL feature or patch; existing SWO assembly is rebuilt only for release version identity. Fresh generation/registry, UI, social/Fun, charging/hauling, surgery/rendering, save/load and translation fluency remain pending.

## 0.4.71 - Bothan

Adds the approved tawny Bothan appearance, native-peer definitions, compatible anatomy and 15-locale additions. Preserves Core body shapes without drawn limbs. Bothan upright D BaseballCap01 is raised eight pixels; all three Bothan H_D heads and corresponding eye placement are lowered four pixels. Other positions and species remain unchanged. Native mechanics retained. Fresh startup, rendering, medical/surgery, save/load and translation fluency remain pending. No new automatic Phase 10 deferral.

## 0.4.70 - Chiss

Adds the approved Blue Chiss appearance, native-peer definitions and 15 locale additions. All Chiss H_D heads and eyes lowered4px; native BaseballCap01 uprightD up10px retained. Other head/cap positions and native mechanics unchanged. Installation authorized with Stardeus closed and rollback; fresh startup, rendering, medical behavior, save/load and translation fluency remain pending.

## 0.4.69 - Kyuzo

Adds the approved olive Kyuzo appearance, native-peer definitions, compatible anatomy and 15-locale additions. Preserves Core body shapes without drawn limbs and approved head geometry. Kyuzo upright D BaseballCap01 and Embo hat are raised ten pixels only; all other positions and species remain unchanged. Embo outfit collar/coverage fit is deferred to Phase 10. Native mechanics retained. Fresh startup, rendering, medical/surgery, save/load and translation fluency remain pending.

## 0.4.68 - Pantoran

Adds the approved BlueGold Pantoran appearance with 69 fitted body, head, eye and preview sprites, native-peer anatomy and additions in all 15 locales. Native Core body silhouettes, positions and mechanics remain unchanged; no drawn limbs or new racial capabilities. Neutral/default affiliation remains unconsumed Phase 6 planning metadata.

Full RGB body/head art and dedicated native white Skin/Eye multipliers preserve blue skin and gold face markings. Native Head/Body ColorSource remains Skin; no additional color-rendering hook or shared Head-type edit. Approved head geometry is retained, with native eye anchors within 0.097 pixels.

Approved Pantoran native BaseballCap01 shifts: upright D up 4 pixels and H_D down 4 pixels on the 256px canvas. Other Pantoran poses, equipment and species retain prior positions, including existing Zabrak, Kel Dor, Pau'an and Lasat policies.

Riyo Chuchi senatorial robes and ceremonial headpiece fit remain unchanged for Phase 10 review. The headpiece has visible spacing and side-view overlap in the composed previews. Korean anatomy wording and overall translation fluency await native-speaker review. Fresh startup, actual renderer/Harmony/cache execution, appearance editing, medical/surgery behavior, equipment/eyes, gameplay and save/load remain pending.

## 0.4.67 - Zabrak

Adds the approved WarmTan Zabrak appearance with 69 fitted body, head, eye and preview sprites, native-peer anatomy and additions in all 15 locales. Native body shapes and mechanics remain unchanged; no new racial capabilities, horn attacks or drawn limbs are added. Neutral/default affiliation remains unconsumed Phase 6 planning metadata. No additional red/black or Dathomirian variant is introduced.

Head shapes and positions retain the approved concept. Native eye fitting uses shared separation with source-anchor difference below 0.687 pixels and native awake/closed/override handling. The user accepted tan horns from native Skin coloring instead of the ivory concept horns; horn shapes/highlights remain, and no new head-color hook or global Head-type change is made.

Approved Zabrak native BaseballCap01 shifts: upright D up 4 pixels and H_D down 4 pixels on the 256px canvas. All other Zabrak cap poses, equipment and species retain prior positions, including existing Kel Dor, Pau'an and Lasat corrections.

Maul dark tunic and Nightbrother warrior wraps remain deferred to Phase 10 review. Their artwork is unchanged; collar/shoulder coverage and all pose/body-type alignments remain for individual in-game review.

Korean fallback anatomy wording and overall translation fluency await native-speaker review. Fresh startup, actual renderer/Harmony/cache execution, equipment/eyes, gameplay and save/load remain pending.

## 0.4.66 - Kel Dor

Adds the approved OrangeBrown Kel Dor appearance with 69 fitted body, head, eye and preview sprites, native-peer anatomy and additions in all 15 locales. Native body shapes and mechanics remain unchanged; no new racial capabilities or drawn limbs are added. Neutral/default affiliation remains unconsumed Phase 6 planning metadata.

Approved head and eye placement, all variants: H_D down 4 pixels, H_L left 2 pixels and H_R right 2 pixels. Other head poses and all head shapes remain unchanged. Approved Kel Dor native BaseballCap01 shifts: upright D up 4 pixels, H_D down 8 pixels, H_L left 8 pixels and H_R right 8 pixels on the 256px canvas. Pau'an and Lasat policies, other equipment and other species retain their prior behavior.

Bo Keevil pilot suit and Jedi outer robe remain deferred to Phase 10. Specifically, the robe H_U currently shows the back but must show the front; review all body types. Their artwork is unchanged. Head shapes preserve the approved shared template, with documented small per-counterpart envelope differences and the exact user-requested placement shifts. Native eye/source-anchor difference remains below 0.169 pixels.

Korean fallback anatomy wording and general translation fluency await native-speaker review. Fresh startup, actual renderer/Harmony/cache execution, equipment and eye appearance, gameplay and save/load remain pending.

## 0.4.65 - Pau'an

Adds the approved PaleGrey Pau'an appearance with 69 fitted body, head, eye and preview sprites, native-peer anatomy and additions in all 15 locales. Native body shapes and mechanics remain unchanged; no new racial capabilities or drawn limbs are added. Neutral/default affiliation remains unconsumed Phase 6 planning metadata.

Retains the approved D head height and H_D head widening of 3 pixels per side. A scoped renderer policy raises only Pauan + native BaseballCap01 + upright D by 4 pixels on the 256px canvas. Existing Lasat corrections and other species, items and poses retain prior policy. Helmet placement is unchanged.

Tion Medon Administrator Robe and Grand Inquisitor armor need review in Phase 10. Their artwork is unchanged; exposed torso areas and H_D collar separation remain unresolved garment-coverage points. The shared approved head outline extends 1-2 pixels below female side Core counterparts. Separate native eye anchors differ from source anchors by at most 0.822 pixels.

Korean fallback anatomy wording and general translation fluency await native-speaker review. Fresh startup, native renderer/cache execution, equipment/eye appearance, gameplay and save/load remain pending.

## 0.4.64 - Trandoshan

Adds the approved OliveGreen and SandyOchre Trandoshan appearances with 69 fitted body, head, eye and preview sprites, native-peer anatomy and entries in all 15 locales. Core body shapes and behavior remain unchanged. No racial combat, regeneration, job or sensory bonuses are added. Native anatomy remains compatible although no limbs, tail or claws are drawn. Neutral/default affiliation remains unconsumed Phase 6 planning metadata.

The user accepted baseball-cap and combat-helmet fitting and approved installation. Bossk flight-suit garment review is deferred to Phase 10; no garment artwork is changed. The fitted heads adjust source proportions within the Core envelope; angled side views remain. No shared headwear positioning or runtime source changes were added.

Roadmap update: Phase 9 is Reskin Buildings Per Faction with original Core behavior retained. Individual in-game asset verification and refinement moves to Phase 10, including every earlier deferred garment/headwear issue described under its historical Phase 9 numbering below.

Korean fallback anatomy nouns and general translation fluency remain pending native-speaker review. Fresh startup, gameplay equipment/eye behavior and save/load remain pending.

## 0.4.63 - Umbaran

Adds the approved PaleIvory and CoolGrey Umbaran appearances with 69 fitted body, head, eye and preview sprites, native-peer anatomy and entries in all 15 locales. Core behavior remains unchanged: no new racial vision, breathing, combat abilities or bonuses. Neutral/default affiliation remains unconsumed Phase 6 planning metadata.

The approved fitted head adapts forehead/lower-face spacing to Core eye placement; no shared hat or helmet artwork, offsets or species-specific renderer correction were added. Existing runtime source is unchanged.

The Umbaran Pressure Suit needs adjustment during Phase 9. The user identified this as a garment issue, not a racial issue, and approved installation with that work deferred. Pressure-suit artwork is unchanged.

Korean fallback anatomy nouns and general translation fluency remain pending native-speaker review. Startup, gameplay equipment/eye behavior and save/load remain pending.

## 0.4.62 - Geonosians

Adds the approved Geonosian batch: one native-mechanics species with Ochre and RustBrown palettes, 32 native-shaped bodies, 24 heads, 12 eye primitives, one preview icon and additions to all 15 locales. Bodies have no added limbs or wings. No flight, racial bonuses or forced faction is introduced. Neutral/Default affiliation remains unconsumed planning metadata for Phase 6.

The approved angled side-head appearance and more prominent pointed-jaw/collar overlap are retained. Shared headwear art and placement are unchanged; the existing Lasat-only cap correction does not apply to Geonosians. Korean anatomy labels use documented AI-translated fallback nouns; all translation fluency remains pending native-speaker review.

Offline fitting and native-data checks passed; fresh startup, actual garment/headwear fit, native eye states, anatomy/jobs and save/load remain pending gameplay review.

## 0.4.61 - Lasat

Adds the approved lavender and silver-grey Lasat appearances, native-shaped bodies, folded-ear heads, eyes, anatomy and translations. No racial stat bonuses. Neutral/default affiliation is planning metadata for Phase 6.

Lasat wearing Core BaseballCap01 receives the approved horizontal shifts: H_D down 10px, H_L left 20px, H_U up 10px and H_R right 20px on the 256px canvas. The correction affects transient rendering only; upright poses, other species, hats and helmets keep native placement. A separate guarded patch falls back to native rendering with a warning if the inspected method is unavailable or already patched. Patches installed afterward have not been certified compatible.

Startup, actual equipment fitting and save/load remain pending in-game review. Upright cap eye obstruction and general clothing/headwear compatibility remain Phase 9 review items.

# v0.4.60 - Twi'lek species

Adds Twi'leks as one additional native-mechanics species with blue, green and rose skin, compact paired-lekku heads, fitted body and eye art, compatible anatomy and anatomy labels in all 15 locales. Free Ryloth vest and Hera pilot coveralls do not fit properly in the preview and are listed for Phase 9 review; their artwork remains unchanged. Native faction assignment and existing ownership are preserved. Both preview outfits require Phase 9 fit adjustments. No garment changes are applied by this release. Startup, rendering, eyes, equipment, medical behavior and save/load require in-game validation.

# v0.4.59 - Kaminoan appearances

Adds Kaminoan Pearl and Blue-grey appearances with native-shaped body, head and eye sprites, compatible anatomy and entries in all 15 locales. Adjustments to the Nala Se clinical garment, Taun We administrative gown and Lama Su formal robe are deferred to Phase 9. No garment artwork or approved head placement is changed by this installation. Fresh startup, rendering, medical behavior and save/load remain pending.

# v0.4.58 - Gungan appearance variants

Adds tan long-eared and olive broad-faced Gungan appearance variants with Core-shaped bodies, native-equivalent anatomy and mechanics, and entries in all 15 locales. Gungan battle-cap fit remains deferred to Phase 9; shared cap artwork is unchanged. 
User approved installation with the battle-cap issue deferred to Phase 9. A possible later correction is a Gungan-specific downward head-position adjustment to account for its different head outline; this is not applied in this release. Native stats, faction assignment, existing headwear and saved-state ownership remain unchanged. Fresh startup, rendering, equipment and save/load validation remain pending.

# v0.4.57 - Jawa appearance variants

Adds Tatooine and Offworld Jawa appearance variants with native-shaped bodies, separate heads and eyes, compatible native anatomy and names in all 15 locales. Opens the dark face recesses of both Jawa cowls so wearer faces and Jawa eyes remain visible while preserving the cloth.  Native mechanics and faction assignment remain unchanged. Jawa variants share a Phase 6 planning family. Startup, eye conditions, equipment fit and save/load require in-game validation.

# v0.4.56 - Ewok species

Adds Ewoks as one additional native-mechanics species with cinnamon, tan and charcoal fur, fitted body/head/eye art, compatible anatomy and names in all 15 locales. Preserves native faction assignment and Wookiee content. Neutral/Default catalogue metadata remains reserved for Phase 6. Startup, eyes, equipment fit and save/load require in-game validation.

# v0.4.55 - Wookiee species

Adds Wookiees as one additional native-mechanics species with chestnut, dark brown and grey fur, fitted body/head/eye art, compatible anatomy and names in all 15 locales. Preserves native faction assignment. Neutral/Default catalogue metadata is reserved for Phase 6 and does not create a diplomacy faction. Startup, eyes, equipment fit and save/load require in-game validation.

# v0.4.54 - Geonosian structural set

Adds 75 Geonosian structural choices with ochre, rust and gunmetal floors, walls, doors, four foundations and three exterior hull styles. Includes a separate Geonosian menu section and localized names in all 15 locales, preserving neutral content and existing faction groups.

# v0.4.53 - Naboo structural set

Adds 75 Naboo structural choices with cream limestone, bronze and teal floors, walls, doors, four foundations and three exterior hull styles. Includes a separate Naboo menu section and localized names in all 15 locales, preserving neutral content and existing faction groups.

# v0.4.52 - Kaminoan structural set

Adds 75 Kaminoan structural choices with ivory, silver and cyan floors, walls, doors, four foundations and three exterior hull styles. Includes a separate Kaminoan menu section and localized names in all 15 locales, preserving neutral content and existing faction groups.

# v0.4.51 - Sith Order structural set

Adds 75 Sith Order structural choices with charcoal and red floors, walls, doors, four foundations and three exterior hull styles. Includes a separate Sith Order menu section and localized names in all 15 locales, preserving neutral content and existing faction groups.

# v0.4.50 - Neutral construction content guard

Keeps other mods neutral through explicit faction membership and separates the two Gungan Security tiles. Classifies only explicitly listed SWO counterparts as Imperial or Gungan; all unknown items remain neutral.

# v0.4.49 - Faction construction sections

Organizes construction menus into shared and faction sections, groups hazard decks by faction, separates Gungan atmosphere tiles, and removes emblem decks from construction choices. Adds a native-control build-menu renderer with localized faction headings and preserves existing item identities.

# v0.4.48 - Gungan construction menu correction

Fixes Gungan construction menu paths so Imperial and Gungan entries remain separately selectable. Corrects 75 ToolPath values while preserving item identities and saved structures.

# v0.4.47 - Gungan structural set

Adds 75 Gungan structural choices with pearl and amber floors, walls, doors, four foundation graphics and three exterior hull styles. Includes 135 sprites and Gungan names in all 15 locales, retaining native localized descriptions.

# v0.4.46 - Old Republic and costumes

Adds 19 Old Republic Legends and named-costume equipment choices, including robes, armor, flight suits, masks, and headwear. Includes worn and directional sprites and names and descriptions in all 15 locales.

# v0.4.45 - Regional equipment

Adds 16 regional equipment choices from Ryloth, Mon Cala, Lasan, the Trade Federation, Separatist forces, and Greedo. Includes worn and directional sprites and names and descriptions in all 15 locales.

# v0.4.44 - Tipoca City and Tusken equipment

Adds eight Tipoca City and Tusken equipment choices, including garments, a wrapped mask, a gaffi stick, and a long rifle. Includes worn and directional sprites and names and descriptions in all 15 locales.

# v0.4.43 - Gungan and Naboo equipment

Adds 18 Gungan and Naboo equipment choices spanning Grand Army, High Council, Royal Security, Space Fighter Corps, Royal Court, and handmaiden designs. Includes worn and directional sprites and names and descriptions in all 15 locales.

# v0.4.42 - Jawa robes and cowls

Adds separate Tatooine and Offworld Jawa robes and cowls. Includes worn and directional sprites and names and descriptions in all 15 locales.

# v0.4.41 - Mandalorian, Kashyyyk and Endor equipment

Adds twelve Mandalorian, Kashyyyk, and Endor equipment choices spanning weapons, clothing, armor, and headwear. Includes worn and directional sprites and names and descriptions in all 15 locales.

# v0.4.40 - Hunters / Underworld equipment, second batch

Adds ten equipment choices covering Zuckuss, Boushh, the Pyke syndicate, Crimson Dawn, Black Sun, and the independent Cloud-Riders. Includes worn and directional sprites and names and descriptions in all 15 locales.

# v0.4.39 - Hunters / Underworld equipment

Adds 13 Hunters and Underworld equipment choices inspired by Cad Bane, Fennec Shand, Bossk, Dengar, Embo, and Zuckuss. Includes worn and directional sprites and names and descriptions in all 15 locales.

# v0.4.38 - Mandalorian weapons and Armorer helmet

Adds the Armorer helmet, Darksaber, four Mandalorian blaster pistols, Amban rifle, and beskar spear. Includes worn and directional sprites and names and descriptions in all 15 locales.

# v0.4.37 - Mandalorian equipment

Adds 18 Mandalorian equipment choices across ten suits of armor and eight helmets. Includes worn and directional sprites and names and descriptions in all 15 locales.

# v0.4.36 - Knights of Ren equipment

Adds seven Knights of Ren-inspired equipment choices. Includes worn and directional sprites and names and descriptions in all 15 locales.

# v0.4.35 - Inquisitor, Nightsister, and Kylo Ren equipment

Adds nine Inquisitor, Nightsister, and Kylo Ren equipment choices. Includes worn and directional sprites and names and descriptions in all 15 locales.

# v0.4.34 - Apparel sprite margins

Insets 149 apparel sprites within their canvases to address edge clipping.

# v0.4.33 - Remove custom emblem images

Removes the two unsupported custom Imperial emblem images.

# v0.4.32 - Inquisitor equipment

Adds three Inquisitor-inspired armored uniforms and a Second Sister-inspired helmet. Includes worn and directional sprites and names and descriptions in all 15 locales.

# v0.4.31 - Sith and dark-side equipment

Adds eight Sith and dark-side equipment choices, including dark robes and tunic, a cloth hood, a cape and tunic, two lightsabers, and Vader-inspired armor and helmet. Includes worn and directional sprites and names and descriptions in all 15 locales.

# v0.4.30 - Lightsaber families and Luke outfit

Adds eight lightsaber hilt families in blue, green, purple, yellow, white, and red, plus a Luke-style black Jedi outfit. Includes worn and directional sprites and names and descriptions in all 15 locales.

# v0.4.29 - Jedi and High Republic equipment

Adds three Jedi outer robe colors, High Republic temple and field robes, and Jedi Temple Guard robes, mask and hood, and lightsaber pike. Includes worn and directional sprites and names and descriptions in all 15 locales.

# v0.4.28 - Praetorian, Sith, and Resistance equipment

Adds Elite Praetorian Guard armor, three helmet variants and a staff, Sith trooper and jet trooper equipment, the ST-W48 blaster rifle, and a Resistance electro-shock prod. Includes worn and directional sprites and names and descriptions in all 15 locales.

# v0.4.27 - First Order service equipment

Adds crew coveralls, the F-11D, the SE-44C, the BL-155 Laser ax, and a Captain Phasma rifle and baton. Revises the existing Z6 Riot Control Baton sprites. Includes worn and directional sprites and names and descriptions in all 15 locales.

# v0.4.26 - First Order flight and officer equipment

Adds jet trooper and Captain Phasma gear, standard and Special Forces TIE flight gear, and black and gray officer variants. Includes worn and directional sprites and names and descriptions in all 15 locales.

# v0.4.25 - First Order equipment

Adds four First Order armor and helmet pairs plus three stormtrooper pauldron variants. Includes worn and directional sprites and names and descriptions in all 15 locales.

# v0.4.24 - Resistance equipment

Adds six Resistance apparel items, the EL-16 blaster rifle, and the Glie-44 blaster. Includes worn and directional sprites and names and descriptions in all 15 locales.

# v0.4.23 - Rebel blasters

Adds the DH-17 blaster pistol and E-17d Sniper Rifle with native mechanics and all 15 locales. Directional art uses U and L as sources for D and R.

# v0.4.22 - New Republic pilot equipment

Adds a Carson Teva-inspired flight suit and helmet with native space gear mechanics and names and descriptions in all 15 locales.

# v0.4.21 - Rebel flight and fleet equipment

Adds three Rebel pilot suits and helmets and a Rebel fleet officer uniform. The items inherit their native equipment mechanics. Includes names and descriptions across all 15 locales.

## Archived 0.4.19 candidate description

The following is the original 0.4.19 private-candidate snapshot for Stardeus 0.15.12.3259, not the current installation status. Current installed content is summarized above; historical approval and testing statements below are retained as evidence of their time.

494 approved sprites reskin 32 vanilla equipment items. Uses 75 JSON patches to change graphics references and item display-name keys in existing item definitions, inventory visuals and research previews. Equipment and interior art uses unique StarWarsOverhaul paths; exterior hull and foundation sprites use the native fixed IDs as described below. No full copies of vanilla JSON definitions/configuration, DLLs, new item definitions, stat changes, crafting changes or save migration.

Coverage: 11 clothing/suit sets with all four body types and directional/held variants; 8 hats/helmets; 11 weapons; C42 and ResonanceCharge including _Armed states. Jango Fett palette retained. Crawler excluded. The provisionally accepted DL-44 art remains scheduled for later refinement.

Enable Star Wars Overhaul in the game's Mods menu and follow any restart prompt. Other mods patching the same graphic-reference properties can take precedence according to load order. Disable this mod through the Mods menu to restore the underlying graphics, subject to other active mods.

Initial 0.1.0 static validation: manifest checked against installed schema; all 75 patches applied successfully with the shipped EnhancedJsonPatch API to installed Core JSON, and resulting documents differed only in the intended graphic references; all 494 PNGs preserved from the approved package with matching hashes.

In-game validation remains pending: startup loading, an existing save, clothing body types and movement/held states, equipment direction/alignment, and armed/unarmed charge appearance. No game launch or Workshop publication was performed.


## Item names â€” 0.1.1
The existing 32 object-definition patches now add unique NameKey values and preserve vanilla descriptions with DescKey. The mod-owned English translation file contains 32 item names and 32 vanilla-description aliases used by description-presence checks. English names serve as fallback for other locales. Internal item IDs, stats, recipes and all sprites remain unchanged.
Native static validation reapplied all 75 patch files successfully and verified only the intended name/description-key changes relative to 0.1.0.
User confirmation of 0.1.0: sprites appear in-game, clothing wears properly on the Beings checked, and weapon alignment by Being orientation looks correct so far. This is partial gameplay acceptance; it does not establish all body types, held/movement states or armed charge states. New names require a fresh load and user confirmation.



## Translations â€” 0.1.2
All 32 item names are translated for every active installed game locale: Chinese (Simplified), Czech, French, German, Hungarian, Italian, Japanese, Korean, Polish, Portuguese Brazil (Brasileiro and Classic), Russian, Spanish, and Ukrainian. English remains the fallback. Non-English item-name translations are AI-generated and may contain awkward or inaccurate wording. Corrections and updates from speakers of these languages are welcome. These names have not been reviewed by native speakers or tested in every language in-game. Original localized vanilla descriptions remain routed through DescKey; description-presence aliases remain in English fallback.



## Imperial interior pilot â€” 0.2.0
Adds 12 approved structural sprites: Imperial Deck Plating, Angled and Illuminated variants, Imperial Bulkhead, and Imperial Blast Door (eight animation/orientation images). These are Galactic Empire-themed cosmetic replacements, not faction/spawn restrictions. Five new JSON patches redirect graphics and text keys; nine additional patches preserve the vanilla names/descriptions of untouched Floor02â€“04 families. No full vanilla JSON copies or new gameplay code.

All 15 existing locale files include the five pilot names. Native validation covers all 89 patches; effective text resolution changes exactly five structural names and preserves all 84 source-structure description routes. Original 494 equipment sprites and 75 existing patches are unchanged. New total: 506 PNGs.

User testing pending: build regular/angled/illuminated deck plating and rotate it; build bulkhead runs, corners, T/cross joins and joins to untouched wall styles; place both door orientations and watch full opening/closing cycles; check placement/build previews, lights, damage/scorch, translated names, and existing-save appearance. Also verify untouched Floor02â€“04 variants retain their original names/art. Keep native room sealing and gameplay unchanged. No game has been launched to test this pilot.



## Imperial reinforced deck plating â€” 0.2.1
Adds three approved sprites: Imperial Reinforced Deck Plating, Imperial Reinforced Deck Plating (Angled), and Imperial Reinforced Deck Plating (Illuminated). Three JSON patches redirect graphics and names; twelve preservation patches retain vanilla names and descriptions for untouched FloorReinforced02â€“05 families. All fifteen locale files contain the three new names. Existing foundations, transparent shaders, lighting, material costs and gameplay properties remain unchanged.

Native static validation passes all104patches with exactly three additional effective structural name changes and all84structural description routes preserved. Total509PNGs. User reports the previous Imperial interior pilot looks good in-game; this does not establish acceptance of the new reinforced floors.

Test after restart: regular/angled/illuminated reinforced floor art, angled rotations, seams with the regular Imperial deck, illumination and build-menu names. Check that untouched reinforced designs retain vanilla names/art. New reinforced floor gameplay appearance is pending user confirmation.



## Imperial Reinforced Bulkhead â€” 0.2.2
Adds the approved WallReinforced01 connected sheet at its original1024x1024canvas, with the native4x4cell arrangement. One JSON patch redirects its graphic and sets the Imperial Reinforced Bulkhead name, retaining the original localized description. All15locale files include this name. Existing gameplay properties, research requirements, material costs, wall connection rules and shader remain unchanged. Total510PNGs and105patches.

Validation:all105nativepatches pass expected-field comparison; exactly one additional effective structural name changes and all84structural description routes are preserved. Earlier equipment/interior assets and patches remain unchanged. After restart, test reinforced bulkhead names/previews, isolated pieces, straight runs, corners, T/crossjoins, mixed wall neighbors, and native damage/scorch appearance. The newly installed reinforced wall has not been tested in-game.



## Imperial Armored Deck Plating â€” 0.2.3
Adds the approved regular, angled and illuminated FloorArmored01 sprites with matching Imperial names in all15locale files. Three JSON patches redirect art/namekeys and preserve native localized descriptions; twelve patches retain original names/descriptions for untouched FloorArmored02â€“05 variants. Native Armored foundations, shader, footprint, lights, grouping, research and crafting costs remain unchanged. Previous equipment and structural art/patches remain unchanged.

All120nativepatches pass expected-field validation. Exactly three additional effective structure names change, with all84description routes preserved. Total513PNGs,120patches. New armored floors need user testing after restart: names and build previews, tile seams, angled rotations, illuminated appearance, and joins with existing Imperial floors. Untouched armored variants should retain their vanilla names/art. No game launch or new armored-floor gameplay acceptance has occurred.



## Imperial Armored Bulkhead â€” 0.2.4
Adds the approved WallArmored01sheet at its original1024x1024canvas. All16connection variants are contained in this single4x4sheet; armored windows, vents and wall sockets are separate definitions and are not included in this update. One JSON patch redirects the graphic and display-name key and preserves the vanilla localized description. All15locale files include Imperial Armored Bulkhead. No gameplay, research, material costs or connection rules change. Total514PNGs and121patches.

All121nativepatches pass expected-field comparison, with exactly one additional effective name change and all84structure description routes unchanged. Earlier graphics and patches remain unchanged. After restart, test build-menu names/previews, isolated armored walls, straight runs, corners, T/crossjoins, mixed neighboring wall tiers, and damage/scorch appearance. New armored wall gameplay acceptance is pending user testing.



## Complete remaining structural batch â€” 0.3.0
Adds the64approved remaining structural names/designs. Floor03 uses the accepted direct local palette conversion. All35missing directional/animation images are included, covering doors, wall inserts, utility states and the four OxyMatic overlay frames. The97new ordinary textures use their original canvases and per-pixel transparency masks. The two custom Imperial emblem images were removed in v0.4.33.



Current totals:613PNGs,152JSONpatches,15locale files with109equipment/structure names. All77native structural definitions are named;75graphics are redirected and two retain selectable-emblem behavior. No full copies of vanilla definitions, code, gameplay/stat/cost/research changes, or saved-state migration. The unused FloorGlass01Angle graphic and shared foundation/exterior-hull styles are outside this batch.

Static/native checks cover all152patch results,64additional effective names and all84structural description routes; source alpha masks and artwork counterpart coverage; prior translations and native TranslationVars. Non-English translations remain AI-created and need native-speaker review.

After restart, test the batch in one session: build-menu labels/previews, all floor patterns and rotations, glass reflections/translucency, frames and seams, the two door types through full opening/closing cycles, all window/vent/socket orientations, active utility floors, and emblem selection plus save/load retention. New batch startup and gameplay acceptance are pending user confirmation. The game was not launched by the installation task.



## Imperial foundations and exterior hull - 0.3.1
Adds 22 approved Imperial sprites: Plates, Reinforced, Armored and Frame foundations; Default, Armored and Bulkhead outer hulls, each with RoofSurface, Grille, Vent, Hatch, Hub and Light. Source canvas dimensions and per-pixel transparency are preserved. Repeating foundation/roof RGB joins receive a narrow edge blend; native Frame openings and light glow masks remain intact.

These renderer assets use 22 same-ID PNG overrides in the native shared Hull atlas. This is required for the hull renderer's fixed sprite IDs and avoids redundant foundation atlas strips. Three JSON patches change only each native HullStyle.json Slope.Color to match its roof material. No full vanilla JSON copies, DLLs, new styles, geometry changes, floor stats or gameplay definitions are included. Native saved hull choices and procedural panel geometry are preserved.

All 15 existing locale files include Display Imperial Outer Hull and Imperial Outer Hull through the active native show.roof and noun.ship.hull keys. The native roof tooltip and its airtightness/insulation warning are retained. The dropdown's Default / Armored / Bulkhead names are folder IDs and cannot be translated through the inspected no-code UI. Foundations use existing translated floor names; they are not separate construction items. AI translation disclaimer remains in ModInfo.json. Emblems remain deferred.

User confirmed earlier non-emblem equipment/interior structures working in-game. This exterior addition still needs a fresh game load and user testing: enable Display Imperial Outer Hull, switch all three styles, inspect small/large rooms and hatches/vents/lights, then inspect ordinary/reinforced/armored/frame exposed floor edges and long repeat runs. Confirm the localized control text in a second language, normal interior access, and unchanged enclosure behavior. No game was launched or stopped during preparation/installation. Static art/patch checks do not establish runtime appearance or save/load acceptance.

## Robotic Beings - 0.4.0

Adds all 95 accepted sprites for seven robotic Beings: MSE Maintenance Droid (CleaningBot), Viper Probe Droid (Drone), ID9 Blaster Sentry (Sentry), IT-O Utility Droid (Orbotron), R-Series Construction Droid (Robot), Imperial Cargo Droid (Carrier) and B'omarr Brain Vessel (Mindjar). Four directional views, native mobility/empty states, separate Robot head layers, shadows and model/research preview icons are included. Mindjar's B'omarr identity is fixed across every faction/race.

Same-ID sprite overrides preserve native saved look references. Twenty-one narrow JSON patches update Being, research and loose-frame NameKey values and retain their original description routes through explicit DescKey values. All 15 existing languages include the names and native species labels. Non-English wording is AI-created; corrections welcome. No full copies of vanilla definitions, DLLs, stat/cost/job/ability changes, save migration, new gait, factions or races are added. Original species/body/state IDs and native head/body offsets are retained.

After a fresh game load, inspect all seven models in four directions, Robot dome/body alignment during head movement, carried/equipped items, normal and missing-mobilizer states, occupied/empty Mindjar, shadows, selection and surgery views. Check names in the species panel, research tree and loose frames in English and a second language. Artwork approval and static patch/package checks do not establish in-game rendering or save/load acceptance. The installer did not launch or stop Stardeus. Previous equipment/structure content is preserved; emblems remain deferred.

## Additional Phase I clone equipment - 0.4.1

Adds Phase I Clone Trooper Armor and Phase I Clone Trooper Helmet as separate choices alongside the existing Stormtrooper gear. All42 approved sprites are included:33 armor (base plus four body types and normal/horizontal directions) and9 helmet. The approved two base previews remain unchanged. Names and description-visibility aliases are supplied in all15 existing languages; descriptions still route to native CombatSuit01/CombatHelmet01 text. AI translation disclaimer retained.

Two new child object definitions inherit their respective vanilla equipment counterpart. New Inventory, Craftable and Market records copy current vanilla mechanics and redirect only new identities/graphics/product links. Stats, quality, suit integrity, flight behavior, slot rules, show/hide flags, palette choices, rarity, spawn requirements, recipe ingredients/time/energy, research prerequisites and market values stay equivalent to their native source. There are no new faction/race restrictions, abilities, slots, recipe types or research nodes. The existing Stormtrooper versions, all earlier PNGs/patches and saved IDs remain intact. Existing vanilla files are not copied or overridden: genuinely new IDs use new records; no additional patch of an existing file is needed for these additions.

Normal positive inventory rarity and market registration intentionally use vanilla rules, so the new cosmetic peers may appear in ordinary generated gear/trade pools. Matching faction sets and raid composition are deferred to Phase6. Native rules may mix different visual armor/helmets until then. This is availability through the existing game system, not new capability or guaranteed faction outfits. Native tint options can recolor otherwise white artwork.

Prepared against installed Stardeus0.15.12.3259 after fresh loading/inheritance/crafting/market contract checks. All existing JSON patches are re-applied statically against current Core; this is not a fresh game startup or a whole-collection compatibility certification. No DLLs or dependencies were added.

After a fresh load, find both new items alongside their original counterparts under the existing Combat Armor research/crafting route. Test crafting, market value, manual and automatic equip, visibility indoors/outdoors/in combat, normal/horizontal directions across F/M/L/T body types, tinted instances, localized names/descriptions, and saving/reloading an inventory containing each new item. Artwork acceptance and static checks do not establish gameplay results. The installer did not launch or stop the game. Keep new IDs stable once saves contain the items.

## ARC trooper equipment candidate - 0.4.2

Prepared for review, not installed. Adds ARC Trooper Armor and ARC Trooper Helmet as two additional cosmetic choices using AssaultArmor01 and AssaultHelmet01 mechanics. The accepted white/charcoal/blue ARC design includes decorative pauldron, chest rig, belt/kama and helmet rangefinder; these do not provide new capabilities. The earlier Death Trooper and Phase I equipment remain intact. Phase II clone equipment is rejected and is not included.

Two new child definitions inherit the corresponding vanilla item and override only identity/text routes and dropped graphics. Complete new Inventory, Craftable and Market records retain current native stats, quality, suit integrity, Fly, tint options, slot/show-hide/hair rules, rarity/spawn requirements, ingredients/time/energy, research prerequisite and market values. They redirect only the new equipment/product/graphic links. Both additions follow the existing Assault Armor research and Clothing crafting type. Positive native rarity and market registration can introduce them into ordinary eligible gear/trade pools; faction-matched raid sets remain Phase6. There are no new player faction/race locks or balancing changes.

All 15 existing languages include the two new names and two description-visibility aliases. Explicit DescKey values still select native Assault Armor/Helmet descriptions; NameKey.desc aliases retain tooltip visibility. The existing AI translation disclaimer remains. All earlier content and patches are preserved. No existing vanilla files are replaced in full, and no new patch of an existing record is needed for these genuinely new IDs. No DLLs or dependencies are added.

Artwork counterparts are prepared separately and copied into this candidate only after their source-layout checks. The completed set is expected to contain33armor PNGs and9helmet PNGs, including two unchanged approved bases. Candidate validation must check the final actual42 files and graphics links, not infer them from this description. No game, saves/settings, live installation or publication is modified by staging. Actual registration, research/recipe discovery, crafting, equip/visibility/tint, generated/traded availability, all body-type/directional/horizontal views and save/load remain pending after separately authorized installation. Keep new IDs stable once saves contain them.

## Clone Commando equipment installed release - 0.4.3

Adds the accepted Clone Commando Armor and Clone Commando Helmet, including all accepted counterparts, as two additional cosmetic equipment choices. This private installed release also retains all previously accepted equipment, including ARC Trooper Armor and Helmet from 0.4.2. The earlier ARC candidate section describes its preparation history; ARC content is included in this installed release. Phase II clone equipment remains rejected and excluded. The white Katarn-style Commando design has a blue visor, no rangefinder and no kama; the accepted F/M side views use a slight three-quarter approximation.

Two new child definitions inherit AssaultArmor01 and AssaultHelmet01 and change only identity/text and dropped graphics. New Inventory, Craftable and Market records preserve current native mechanics, quality, suit integrity, Fly, tint options, slot/show-hide/hair rules, positive rarity/spawn requirements, ingredients/time/energy, research prerequisites and market values. Only identity/product/sprite links change. Existing Assault Armor research and Clothing crafting apply. Ordinary eligible gear/trade pools may include these additions through native positive rarity and market registration. No faction/race restrictions, replacement patches or balance changes are added.

All 15 existing languages receive the two names and two description-visibility aliases. Explicit DescKey values use native Assault Armor/Helmet descriptions; the NameKey.desc aliases preserve tooltip visibility. The existing AI translation disclaimer, earlier translation rows, artwork, patches and content are preserved. The accepted set includes 33 armor PNGs and 9 helmet PNGs. No DLL or dependency is added. SteamWorkshop remains false; this is a private installation, not Workshop publication.

Fresh startup and gameplay validation remain pending. After a fresh load, check registration, Assault Armor research/recipe discovery, crafting, equip/visibility/tint, generated/traded availability, localized names/descriptions, all body-type/directional/horizontal views, and saving/reloading inventory containing the new items. Artwork acceptance and static equivalence checks do not establish runtime results. Keep the new IDs stable once saves contain them. No game process, saves or settings are changed by this installation.

## Clone Force 99 Hunter staged candidate - 0.4.4

Prepared for review, not installed. Adds Clone Force 99 Hunter Armor and Clone Force 99 Hunter Helmet as two additional cosmetic equipment choices alongside all previously accepted equipment. Hunter was the first Clone Force 99 set in this preparation history; the cumulative 0.4.5 candidate below also includes Tech. Echo and Crosshair are not included. Dark gray armor, red markings and skull paint are cosmetic. They add no anatomy, abilities or capabilities. Phase II clone equipment remains rejected and excluded.

Two minimal child definitions inherit AssaultArmor01 and AssaultHelmet01; only identity/text routes and dropped graphics are overridden. New Inventory, Craftable and Market records preserve current native mechanics, quality, suit integrity, Fly, tint, slots, show/hide/hair behavior, positive rarity, spawn requirements, recipe ingredients/time/energy, Assault Armor research and market values. Only identity/product/sprite links change. Clothing crafting and ordinary eligible native gear/trade availability remain in effect. No faction or species restrictions, balance changes, full replacements of existing vanilla records, DLLs or dependencies are added. Existing 176 JSON patches and prior equipment IDs are preserved.

All 15 existing locale files receive two names and two description-visibility aliases; every earlier row, including ARC and Commando, remains unchanged. Explicit DescKey selects native Assault Armor/Helmet descriptions. English, Spanish and Simplified Chinese aliases match current Core; the other 12 reuse the previously accepted AI-generated aliases. New non-English names are AI-generated and have not received native-speaker review. Non-English translations are AI-generated and may contain awkward or inaccurate wording. Corrections and updates from speakers of these languages are welcome.

Artwork counterparts are prepared separately: the completed set is expected to contain 33 armor PNGs and 9 helmet PNGs, including the unchanged accepted bases. Final package validation must inspect the actual 42 files and graphic links. Static staging checks do not establish runtime rendering or gameplay. After separately authorized installation and a fresh load, test registration, research/recipe discovery, crafting, equip/visibility/tint, generated/traded availability, localized names/descriptions, all body types/directional/horizontal views, and save/load containing each new item. Keep IDs stable once saves contain them. This staging task changes no live installation, game process, saves, settings or publication state.

## Clone Force 99 Hunter and Tech cumulative staged candidate - 0.4.5

Prepared for review, not installed. Preserves the complete accepted Hunter 0.4.4 candidate and adds Clone Force 99 Tech Armor and Clone Force 99 Tech Helmet as two additional cosmetic choices. Tech's goggles, helmet details and equipment markings are visual only; no technical buffs or new abilities are added. Echo and Crosshair are not included. Phase II clone equipment remains rejected and excluded.

Two minimal child definitions inherit AssaultArmor01 and AssaultHelmet01 and override only identity/text routes and dropped graphics. Complete new Inventory, Craftable and Market records preserve native mechanics, quality, suit integrity, Fly, tint, slots, show/hide/hair behavior, positive rarity, spawn requirements, recipe ingredients/time/energy, Assault Armor research and market values. Only identity/product/sprite links change. Existing Clothing crafting and ordinary eligible native gear/trade availability apply. There are no faction/species locks, balance changes, full vanilla replacement records, new patches, DLLs or dependencies. All 176 existing patches and all prior equipment remain intact.

All 15 existing locales receive two Tech names and two description-visibility aliases, preserving every earlier row, including Hunter, ARC and Commando. Explicit DescKey still selects native Assault Armor/Helmet descriptions. English, Spanish and Simplified Chinese aliases match current installed Core; the other 12 reuse the previously accepted Hunter description aliases. New non-English names are AI-generated and have not received native-speaker review. Non-English translations are AI-generated and may contain awkward or inaccurate wording. Corrections and updates from speakers of these languages are welcome.

Tech counterparts are prepared separately: final assembly must verify all 33 armor and 9 helmet PNGs, the unchanged accepted bases and graphic links. The cumulative candidate retains Hunter's complete accepted 42-PNG set. Static staging checks do not establish runtime rendering or gameplay. After separately authorized installation and a fresh load, test registration, research/recipe discovery, crafting, equip/visibility/tint, generated/traded availability, localized names/descriptions, all body-type/directional/horizontal views and save/load containing both new items. Keep IDs stable once saves contain them. This staging task changes no live installation, game process, saves, settings or publication state.


## Clone Force 99 Hunter, Tech, Echo and Crosshair cumulative staged candidate - 0.4.6

Prepared for review, not installed. Preserves the complete accepted Hunter and Tech 0.4.5 candidate and adds Clone Force 99 Echo Armor, Clone Force 99 Echo Helmet, Clone Force 99 Crosshair Armor and Clone Force 99 Crosshair Helmet as four additional cosmetic choices. The older sections above describe earlier preparation stages. Echo and Crosshair are included in this cumulative candidate; Wrecker is not included. Echo's design changes no anatomy and adds no arm prosthetic or ability. Crosshair's design adds no sniping or combat buff. Phase II clone equipment remains rejected and excluded.

Four minimal child definitions inherit AssaultArmor01 or AssaultHelmet01 and override only identity/text routes and dropped graphics. Complete new Inventory, Craftable and Market records preserve native mechanics, quality, suit integrity, Fly, tint, slots, show/hide/hair behavior, positive rarity, spawn requirements, recipe ingredients/time/energy, Assault Armor research and market values. Only identity/product/sprite links change. Existing Clothing crafting and ordinary eligible native gear/trade availability apply. Native rules may mix visual armor and helmets; faction-matched raid sets remain deferred. There are no faction/species locks, balance changes, full replacements of existing vanilla records, new patches, DLLs or dependencies. All 176 existing patches and all prior content, including the complete accepted Hunter and Tech sets, remain intact.

All 15 existing locales receive four names and four description-visibility aliases, preserving every earlier row, including Hunter, Tech, ARC and Commando. Explicit DescKey selects the native Assault Armor/Helmet description; NameKey.desc aliases preserve description visibility. The 12 aliases across English, Spanish and Simplified Chinese match current installed Core. The remaining 48 reuse previously accepted Tech aliases. New non-English display names are AI-generated and have not received native-speaker review. Non-English translations are AI-generated and may contain awkward or inaccurate wording. Corrections and updates from speakers of these languages are welcome.

Echo and Crosshair counterparts are prepared separately: final assembly must verify each 33-armor-PNG and 9-helmet-PNG set, the four unchanged accepted bases and all graphic links. The cumulative candidate retains the complete accepted 84-PNG Hunter/Tech set. Static staging checks do not establish runtime rendering or gameplay. After separately authorized installation and a fresh load, test registration, research/recipe discovery, crafting, equip/visibility/tint, generated/traded availability, localized names/descriptions, all body-type/directional/horizontal views and save/load containing every new item. Keep IDs stable once saves contain them. This staging task changes no live installation, game process, saves, settings or publication state.

### Artwork review limitations

Selected normal armor views have camera and foreshortening differences from the native views. Native canvas dimensions and occupied bounds have been checked; exact internal projection has not been established. User visual acceptance and runtime alignment acceptance remain pending. This candidate is not installed.



## Wrecker staged addition â€” 0.4.7

Adds Clone Force 99 Wrecker Armor and Helmet as two further cosmetic choices. The cumulative candidate retains Hunter, Tech, Echo and Crosshair. Wrecker's two minimal child definitions inherit current vanilla AssaultArmor01/AssaultHelmet01 mechanics; the six new Inventory, Craftable and Market records change only identity/product/sprite links. Native stats, slots, integrity, quality, research, recipe ingredients/time/energy, trade values, positive rarity and eligibility remain intact. No faction/species restrictions, new abilities, strength bonus, DLL, dependency or changes to existing vanilla records are introduced. Prior patches and all previous content remain intact. This staged addition is not installed.

Each of the 15 existing locales receives two names and two description-visibility aliases (60 entries). Native DescKey routes remain; aliases reuse the accepted Echo Assault descriptions. Non-English names are AI-generated, with native-speaker corrections welcome. Wrecker art must retain the two approved inventory bases unchanged and supply 32 armor and eight helmet worn counterparts, each matched to its vanilla canvas and placement. Numerical bounds do not establish exact internal proportions or camera fidelity. Visual acceptance and in-game fit remain pending until the completed artwork is reviewed and separately installed/tested. Keep the new IDs stable once saves contain them.


## ARF and BARC staged additions â€” 0.4.8

Adds ARF Clone Scout Armor and Helmet and BARC Trooper Armor and Helmet as four cosmetic choices. The cumulative candidate retains all prior content, including the accepted Wrecker set. Four minimal child definitions inherit current vanilla CombatSuit01/CombatHelmet01 mechanics. Twelve new Inventory, Craftable and Market records change only identity/product/sprite links. Native slots, stats, integrity, quality, abilities, research, ingredients/time/energy, trade values, rarity and spawn eligibility remain intact. No extra abilities, faction/species restrictions, stat bonuses, balance changes, DLL or dependencies are introduced. Existing patches remain intact. This staged addition is not installed.

Each of 15 existing locales receives four names and four description-visibility aliases (120 entries). Explicit native DescKey routes remain; aliases reuse the accepted Phase I Clone Combat descriptions. Non-English names are AI-generated; native-speaker corrections are welcome. The four approved inventory bases are retained unchanged, with 64 armor and 16 helmet worn counterparts matched to each native view. Canvas and occupied-bound matching do not establish pixel-identical internal geometry, exact camera fidelity or runtime fit. User visual acceptance and in-game fitting remain pending. Keep IDs stable after saves contain them.


## Republic specialist equipment â€” 0.4.9

Adds thirteen cosmetic equipment choices across clone airborne, Galactic Marine, cold-assault,
pilot and SCUBA designs. Ground pieces inherit the native Combat suit and helmet mechanics.
Pilot and SCUBA pieces inherit the native Space suit and helmet mechanics. The open-faced pilot
helmet, SCUBA fins and rebreather are visual details. Existing research, crafting costs, slots,
stats, values and eligibility carry over from each native template.

The fifteen existing locales include the new names and native description aliases.


## Republic service equipment â€” 0.4.10

Adds nine Republic naval, Senate Guard, clone blaster and placed-charge designs. Each
inherits the matching native mechanics. Both EnergyRifle01-derived blasters retain the
same native rifle behavior. Droid Popper artwork uses ResonanceCharge placement,
arming and demolition behavior. The fifteen existing locales include names and descriptions.


## Imperial Remnant equipment â€” 0.4.11

Adds Sandtrooper Armor, Sandtrooper Helmet, Scout Trooper Armor, and Scout Trooper
Helmet. Each inherits the corresponding Combat Suit or Combat Helmet gameplay
behavior. All fifteen existing locales include names and descriptions.


## Imperial Remnant equipment â€” 0.4.12

Adds Snowtrooper Armor, Snowtrooper Helmet, Shoretrooper Armor, and Shoretrooper
Helmet. Each inherits the corresponding Combat Suit or Combat Helmet gameplay
behavior. All fifteen existing locales include names and descriptions.


## Imperial Remnant equipment â€” 0.4.13

Adds Mudtrooper Armor and Mudtrooper Helmet. Each inherits the corresponding Combat Suit or Combat Helmet gameplay
behavior. All fifteen existing locales include names and descriptions.


## Imperial Remnant equipment â€” 0.4.14

Adds Tank Pilot, Tank Commander, and Purge Trooper armor and helmets. Tank equipment inherits Combat Suit and Combat Helmet behavior. Purge equipment inherits Assault Armor and Assault Helmet behavior. All fifteen existing locales include names and descriptions.


## Imperial Remnant equipment â€” 0.4.15

Adds Artillery Stormtrooper and Range Trooper armor and helmets. The Artillery set inherits Combat Suit and Combat Helmet behavior. The Range set inherits Power Armor and Power Helmet behavior. All fifteen existing locales include names and descriptions.


## Imperial flight equipment â€” 0.4.16

Adds Imperial Jumptrooper, AT-AT driver, AT-DP driver, and Inferno Squad suits and helmets. The Jumptrooper pair inherits advanced suit and helmet behavior. The three other pairs inherit standard space suit and helmet behavior. All fifteen existing locales include names and descriptions.


## Imperial crew equipment â€” 0.4.17

Adds Imperial Navy Trooper, Death Star Gunner, and Imperial Ground Crew outfits and headgear. The headgear retains the native Hat mechanics. All fifteen existing locales include names and descriptions.


## Royal Guard and Imperial officer equipment â€” 0.4.18

Adds the Royal Guard robe and force pike, and white, black, and olive Imperial officer uniforms and caps. The force pike uses native stun baton mechanics. All fifteen existing locales include names and descriptions.


## Imperial arms and Night Trooper equipment â€” 0.4.19

Adds the E-11D, DLT-19, EC-17, and T-7 alongside Night Trooper armor and helmet. The weapons and equipment inherit their vanilla mechanics. All fifteen existing locales include names and descriptions.


## Rebel Alliance equipment - 0.4.20

Adds the Fleet Trooper helmet, Hoth parka and headgear, Endor fatigues and cap, and Pathfinder field outfit. Each uses native clothing or Hat mechanics, with localized names and descriptions in all fifteen existing locales.
