# Part Restoration Unit

Part Restoration Unit adds a Tier 3 automated facility for restoring the
Condition of detached biological and robotic body parts.

Version 1.1.4 integrates Auto Utilities Mod Framework 1.5.0 process hook groups
for Nanobot delivery. Hook membership persists across world loads while delivery
state, listeners, reservations, and readiness remain specific to the owning world.

## Operation

Part Restoration remains Tier 3 and requires Medical Care and Maintenance.
Its base research cost is 6 Biotic, 4 Synthetic, and 2 High-Tech datoids
(weighted cost 56), placing this specialized facility near the entry cost of
native Tier 3 research while respecting both prerequisite cost comparisons.

1. Research **Part Restoration** after **Medical Care** and **Maintenance**.
2. Build a **Part Restoration Unit** from the Facilities menu.
3. Store damaged detached body parts in any object storage. A powered idle
   unit with **Automatic Intake** enabled will queue the first eligible stored
   part automatically.

You can also select one or more loose damaged body parts and choose **Repair**
using the green Health icon, immediately after Dispose.

For a mixed multi-selection, the Repair action counts and processes only body
parts. Other selected objects are ignored. Each eligible part is assigned to a
currently idle unit, so a batch can start as many simultaneous repairs as there
are available units.

The selected physical part is reserved, delivered by an ordinary hauler or an
available Nanobot Hive, repaired while the machine has power, and ejected at
the output. The unit does not use an operator and grants no experience.

Automatic retrieval checks only while at least one enabled, powered unit is
idle, walks Core's authoritative object records once, and stops as soon as each
idle unit has one eligible stored part. It does not build or retain a full
candidate list. Searches run quickly while work is available and back off after
an empty search; completing a repair requests another search immediately.

## Nanobot Hive delivery

When the Nanobot **Hauling** job is enabled, a working Hive can take an
unassigned PRU delivery if the Hive can reach both the part and the unit. This
works for queued parts that begin loose or inside ordinary object storage and
uses Core's authoritative reservation, unstore, carrier, and device-loading
states throughout the trip.

Nanobot delivery is one-way: Hives move waiting inputs into the PRU but never
extract completed parts. The exact in-flight delivery is preserved across a
save and reload. If no suitable Hive is available, the original repair goal
remains available to ordinary haulers.

The building's native Overview tab provides a saved per-unit **Automatic
Intake** toggle and an automatic-intake filter for **Biological and robotic**,
**Biological only**, or **Robotic only** parts. These controls affect only
future automatic orders; manual Repair orders ignore the filter, and work
already waiting or loaded continues normally.

The Overview also reports whether the unit is searching, has no eligible
stored parts, is waiting for a hauler, is repairing, or is paused by its power
state. Its slot shows current Condition and the maximum condition Core permits.
The unit accepts Core's **Speed Upgrade** and **Energy Efficiency Upgrade**
using their standard 15% stacking behavior.

Core's native wound-healing routine determines what can be repaired. Permanent
limits remain permanent: a crippled part can finish at Core's configured maximum
condition rather than becoming stuck waiting for 100%. Quality is never changed.

## Compatibility

The mod is independent of Auto Hauling and Intelligent Recycling. Its public
API is read-only and optional.
Maintained compatibility updates for Auto Hauling and Intelligent Recycling use
reflection, so neither mod gains a hard dependency. Part Restoration yields when
Intelligent Recycling's quality policy claims a part and otherwise prevents Auto
Hauling from replacing a potential restoration task.

When Quantum Storage is installed, the two mods coordinate their active
Nanobot deliveries so one Hive is not assigned to both systems. This optional
coordination does not create a Quantum Storage dependency. No unrelated
third-party mod is patched or overridden.

Auto Utilities Mod Framework 1.5.0 supplies the shared consumer compatibility
lifecycle. Multi-selection actions, entity Overview content, and device
upgrades use Core's native extension contracts and continue to follow the
active Stardeus theme. PRU does not use AUMF's opt-in `ThemeAwareUi` helpers,
so no feature gate or custom UI migration is required. Nanobot delivery
uses Core's Hive and hauling lifecycle. AUMF manages the explicitly declared
process hook membership; PRU retains ownership of its delivery behavior and work.

The seven Nanobot patches are installed once and verified again on each world
initialization. Unload disarms that world's delivery, releases owned transit
work through its existing native paths, and clears its records without removing
the retained hooks. Calls from another world cannot rebind or clear current work.
Save recovery still waits for Core's AfterLoadSaveState signal. The saved
PartRestorationObjectHaul keys and public API contract remain unchanged.

If registration or hook validation is refused, Nanobot acceleration remains
inactive while ordinary repair hauling and unit input recovery remain available.
A reported restart-required hook failure means testing must stop and Stardeus
must be restarted; the mod does not retry direct patching or claim executable
rollback. Setup logs distinguish Installed/Retained membership from the separate
loaded-world delivery activation message.

Fresh startup, reload, active delivery/save recovery, and Quantum Storage
coexistence must be checked for the new binary. Retained membership alone does
not establish gameplay safety, memory savings, or an FPS improvement.

## Version 1.1.4

- Declares AUMF 1.5.0 compatibility and uses its ProcessHookGroups service for
  the existing six Nanobot targets and seven patch kinds.
- Preserves the existing Harmony owner, exact targets and priorities.
- Separates retained hook membership from owning-world readiness and delivery
  failure, with no direct PatchAll fallback or unload unpatching.
- Guards late tick, progress, save, load, goal and unload callbacks by world
  identity; cleanup disarms first and attempts each owned release independently.
- Preserves research costs, repair limits, save keys and ordinary hauling.

## Version 1.1.3

- Reduces research cost from 10 Biotic, 10 Synthetic, and 6 High-Tech datoids
  to 6 Biotic, 4 Synthetic, and 2 High-Tech (weighted cost 126 to 56).
- Preserves Tier 3 and both Medical Care and Maintenance prerequisites.
- Fits the inspected native tier and prerequisite cost comparisons.
- The research adjustment was confirmed in-game by the user before release
  promotion.

## Version 1.1.2

- Corrects save-recovery timing so units retain their exact loaded parts and
  repair progress after reloading.
- Restores an in-flight Nanobot Hive delivery only after Core's saved objects
  and reservations are available.
- Safely releases stale delivery state without losing the part or disabling
  the Hive for later Part Restoration Unit work.
- Validated through repeated save loads with no early object-query,
  missing-input, Nanobot recovery, or null-reference errors.

## Version 1.1.1

- Declares and verifies consumer API compatibility with Auto Utilities Mod
  Framework 1.4.0.
- Keeps PRU's Core-native selection and Overview UI unchanged; no opt-in
  `ThemeAwareUi` integration is required.
- Makes no gameplay changes to the validated 1.1.0 release behavior.

## Version 1.1.0

- Added Nanobot Hive delivery for queued loose and stored body parts.
- Respects the Nanobot Hauling job, Hive availability, range, and reachable
  area at both ends of the delivery.
- Preserves in-flight deliveries through save and reload.
- Coordinates safely with Quantum Storage when it is installed.
- Leaves completed-part ejection and downstream hauling unchanged.
- Restores already-loaded parts only after Core's object registry is ready,
  avoiding false missing-input warnings during save loading.

## Requirements

- Stardeus 0.15.0 or later
- Auto Utilities Mod Framework 1.5.0
