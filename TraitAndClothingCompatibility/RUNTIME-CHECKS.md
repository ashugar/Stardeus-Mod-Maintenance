# TACC 1.1.9 dual-version acceptance

| Target | Selected DLL | Build and static evidence | User-run evidence pending |
| --- | --- | --- | --- |
| v0.15 | 0.15/Libraries/TraitAndClothingCompatibility.dll (1.1.8) | Previously accepted DLL retained byte-for-byte. Archived reference set lacks required UI and JSON assemblies, so no fresh v0.15 build is claimed. | Startup, clothing and reload with the versioned folder selected. |
| v1.0 rc18.3291 | 1.0/Libraries/TraitAndClothingCompatibility.dll (1.1.9) | Built with installed Core and AUMF. Core calls AddTrait before mind registration during frame quirk generation. The notification returns before querying a zero ID. | Startup, new-game robot creation and frame traits, clothing with existing and newly added minds, and save/reload. |

For the v1.0 case, use a disposable colony, confirm frame quirks still roll and inspect the fresh log for zero-ID errors and duplicate effects. Check that a registered mind's trait changes and clothing decisions still take effect after registration and reload. For v0.15, check that the same versioned package selects the retained DLL. Test each target using its matching AUMF build. Keep separate Player.log captures and patch provenance for each target. Diagnostic fingerprint changes remain visible.

# TACC 1.1.8 with AUMF 1.5.0

Fresh startup and gameplay validation remain pending. Start a fresh game process with TACC 1.1.8 and AUMF 1.5.0. Confirm the handshake, panel, diagnostics, and first-world feature activation. During a single process, reload the same colony and open a different colony. Confirm retained hooks and active clothing automation in each world, including after a load failure. If AUMF reports a restart-required hook failure, end the test and restart the process.

Exercise trait change notifications, ordinary and Thrifty clothing comparisons, equal-mood Expanded Traits ordering, the forbidden loose-equipment switch, and empty-slot urgency with manual policies and opt-outs. Check Quantum and Relay retrieval, completed and cancelled washing, and save/load with clothing policy and item identity preserved. Review the diagnostics on the actual optional dependency versions in use. Core and optional approval fingerprints in 1.1.8 carry forward the 1.1.7 reviewed identities.

---

# TACC 1.1.7: optional dependency approvals — runtime pending

This rebuild adds exact reviewed Expanded Traits 0.1.6 and Quantum Storage 1.3.11 approval entries, retaining Core v0.15.12.3259 approvals and all behavior. The user accepted and published 1.1.6; this rebuilt artifact requires its own startup and acceptance. Core and all three embedded references are unchanged.

User-run checks: fresh startup with the exact final dependency pair; diagnostic clear and combined late patch ordering; clothing/equipment mood and eligibility, manual policies/opt-outs/forbidden and automation settings; Quantum/Relay retrieval; washing completion/cancellation and unavailable or removed targets; save/reload with policies, original object identity and matching reservations preserved. Optional dependency absence remains separately pending where safely supported. Unknown changes must still return after clearing. Workshop publication stays with the user. See COMPATIBILITY-REVIEW-optional-0.1.6-1.3.11.md.

---

# TACC 1.1.6: Core v0.15.12.3259 — runtime pending

This rebuild refreshes reviewed Core identities and records native second-hand mood values -1 ordinary, +1 Thrifty and -3 Fastidious. Gameplay logic and saved state are unchanged. Prior 1.1.5 user acceptance is historical. Launch, fresh diagnostic clear, combined patch ordering, gameplay/save-load acceptance and Workshop publication remain with the user.

Use the retained checklist below with TACC 1.1.6 and today's reviewed dependencies. Pay particular attention to native second-hand mood values, ordinary/Thrifty/mixed clothing, manual policies/opt-outs, forbidden switch, Quantum/Relay retrieval, completed/cancelled washing and pending-operation save/load. Unknown identities and values must still reappear after clearing. See COMPATIBILITY-REVIEW-0.15.12.3259.md.

