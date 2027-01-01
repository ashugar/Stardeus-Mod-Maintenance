# Dual-version validation and test checklist

The package release is Intelligent Recycling 1.5.4. Workshop ID 3775577154,
save schema 15 and read-only API contract 1 are preserved.

| Evidence | v0.15 | v1.0 |
| --- | --- | --- |
| Examined game | Preserved v0.15.28.3278 reference snapshot | Installed v1.0.0-rc20.3293 |
| Effective DLL | 0.15/Libraries/IntelligentRecycling.dll | 1.0/Libraries/IntelligentRecycling.dll |
| Dependency | Exact preserved AUMF 1.5.0 reference | Installed AUMF 1.5.0 |
| Compilation | Passed, zero warnings/errors | Passed, zero warnings/errors |
| Startup with new DLL | Pending | Pending |
| Affected gameplay | Pending | Pending |
| Save/reload with new DLL | Pending | Pending |

The earlier rc18 menu review and v0.15.27 session are historical evidence.
They do not establish behavior of these new libraries. The package shares root
artwork and documentation and has no JSON patches or definition overrides.
There is one root manifest and no DLLFiles selection override. Complete version
Libraries folders prevent v1.0 falling back to the v0.15 binary.

## Behavior reviewed

The native task paths remain responsible for worker eligibility, reservations,
movement and processing. Existing quality, equipment, stored/carried/forbidden
and player-order protections remain in place. Dead Crawlers, harvested corpses,
event-object cleanup and opt-in lost Shuttle replacement retain their separate
controls. Independent disposal safety hooks still run before framework registration.
Event and processor UI hooks retain their active-instance/world checks.

v1.0 removed Alien Datoid research. Its old-named craftable now produces Quantum
Datoids from other materials, and Egg Shell has another use. The v1.0 library
therefore omits the obsolete research reminder and its egg-disposal hold.
It preserves the saved reminder status for a later v0.15 load. The v0.15
library retains the original reminder, including pending decisions.

## Disposable saves

Make independent disposable copies for each game version. Keep the originals
outside the test path. Do not use a v1.0-written save as evidence of backward
save compatibility. Save rollback and mod-file rollback are separate operations.

## v0.15 session

1. Load the disposable v0.15 save. Confirm IR 1.5.4 and AUMF 1.5.0 load, the
   panel opens, and Automation initialized appears in Player.log.
2. Change each quality threshold in IR and a compatible processor. Expect both
   directions and peer processors to agree, including the organic processor tab.
3. Compare eligible loose parts/equipment with forbidden, stored, carried,
   reserved and manually ordered controls. Expect only eligible native work.
   Check second-hand/dead-owner controls, weapon checklist visibility, saved
   selections and Follow quality threshold above and below the cutoff.
4. On disposable bodies, leave one removable part, then remove it. Expect no
   corpse order before removal and native disposal afterward for enabled body
   families. Include a welded Brain/Core and a protected loose mind part.
5. Enable egg disposal and make Alien Datoid research available. Expect the
   reminder to hold new egg orders until the setting is reviewed or kept.
   Save/reload a pending decision and an acknowledged decision.
6. Exercise opened capsules, a landed Hullpiercer, ready Stasis/Breach pods and
   dead Crawlers. Active/protected states must keep their native protections.
   Test lost Shuttle replacement only on a sacrificial save, with opt-in enabled;
   expect native deconstruction/reconstruction and real material use.
7. Save/reload, then load another disposable world and reopen processor/panel UI.
   Expect settings persistence, active automation and inert callbacks from the
   prior world. If PRU is enabled, verify its owned items are excluded.

## v1.0 session

Repeat the panel, thresholds, selection, protection, corpse, event-object and
world-transition checks above on a disposable v1.0 save. For eggs, enable disposal
with a preserved legacy Pending reminder record if available. Expect no obsolete
Alien Datoid popup or research hold, while normal egg and native safety rules
still apply. Save/reload and verify egg settings and selected weapons persist.
When an IR disposal order is cancelled, respect Core's resulting Forbidden state;
confirm IR does not clear it or immediately requeue the protected object.

## Before switching branches

Close the test session yourself and preserve Player.log for that exact version,
the enabled-mod list, effective Libraries path, IR/AUMF version markers and
relevant Patched provenance if present. Record the checklist steps actually
exercised, expected versus observed results and the disposable save used.
Capture missing-member, Harmony, process-hook and repeated tick errors, including
surrounding lines. Preserve a post-test disposable save separately. Ask this
chat to recheck those exact session artifacts before switching or overwriting
the log. Gameplay and save/reload remain pending until those sessions occur.
