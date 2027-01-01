# Part Restoration Unit

Part Restoration Unit adds a Tier 3 automated facility for restoring the
Condition of detached biological and robotic body parts.

Version 1.1.5 packages separate Stardeus 0.15 and 1.0 binaries while sharing
compatible definitions, graphics and translations. Auto Utilities Mod Framework
1.5.0 process hook groups retain Nanobot hook membership across world loads;
delivery state, listeners, reservations and readiness belong to the owning world.

## Operation

Part Restoration remains Tier 3 and requires Medical Care and Maintenance.
Its base research cost is 6 Biotic, 4 Synthetic, and 2 High-Tech datoids
(weighted cost 56 in the reviewed 0.15 baseline). Tier 3 and both prerequisites
remain unchanged. In 1.0, Core converts the four Synthetic datoids to High-Tech
at a 5/6 ratio and rounds the converted total upward, adding it to the existing
two High-Tech datoids. The effective base cost is therefore 6 Biotic and
6 High-Tech. Core performs this normalization before its tier multiplier and
does not convert the normalized result again. Shared research data intentionally
uses that native migration rather than duplicating the definition.

With the inspected 1.0 material values this has weighted base cost 36. The
captured 1.0 log warns that this is below its suggested 46.2 comparison against
Makeshift Organs. This balance review remains open; compatibility packaging
does not change research costs or suppress the native warning.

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

## Version 1.1.5

- Separates compiled game references and outputs into `0.15/Libraries` and
  `1.0/Libraries`, selected by the active game loader.
- Shares definitions, graphics, translations and the root Workshop identity.
- Preserves public API contract 1, save keys, research and native repair limits.
- Build, startup, gameplay and save/reload results must be recorded separately
  for each target; previous 1.1.4 validation does not validate these binaries.

## Building and validation

Build each target against its matching game Managed directory and matching
Auto Utilities Mod Framework DLL. Build outputs and intermediate files are
separate. No game dependency DLLs or debug symbols belong in the package.

```powershell
dotnet build mod.csproj -c Release -p:GameTarget=0.15 -p:StardeusManagedPath="$LegacyManagedPath" -p:AutoUtilitiesModFrameworkPath="$LegacyFrameworkDll"
dotnet build mod.csproj -c Release -p:GameTarget=1.0 -p:StardeusManagedPath="$CurrentManagedPath" -p:AutoUtilitiesModFrameworkPath="$CurrentFrameworkDll"
```

The package contains both versioned Libraries folders and no root Libraries
DLL. Definitions, Graphics and Translations remain shared root content. Keep
the root manifest and SteamWorkshopItemId when installing or rolling back;
verify the log names the intended versioned DLL before exercising repairs.

Run `pwsh -NoProfile -File Tests/Test-DualPackage.ps1` after both builds to
verify exact loader selection, matching binary versions and shared content.
Build and automated results are recorded separately from startup, gameplay
and save/reload evidence for each exact target and artifact.

## Per-version gameplay checklist

Run this checklist separately on 0.15 and 1.0 using disposable copies of saves;
keep the original saves intact. Record the exact game build, PRU version and
selected DLL before testing. Startup, gameplay and save/reload remain pending
until the corresponding session is captured and reviewed.

- **0.15:** confirm the log selects `PartRestorationUnit/0.15/Libraries/PartRestorationUnit.dll`.
- **1.0:** confirm the log selects `PartRestorationUnit/1.0/Libraries/PartRestorationUnit.dll`;
  check Tier 3, both prerequisites and native datoid conversion described above.
- In each version, select mixed loose items and order Repair: only eligible
  body parts receive orders. Check automatic storage intake with each filter,
  disabled intake, switched-off power and resumed power; existing work and
  player settings must be preserved.
- Repair biological and robotic parts, including a permanently capped part:
  each stops at its native maximum and keeps its Quality. Install Speed and
  Energy Efficiency upgrades and check their native effects.
- Exercise ordinary hauling and Nanobot delivery. With Quantum Storage enabled,
  exercise concurrent work and check that a Hive is never assigned twice.
- Save/reload with a loaded part and with a Nanobot delivery in transit. Confirm
  the same parts resume without duplication or loss. Return to the menu, load
  another disposable world and check that previous-world delivery stays inactive.
- Before switching branches, preserve `Player.log`, `Patched.log` (when emitted),
  the disposable save, exact versions and observed results. Review that evidence
  before crediting the session or switching to the next target.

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

- Stardeus 0.15 or 1.0, using the matching packaged binary
- Auto Utilities Mod Framework 1.5.0
