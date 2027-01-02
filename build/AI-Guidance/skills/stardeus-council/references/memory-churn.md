# Memory churn and reload lifecycle review

Read this when investigating Stardeus memory churn, reload growth, allocation pressure or retained Harmony replacement history. Apply the live AGENTS.md and current user scope. Investigation is read-only; this reference does not authorize a fix, diagnostic installation, game control, save/settings changes or publication.

## Establish what is growing

- Verify current Core, Harmony, relevant mod DLL/source identities and diagnostic session. Historical versions and results are navigation aids, not current compatibility proof.
- Distinguish allocation rate, approximate managed-used memory, managed heap capacity, Unity allocated/reserved memory, process private memory and working set. Capacity growth or an eventual plateau alone does not establish a leak or its absence. A used-memory sample is not a reachable-root census.
- For Harmony evidence, distinguish current patch membership, retained replacement history and the wider generated/JIT inventory. Registered replacement MethodInfo counts are not object sizes or mod-exclusive bytes. Verify the installed Harmony retention/update mechanism rather than assuming another version behaves identically.
- Separate observation from attribution. An owner membership transition identifies whose membership changed; shared wrappers may include several mods. Keep unchanged-owner-set or otherwise ambiguous initiators unassigned unless additional evidence resolves them. Do not distribute global memory growth in proportion to registration counts.

## Select proportionate diagnostics

Use existing bounded evidence where sufficient. Match the scenario: early-load slowdown needs early sampling; reload retention needs repeated world transitions; steady allocation pressure needs an appropriate steady workload. Do not impose a long scan on every request.

For a controlled comparison, record exact candidate/dependency identities, compatible save bytes, content/configuration coverage, warm-up, speed/focus, action/settling windows, user deviations and session boundaries. Preserve dependencies and recovery saves. Disabling required content and reusing the same save is not a valid native-only control.

Use idle/reload controls where relevant, natural collection and separate used/capacity/process measurements. Account for observer work, including reload-only hashing/snapshots that idle does not cancel. Check dropped events, callback errors, limits and incomplete records. Do not force GC, clear Harmony private dictionaries or remove another owner's hooks to obtain a better result.

## Trace the owner's complete lifecycle

Inspect installation, initialization failure, world loading/readiness, normal unload and shutdown. Include PatchAll, manual/optional registrations, every owner ID, and multiple hook groups sharing an owner. Reconcile captured original identities with actual targets; a declaration count can omit dynamic integration hooks. Inspect both installation and removal: unpatching can itself generate retained replacements.

Identify separately:

- Process code/bindings versus world objects, operations, reservations and caches.
- Hook-installed state, current compatibility and a world being armed/ready.
- Exact-world listeners, clock callbacks, delayed closures, thread scopes and generation epochs.
- Argument/instance world resolution, background/prepared worlds, and callbacks from a disposed or superseded world.
- Other owners on shared targets, priorities, before/after directives and insertion-order ties. Captures without ordering metadata cannot certify ordering.

## Evaluate a lifecycle repair only when supported

If avoidable per-world remove/reinstall is established, consider successful process-idempotent installation with separate world binding/reset. Do not merely delete Unload or UnpatchAll. Some hooks legitimately require another lifecycle; retain a no-change or alternative outcome when appropriate.

For a persistent-hook candidate:

- Commit installation success only after its transaction succeeds. Repeated successful setup should validate retained hooks without recreating wrappers. Preserve safe partial-install rollback and cleanup-unconfirmed refusal; avoid endless failed-install churn.
- Preserve owner separation. Where optional hooks share an owner, roll back their exact methods rather than unrelated established functionality. Keep process installation flags/bindings separate from world-reset flags so optional hooks are not duplicated after reload.
- Keep method-specific native-content/signature checks, foreign-hook compatibility refusal and native fallback. Follow the AGENTS.md guard rule: no DLL/MVID/token/version/offset or whole-method hash gates. Installed does not mean compatible or active. Do not update fingerprints solely to make a guard pass.
- Resolve the proper world from the actual call. Inactive, failed and unloaded contexts must fall through safely. Where only a current-world fallback exists, verify identity and eligibility; do not assume reused object IDs identify the same record.
- Preserve world cleanup: release only owned work/reservations through existing native paths, remove listeners, clear topology/indexes and invalidate scopes. Release old A work before forgetting A; unloading or receiving late callbacks from A must not clear or rebind B. Preserve balanced finalizers and native exceptions. Cleanup failures must not leave persistent hooks armed against a dead world.
- Preserve inventories, object identity, native reservations, player orders and save formats. Review actual shared-target semantics: stable hook lifetime can change equal-priority ordering even when priorities are unchanged.

## Validate and report distinct outcomes

Choose focused actual-code tests for the changed lifecycle: first/repeated installation, partial failure/refusal, no-world/failed load, same/different save, late old-world unload, callbacks/scopes/exceptions, optional integration and shared-order interactions. State what substitutes or fixtures do not execute. Preserve targeted inventory/reservation/save-load and native-fallback scenarios; a build or quiet log is not gameplay proof.

Confirm the exact installed candidate in a fresh user-started process. Observe first installation followed by retained hooks on reload, plus explicit optimization activation after readiness where applicable. A temporary waiting/strict state during initialization can be expected if it is followed by successful revalidation and arming. Hook presence or absence of errors alone does not prove activation.

Verify bounded setup/arming confirmation calls in the compiled release DLL. Conditional logging such as D.Log can be omitted by the compiler. Use an appropriate release-visible information path; isolate logging failures and avoid per-query/tick telemetry. Do not enable a whole debug build just to obtain these messages.

Keep these results separate: source review; build/binary checks; fixture tests; fresh startup; hook retention; optimization arming; exercised gameplay/save safety; churn measurements; memory/FPS measurements. Changed binaries invalidate affected runtime evidence, even when the change is only logging.

Respect the user's capture schedule. If they defer the combined capture until all reported owners are fixed, complete authorized per-owner review/build/focused startup-reload checks and retain the memory comparison as pending; do not require a long capture after every owner. A later matched collection-wide capture can assess combined behavior, not automatically allocate saved bytes among owners. Other mods may still rebuild wrappers containing a fixed mod's hooks.

## Quantum Storage reference case

On 2026-11-28, a local Quantum Storage 1.3.12 candidate demonstrated retained hooks and explicit Nanobot advisory activation after fresh loading/reloading. Earlier controlled evidence conservatively attributed 254 owner-transition registrations per reload. The candidate showed initial owner additions of 58/66/2/1 with no subsequent owner removals/additions in the observed startup/reload session. Other owners still rebuilt shared wrappers. Memory savings and broad gameplay safety were not established by that result.

Two optional TACC hooks under the main owner explained the difference between 56 declared targets and 58 captured originals. Their installation flags initially belonged to world cleanup and also needed separation. Release-stripped confirmation logging was corrected and checked in the compiled DLL before the next successful runtime confirmation.

Where available, inspect the local `fix/quantum-hook-lifecycle-local` branch: lifecycle commit `71cf0a11dc7033c33e1aa4bacaceca718ec2aef2`, logging correction `173c12d`. Relevant examples are ProcessHookLifecycle, ProcessHarmonyCensus, QuantumLifecycleStatus and the individual systems' initialization/unload code. Locate the current worktree through Git, verify identities, and adapt to the target mod; these local examples are optional references, not a required dependency, published release or universal compatibility approval.