---

# TACC 1.1.5: rc344 compatibility refresh — runtime pending

Version **1.1.5** refreshes the reviewed references for **Core v0.15.0-rc344.3226** and the exact **Quantum Storage 1.3.10** equipment-routing hooks. It retains AUMF **1.4.0**, the existing trait/equipment resources, earlier optional identities, gameplay behavior and save schema. The current Core/Quantum semantic and binary review is recorded in `COMPATIBILITY-REVIEW-rc344.3226.md`.

Fresh startup, combined runtime patch order, gameplay acceptance and Workshop publication for **1.1.5 remain pending**. The user accepted and published 1.1.4; those historical results do not transfer to this rebuilt DLL. No game launch, gameplay testing or Workshop upload is performed by this maintenance task.

User-run acceptance for the exact installed 1.1.5 DLL:

1. Start a fresh Stardeus process with the reviewed Core, TACC, AUMF and optional mods, then load the colony. Check Player.log for registration, Harmony or TACC errors and confirm the loaded versions.
2. Open Traits & log and clear diagnostics once. The reviewed Core and Quantum identities should be recognized; any unrelated unknown finding must remain unknown. Observe the combined Harmony owners/order after optional bindings have initialized. Optional-dependency-absent execution remains a separate check where safely supported.
3. Exercise ordinary and Thrifty clothing choices, mixed corpse-origin/second-hand/tattered categories, equal-mood fallback, opted-out beings, manual policies/slots and the forbidden-equipment switch. Confirm native eligibility and life-support restrictions still apply.
4. Retrieve clothing from Quantum Storage and a Relay. Complete a wash and interrupt/cancel one; verify item identity, quality, provenance-on-completion and reservation ownership.
5. Save/reload with existing policies, inventory, a pending haul and active washing. Confirm the same items and policies persist without duplication or lost reservations.

The detailed historical behavior scenarios below remain available for regression testing. Their earlier acceptance dates are preserved.

---

# TACC 1.1.4: rc337 build repair and optional compatibility

Version 1.1.4 targets **Core v0.15.0-rc337.3219** and **AUMF 1.4.0**. Core renamed `StorableObjComp.IsHaulingForbidden` to `IsForbidden`; TACC's equipment-search-only override and candidate probe now use the current property. Static comparison reviewed 52 Core traits: Stoic and Wimp are new, Enlightened has changed breakdown thresholds, and the other 49 traits match. The 12 equipment-effect values remain unchanged. The Core trait reference contains only those three reviewed snapshot changes; policy defaults are unchanged. TACC recognizes the exact reviewed Quantum Storage 1.1.12/1.3.0/1.3.5 routing hooks and the exact optional Expanded Traits 0.1.3/0.1.4 definition, Minimalist, and sleep-mood identities. The production build completed with 0 warnings and 0 errors, and the public optional-reference harness passed all 187 assertions.

The automated suite and production source remain repository development data. The curated Workshop package excludes `Tests`, `.vscode`, and generated build outputs.

On **2026-09-23**, the user confirmed: "Validated in-game. Please update documentation as necessary. You can keep the version at `1.1.0`." This accepts the Washing Machine feature build, including the user-approved directional artwork and native Speed and Energy Efficiency Upgrade support, as the local release baseline. Workshop publication has not been reported for 1.1.0. This general acceptance does not claim every scenario below was separately retested.

The **2026-10-19** 1.1.4 build repairs the current Core API break, makes setup failure cleanup transactional, recognizes Quantum Storage 1.3.5, and adds identity-bound optional Expanded Traits 0.1.4 compatibility while retaining the reviewed 0.1.3 path. On **2026-10-19**, the user confirmed: "Validated in-game. TACC 1.1.4 is working and the diagnostic log is clear." This accepts the deployed 1.1.4 build for the reported installation and returns TACC to **maintenance mode**. It does not claim every retained scenario was separately exercised. The **2026-09-24** 1.1.1 build remains the earlier user-confirmed behavior baseline for forbidden loose-equipment pickup, wearer-specific mood ranking, and faster empty-slot acquisition. Items 1 and 6–10 remain retained regression scenarios.

