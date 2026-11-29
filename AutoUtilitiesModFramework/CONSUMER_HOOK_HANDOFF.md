# Consumer-owner handoff: optional AUMF process hooks

## Scope and readiness

AUMF 1.5.0 introduces `ProcessHookGroups` through
`AutoUtilitiesApi.EnsureProcessHooks(ProcessHookGroup)`. This handoff describes
adoption work; it is not permission to modify a consumer without its owner's
approval. No consumer was migrated as part of the framework change.

Read [PROCESS_HOOKS.md](PROCESS_HOOKS.md) for the authoritative contract, supported
kinds, ownership/collision rules, failure states and sample usage. The feature is
for explicit process-lifetime hook groups, not arbitrary global Harmony control.
Do not remove a consumer's entire `Unload` or assume every hook should persist.

The user confirmed widget/panel opening on AUMF 1.5.0 on 2026-11-28. This closes
that UI-opening validation stage only. The process-hook helper remains a consumer
integration candidate, not evidence that any consumer's hook lifecycle, gameplay,
save safety or memory benefit has been validated. Before adoption, verify
the exact installed AUMF artifact, current Core/Harmony and the consumer's current
source/DLL identity. Prior diagnostic captures apply to their captured builds.

## Compatibility-notice checklist (2026-11-28)

The user's two screenshots show installed AUMF **1.5.0** and the following 16
consumers, each declaring **Tested AUMF 1.4.0**. This is a dated owner-chat tracking
list, not proof of failure or a requirement for every consumer to adopt process
hooks. Versions below are the consumer versions shown in the screenshots.

- [ ] Aggressive Auto Connect Upgrade - 1.2.2
- [ ] Auto Factory - 1.5.5
- [ ] Auto Hauling - 1.2.0
- [ ] Bot Auto Hack - 1.1.1
- [ ] Colonist And Bots Auto Upgrade (CARAU) - 1.2.0
- [ ] Improved Ship Pathing - 0.1.2
- [ ] Intelligent Recycling - 1.5.2
- [ ] Missile Overhaul - 0.4.0
- [ ] Part Restoration Unit - 1.1.3
- [ ] Planning Overhaul - 1.1.1
- [ ] Reconnect Teleporter Connections - 1.1.2
- [ ] Stock Market Auto-Investor - 0.1.0
- [ ] Super Cleaning - 1.0.4
- [ ] Tractor Beam Auto Connect - 1.2.2
- [ ] Tractor Beam Overhaul - 1.1.1
- [ ] Trait and Clothing Compatibility Mod (TACC) - 1.1.7

Each owner should review and validate the consumer's actual AUMF usage before
updating its tested-framework declaration; do not change that declaration merely
to silence the notice. Use the audit routing below to decide whether process-hook
adoption is relevant. Existing same-major consumers can retain their older stable
features without adopting the new helper. Consumer files remain unchanged by this
framework documentation closeout.

## Work for the consumer's chat

1. Read the applicable project instructions. Keep other consumers/Core read-only.
   Inventory all install/removal paths, owner IDs and normal/manual/optional groups.
   Prefer native signals where timing and semantics are genuinely equivalent.
2. Decide which groups are safe to retain. Review behavior during no-world,
   partial initialization, failed load, teardown and world transitions. Prefixes,
   finalizers and transpilers must be safe during partial group installation;
   the helper cannot supply multi-target atomicity or a universal inactive flag.
3. Keep existing owner IDs, exact target overloads, patch methods, priority and
   before/after relationships. Replace suitable installation paths with explicit
   immutable descriptors; there is no automatic `PatchAll` translation. One kind
   per original per group is supported. Separate groups sharing an owner must
   have disjoint original/patch-method pairs. Never adopt pre-existing copies.
4. Retain independent signature/IL/content/foreign-hook compatibility checks and
   native fallback. Separate hook-installed state from current compatibility and
   current-world readiness. Do not retain world-capturing process callbacks.
5. Preserve world cleanup: disarm, release owned native work, detach listeners,
   invalidate scopes and clear old world records. Remove only the now-obsolete
   unpatch/reset operations for reviewed persistent groups. Late old-world work
   must not alter the new world. Preserve safety paths independent of AUMF where
   required by the consumer's design.
