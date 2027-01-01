# Auto Hauling: v0.15 and v1.0 validation

Use disposable saves and keep the original saves untouched. Test v0.15 using a
v0.15 save copy. Test v1.0 using a different copy migrated by v1.0, or a new v1.0
save. Do not open a v1.0-written save in v0.15. The player controls Steam branch
switches, game sessions and Workshop publication.

## Per-version evidence

| Target | Reference build | Selected mod library | Fresh candidate gameplay |
| --- | --- | --- | --- |
| v0.15 | 0.15.27.3277 archived references | `0.15/Libraries/AutoHauling.dll` | Pending |
| v1.0 | 1.0.0-rc20.3293 installed references | `1.0/Libraries/AutoHauling.dll` | Pending |

Both production builds completed with zero warnings or errors. Against each
target, the compatibility harness passed 387 assertions and the process-hook
harness passed 88 assertions across 13 isolated cases. The portable package and
loader-contract model passed 11 cases; it does not execute Core's loader. These
results apply to the 1.2.2 candidate and the reference builds listed above.

Build/reference checks and instruction replay do not establish real dispatch,
inventory preservation, complete world transitions or save safety. Historical
1.2.1 acceptance and a menu load do not validate the new dual-version package.
Recheck the current game, selected DLL, AUMF and optional integrations for every
session. A newer game build invalidates affected prior evidence until reviewed.

## Short v0.15 checklist

1. Start the selected v0.15 build with AUMF and open the disposable save. Confirm
   the log selects `0.15/Libraries/AutoHauling.dll`, Controls opens and AUMF is
   ready. A new save starts with cargo automation and Hive priority off.
2. Enable cargo automation with reachable, compatible storage and a few loose
   items. After a scan, expect normal Core Store tasks and ordinary hauling.
   Disable one item/category and confirm it is skipped. Existing goals,
   reservations, forbidden/unreachable items, beings and protected quality
   items retain their existing boundaries. Restore the test settings afterward.
3. Test the manual Allow Forbidden button and assigned shortcut on expendable
   cargo. Each deliberately removes loose Forbidden flags once. The warning
   still applies: other native processes and mods may then use those items.
4. With fueled Hives, eligible fuel and ordinary work available, compare Hive
   priority off/on. When on, the next choice prefers an eligible self/peer
   refill; blocked refills allow normal work. Active jobs continue. An empty
   Hive needs another working Hive or a crew hauler.
5. Save/reload, then load a second disposable save and return. Check cargo,
   category/item, stale-refresh and Hive preferences; panel/shortcut behavior;
   existing tasks and failure history. Expect retained-hook and world-readiness
   confirmations after further world initialization.

## Short v1.0 checklist

1. Start the selected v1.0 build with AUMF and the separate disposable save.
   Confirm the log selects `1.0/Libraries/AutoHauling.dll`, rather than falling
   back to v0.15/root. Open Controls and check the framework/quality notices.
2. Repeat the small cargo/category/manual-button/shortcut tests above. Include
   cargo whose route or destination is restricted by native v1.0 movement and
   storage rules; Auto Hauling must preserve those refusals.
3. Repeat Hive priority off/on with self and peer refills, blocked-refill
   fallback and an already-active job. Expect the same optional ranking while
   Core continues to own eligibility, claims, execution and completion.
4. Save/reload and switch between the two v1.0 test saves. Check preference,
   task/failure-history persistence, UI/shortcut operation and retained/ready
   confirmations. Do not round-trip those saves back into v0.15.

## Focused follow-up on each version

- In a disposable save, leave a compatible ordinary Store task continuously
  unassigned in Bidding for more than two in-game days, outside Hive service.
  With master automation/stale refresh on, expect safe cancellation/requeue
  and preserved priority. Assigned, active, failed, priority-zero and
  restricted-worker goals must not be refreshed.
- If a native haul fails, check Failures for the native reason and linked
  location/being when provided. Interruptions/cancellations are not failures.
  Routine hauling failures stay in the in-game history, limited to 50 records.
- With IR present, compare a quality object held by IR with one it releases;
  PRU-held parts remain protected too. Without IR, expect the red quality-lane
  notice while non-quality cargo still works. Use a separate content-safe test
  save for dependency-absent checks; do not remove required content from an
  original colony. These checks do not change either companion mod's settings.

## Capture before switching branches

Before restarting or switching Steam branches, preserve that session's
`Player.log` and any relevant `Player-prev.log` with the exact game build,
mod version, selected DLL path and list of enabled dependencies. Record the
actions/expected results actually exercised. Auto Hauling has no JSON patches;
retain relevant dependency `Patched` provenance only if investigating a shared
definition. Keep saves and raw logs private. Hook membership/ready messages do
not measure memory or FPS, and other mods may rebuild shared Harmony wrappers.