Retained checklist for future maintenance:

1. **Accepted 2026-10-19:** the user confirmed the deployed TACC 1.1.4 build working in game with a clear diagnostic log. For future maintenance, retain startup and diagnostic-clear checks with the reviewed dependencies, plus the Expanded Traits absent-path check. The absent-path and individual regression scenarios were not separately reported in this confirmation. Changed Core or optional-mod identities and behavior must still return as unknown.
2. Complete Storage research. Confirm the Washing Machine appears under Facilities / Comfort, occupies 2×2 tiles, rotates, and costs four titanium plates, one plastic, one glass, one transistor, and three copper wire.
3. Build and power it. Confirm it requests **5 kW only while washing** and its overview distinguishes idle, searching, hauling/waiting, washing, and power problems.
4. Confirm the machine has three upgrade slots and accepts only compatible Core upgrades. Install one Speed Upgrade and confirm the cycle advances 15% faster. Install one Energy Efficiency Upgrade and confirm active demand falls from 5 kW to about 4.35 kW. Test a mixed set, uninstall one module, and save/reload with upgrades installed; Core should restore the same modules and effects without resetting active wash progress.
5. With **Automatic corpse-origin washing** enabled, store an unworn corpse-origin hat, helmet, suit, or clothing item. Confirm an ordinary hauling job takes it to an idle machine.
6. **Accepted 2026-09-24:** a TACC-managed colonist using **Best Available** can select and equip compatible loose equipment carrying the red forbidden marker when **Allow forbidden loose equipment** is enabled. Retain the checks that the marker remains, ordinary hauling still ignores it, and disabling the setting restores Core's exclusion.
7. **Accepted 2026-09-24:** wearer-specific mood ranking works for ordinary managed colonists. Retain the New Uniform versus second-hand Clown Costume scenario to confirm removal of the mood penalty outranks Core's market-value-and-quality result.
8. **Accepted 2026-09-24:** wearer-specific mood ranking works for Thrifty managed colonists. Retain the check that beneficial second-hand clothing beats new clothing when it produces the higher total clothing mood.
9. **Accepted 2026-09-24:** retain the mixed corpse-origin/tattered and equal-mood regression cases. Confirm all three mood categories affect the complete-loadout comparison, equal mood falls back to Core's ordinary value-and-quality result, and manual or policy-restricted candidates remain untouched.
10. **Accepted 2026-09-24:** the user confirmed that managed beings now equip themselves much faster. Retain this regression scenario: give a managed being an empty automatic Hat or Clothing slot while compatible equipment is available and they are busy. Confirm the equipment goal becomes the next personal task. Repeat with a completely naked new being: after Core's grace period it may interrupt ordinary work to obtain available clothing. Confirm upgrades to already-filled slots wait for a normal break, and manual slots never gain urgency.
11. Disable automatic washing before adding another eligible stored item. Confirm no new automatic order is created. Existing work may finish. Re-enable the setting and confirm searching resumes.
12. Select one loose corpse-origin clothing item and choose **Wash**. Repeat with a mixed multi-selection containing eligible clothing, ordinary clothing, and a non-clothing object. Confirm eligible items queue up to available idle-machine capacity and the rest are ignored.
13. After a completed cycle, confirm the tooltip changes from **Taken from the dead** to **Second-hand**, item quality is unchanged, and tattered/other unrelated flags are preserved.
14. Confirm worn clothing, reserved/unavailable items, ordinary second-hand clothing, and weapons cannot be washed.
15. Save and reload once while a haul is pending and once during washing. Confirm the exact item and progress recover without duplication. Remove a loaded machine and confirm the clothing is returned without changing origin; relocate one and confirm its loaded item and progress follow it.
16. Review Player.log for TACC errors, failed goals, duplicate items, or lost reservations. Exercise a power loss and unreachable input once to confirm ordinary Core recovery behavior.