6. Reference AUMF externally (`Private=False`), declare the dependency and tested
   1.5.0 feature level through the four-argument handshake. Do not bundle AUMF.
   Existing consumers staying on older features need no migration solely because
   this helper exists. Existing same-major version warnings are not hook failure.
7. Respect structured failures. After any failed mutation, stop the affected test
   and restart; metadata cleanup does not guarantee restored executable code.
   Never add a fallback direct `PatchAll`, automatic retry, foreign-owner cleanup,
   private Harmony-history clearing or forced GC.
8. Build and inspect the resulting consumer DLL, then perform focused actual-code
   and fresh-game tests. Validate hooks are retained **and the feature is active**,
   not merely that the log is quiet. Preserve user-controlled game launch and
   the chosen timing of any later combined capture. Report exact artifacts,
   tested scenarios, remaining gaps, rollback and publication separately.

## Read-only audit routing (2026-11-28)

The supplied historical handoff listed 23 mods / 30 owner IDs. Eleven listed mods
currently declare and reference AUMF; their inspected binaries directly install
and remove their own hooks, not through AUMF. Every **adopting** consumer needs an
initial review, migration and tests. This list is not approval that all are safe
to migrate, nor proof that every historical issue remains present today.

| Existing AUMF consumer in the handoff | Review focus |
| --- | --- |
| Auto Hauling | Bounded candidate: one ranking transpiler with argument-world checks. Preserve signature/IL refusal, native fallback and shared Nanobot ordering. |
| Intelligent Recycling | Separate event hooks from already-persistent corpse-safety hooks. Review static active-instance/ID routing; preserve safety independent of AUMF registration. |
| CARAU (Colonist And Bots Auto Upgrade) | Surgery tracking uses reference identities, while conversion/hack routing needs explicit world review. Preserve operation tracking, updater and cleanup. |
| Planning Overhaul | Review UI/tool/plan lifetimes, cancellation and world teardown. |
| Missile Overhaul | Review targeting/flight/ship state and all inactive/failure paths. |
| Trait and Clothing Compatibility | Review optional integration guards, equipment notifications and shared ordering. |
| Part Restoration Unit | Review native work/reservations, queued work and Nanobot target ordering. |
| Tractor Beam Overhaul | Review trajectory scopes, native movement and world ownership. |
| Bot Auto Hack | Review hack/conversion safety and shared targets with CARAU. |
| Aggressive Auto Connect Upgrade | Review lights-out recovery and native work ownership. |
| Improved Ship Pathing | Review ship/world readiness and pathing fallback. |

The last eight rows are owner-review prompts, not completed semantic audits. The
deeper representative lifecycle review covered Auto Hauling, Intelligent Recycling
and CARAU. Four of the listed consumers currently use AUMF only for its handshake:
Missile Overhaul, Part Restoration Unit, Tractor Beam Overhaul and Improved Ship
Pathing. Merely being registered does not delegate their hooks to the framework.

Five additional installed AUMF consumers were not listed as churn contributors:
Auto Factory, Reconnect Teleporter Connections, Stock Market Auto Investor,
Super Cleaning and Tractor Beam Auto Connect. Do not migrate them merely because
they use AUMF; preserve their existing functionality.

Twelve listed mods do not currently depend on AUMF: Quantum Storage, Local Log,
Optimization Mod, Skill Cap Mod, Star Wars Overhaul, Auto Mind Transfer,
Prosthetics & Androids Expanded, Remember Facility Upgrades, Quest Request Preview,
Market Balancing, Marriage Achievement Tracker and Scrollable Research Cards.
Adding a dependency is their owners' decision; an owner-local reviewed helper or
a legitimate per-world lifecycle may be appropriate instead.

Quantum Storage and Local Log DLLs changed after the supplied capture; do not
reuse their original churn counts as current residual counts or rework corrected
implementations solely for uniformity. The recorded registration counts do not
assign exclusive memory bytes to individual mods. No memory/FPS saving is claimed
by shipping this unused framework capability.
