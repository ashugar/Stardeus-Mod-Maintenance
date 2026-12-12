# Phase 11 — Code and resource cleanup

Status: **deferred by the user**, 4 December 2026. Cleanup remains deferred in SWO **0.5.0**. This document records future work; it does not authorize or claim a new cleanup implementation.

## Why this remains on the roadmap

The user-operated controlled reload captures showed substantial improvement after updates across the installed mod collection. Retained Harmony replacement-history growth fell from 792 to 196 entries per reload, while idle-adjusted process-private growth across ten reloads fell from 686.13 to 378.06 MiB in the compared captures. These are collection-level historical observations, not memory-byte attribution to SWO or a guaranteed result on another setup.

The user judged the remaining work insufficient to justify continuing at that time. Residual reload growth and shutdown texture-cleanup messages remain investigation topics. No SWO texture/resource cleanup fix has been applied, and there is no established claim that all remaining process growth is a leak.

## Investigation and repair boundaries

1. Re-establish the exact game, Core, SWO and relevant dependency builds before investigating. Keep historical capture results distinct from the current installation.
2. Distinguish generated Harmony method/history counts, live retained objects, managed heap capacity/reserved memory, native allocations, GPU resources and total process memory. A method count does not establish how many memory bytes an owner retains.
3. Trace the actual creator, owner, consumers and disposal lifetime of suspect textures, sprites, covers and caches. Core-owned and shared resources must remain valid for other consumers.
4. Investigate save reload, menu transitions, repeated cover opening and shutdown separately. A warning at shutdown does not by itself demonstrate ongoing in-game growth or identify a responsible mod.
5. Propose the smallest owner-scoped change supported by evidence. Review stale-world references, optional dependencies, failure paths, repeated reload, partial initialization and shared-hook membership before implementation.
6. Avoid broad cache purges, speculative texture destruction or forced garbage collection as substitutes for ownership analysis. Preserve native behavior, player choices, saves and other mods' resources.
7. After a separately authorized repair, build and inspect the exact candidate, run focused tests, retain a rollback and compare controlled before/after captures. Actual startup, gameplay and save/load remain separate acceptance stages.

## Existing lifecycle work to preserve

SWO's build-menu/headwear process-hook integration was migrated to AUMF 1.5.0 in 0.4.75. Later combat-droid hooks use their documented guarded lifetimes. These completed changes must not be described as a universal texture-cleanup fix or assumed suitable for every feature. Population and tutorial-stasis lifecycles were separate scopes.

No new cleanup timers, world-wide resource sweeps, save migration or publication step is included in the current documentation update. Further investigation or implementation waits for the user's instruction.

See [current status](CURRENT-STATUS.md), [asset review](PHASE10-ASSET-REVIEW.md) and the [full roadmap](ROADMAP.md).