## Prior 1.0.2 acceptance and maintenance checks

## rc296.3172 compatibility update: accepted and published

The 2026-09-19 review passes **70 automated checks** and clean Release/test builds. Both reported assembly findings are reproduced against the published 1.0.1 reference and resolved by the reviewed 1.0.2 reference in the isolated comparison. All 50 traits and 12 equipment values retain their validated reference contents.

On **2026-09-19**, the user confirmed: "Validated. Uploaded to Workshop. We can go back to maintenance mode. :)" This provides in-game acceptance and user-reported Workshop publication of **1.0.2**. It was the accepted published baseline before the 1.1.0 feature build. This does not claim that every individual maintenance scenario was separately retested.

Retained checklist for future changes:

1. Fully restart Stardeus with TACC **1.0.2** and AUMF **1.4.0**, then load the colony.
2. Open **Traits & log**. The header should identify **v0.15.0-rc296.3172** and show the same clothing mood values.
3. Click **Clear diagnostic log**. The two reviewed Game.dll/Game.Constants.dll findings should stay cleared. Zero current findings is expected for the reviewed build and values with no additional relevant external patches.
4. Confirm existing policies and opt-outs remain in place. Other unknown definitions, changed values, different Core builds, or inspected external patches must continue to return after clearing.

These checks are retained for future maintenance. Prior accepted releases and additional maintenance checklists follow.

## rc294.3170 compatibility update: accepted

The 2026-09-17 review passes **69 automated checks** and clean Release/test builds. The supplied four findings are reproduced against the old reference and resolved by the reviewed 1.0.1 reference in the isolated runner. This does not substitute for the running game's Harmony scan.

On **2026-09-17**, the user confirmed: "And clear. Update validated." The supplied in-game screenshot identifies **v0.15.0-rc294.3170** and shows **0 current unvalidated findings** after clearing. TACC **1.0.1** is accepted as the current compatibility baseline. This records the user's validation and observed diagnostic result; it does not claim every maintenance scenario below was separately retested.

Retained checklist for future changes:

1. Fully restart Stardeus with TACC **1.0.1** and AUMF **1.4.0**, then load the colony.
2. Open **Traits & log**. The reference header should identify **v0.15.0-rc294.3170**, with the same clothing mood values as before.
3. Click **Clear diagnostic log**. The two reviewed assembly findings and the two trade-price findings should stay cleared. Zero current findings is expected for this exact reviewed Core and unchanged values with no additional relevant external patches.
4. Confirm existing policies and individual opt-outs remain in place. Any additional unknown definitions, changed values, different Core build, or inspected external patches must still return after clearing.

The trade values are price multipliers, so no new trait/mood row or clothing-policy rule is introduced. The earlier accepted gameplay baseline is recorded below.

## Accepted 1.0.0 baseline

On **2026-09-06**, the user confirmed the 0.1.3 balance update working: "And we're clean. Everything checks out." The supplied in-game screenshot shows the rc283.3153 reference values, **0 current unvalidated findings**, and the functioning Traits & log panel. That accepted behavior is promoted to **1.0.0** with release metadata, documentation, and artwork updates. Policy logic, validation references, and save schema are unchanged.

The rc283.3153 review passed 64 automated checks and a build with 0 warnings/errors. The supplied log's 34 findings were accounted for against the installed definitions and compiled Core. The following checklists are retained for future maintenance; general user acceptance does not record each step as separately retested.

## Balance regression checklist

1. Confirm the current TACC release loads with AUMF 1.4.0. The Traits & log tab should identify rc296.3172, show Thrifty corpse-origin -3, and describe separate category effects.
2. Current findings for the reviewed Core/Constants DLLs, removed constants, and new mood tunables should be gone. The 17 `IsUsed` trait warnings should not return during ordinary play. Old entries can remain under History until cleared.
3. Click **Clear diagnostic log**. Those reviewed findings should stay cleared; any additional unreviewed definitions, values, or external patches should return as usual. Zero current findings is expected for the reviewed Core definitions with no additional relevant changes or external patches.
4. Confirm existing per-being policy settings and opt-outs remain in place. If observing the original Thrifty example, two second-hand items and one corpse-origin item yield +4 and -3 independently before Optimist/Pessimist; old mood entries may take time to expire.

The automated tests use isolated data and do not modify an actual colony. Gameplay timing, visual layout, and the running game's patch scan remain separate from compiled/build verification.

## AUMF 1.4.0 regression checklist

The installed AUMF API/theme documentation records prior successful TACC theme testing. TACC 1.0.2 retains the same tab, managed-scrollbar, and native-widget calls. Use the current build when these checks are needed after future changes:

1. Fully restart with AUMF 1.4.0 and the current TACC release. Confirm TACC opens and has no framework-version mismatch warning or new TACC/AUMF error.
2. Switch game themes with TACC open, then close and reopen it. Verify tab selection, hover/disabled readability, diagnostic and colonist scrollbars, scroll position, and search/input focus.
3. Confirm current clothing policies and unresolved diagnostic entries persist. A future unreviewed Core build should be reported; an AUMF update alone does not validate it.

## Diagnostic regression checklist

The user confirmed 0.1.0 working on 2026-09-05. The 0.1.1 diagnostic update passed 56 automated checks and a clean Release build. The accepted 0.1.3 update extends those checks to 64 and provides the clean in-game result recorded above. These unresolved-finding scenarios remain useful for future diagnostic changes:

1. Open **Traits & log**. Current unknown/changed traits or equipment-effect findings should be explicitly marked unknown/unvalidated, above older history.
2. With an unresolved finding present, click **Clear diagnostic log** while paused. The finding should immediately return. Repeat the clear and confirm it returns again.
3. Let the game advance through multiple one-minute diagnostic checks. The finding should stay visible without a new identical Player.log entry every minute. Save/reload: it should still be flagged and reported again without accumulating duplicate history copies.
4. Copy the log. It should identify current unvalidated findings separately from history and include the disclaimer. With no differences from the validated references, clearing should show zero current findings.

No save editing or test traits are required in a real colony. Automated tests supply synthetic unknowns and changed values in an isolated test process. A mod change that disappears or returns to the checked value should leave the current list; its prior warning may remain under history.

## Existing policy regression checklist

These are the original 0.1.0 checks, retained for future changes. The user's general acceptance does not record each item separately.

1. Fully restart Stardeus. Confirm TACC loads and no TACC/AUMF registration or patch errors appear in Player.log.
2. Click the clothing top-bar icon. Check all three tabs, panel resizing, scrolling, search, the log disclaimer, and Copy diagnostic log.
3. Inspect a Thrifty colonist's non-manual worn slots: second-hand allowed, corpse-origin forbidden, minimum strictly above the tattered cutoff unless an existing range conflicts.
4. Inspect an ordinary and a Fastidious colonist: both ownership restrictions enabled and tatters excluded. Check that an existing stricter quality limit and item/color choices remain intact.
5. Inspect a robot mind without mental health: existing policies retained with no extra mood restrictions. A human mind in a humanoid robot body should follow its mental-health/trait profile.
6. Watch existing bad clothing: it should follow Core's configured replacement action. Confirm needed life-support equipment is protected by Core, and suitable replacements are found through native equipment jobs.
7. Opt a being out, then back in. Edit one individual policy through Core and confirm TACC pauses that being instead of reversing the edit.
8. Save/reload and verify settings, opt-outs, prior-policy restoration, and log history persist. Turning TACC off should restore unchanged TACC-owned policies.
9. When traits change, a colonist joins, or a mind transfers, check that the appropriate profile is applied and relevant diagnostic entries appear without repeated unchanged-entry spam.

The measured initial policy-pass time is in Player.log and on the Policies tab. Do not use the separate automated planner tests as a claim about actual game startup time.
