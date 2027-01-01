# Local compatibility regression harness

Requires .NET 10, a local Mono.Cecil assembly, and the selected game's
Managed directory (including its Harmony assembly). Run separately for each
target with the matching candidate and native dependencies. From the repository root:

    $env:AH_GAME_TARGET = '0.15' # or 1.0
    dotnet run --project AutoHauling/Tests/CompatibilityHarness -c Release -p:CecilPath="$CecilDll" -p:ManagedDir="$ManagedDir" -- "$CandidateDll" "$Baseline121Dll" "$ManagedDir" "$AumfDir"

All four paths must be absolute and exist. Use the preserved published **1.2.1**
DLL as baseline and the target's exact game/framework dependencies. The candidate
must be **1.2.2**, declare the requested `StardeusGameTarget` metadata, and match
the native `Consts.ModsVersionTag`. When a preserved reference set contains only
compile dependencies, set `AH_REFERENCE_SUPPLEMENT` to absolute directories of
matching archived transitive dependencies separated by the platform path separator.
Primary references are searched first; do not substitute current-version Unity
assemblies into a legacy run. No game or mod dependency assemblies are bundled.

The harness resolves compiled Core/framework references, checks native Forbidden
access and unreachable refusal paths, and compares unchanged system/bridge IL
with 1.2.1. Every shared gameplay/lifecycle method, including nested callbacks and
the retained-hook installer, is compared with exact member identity, instructions,
locals and exception regions. Fields/constants must match except for the explicit
`AutoHaulingSys.ModVersion` release constant. No method-body version literal needs
normalization in this release. The harness
also invokes the real mod's Save/Load methods with isolated,
in-memory Core containers to check defaults, schema migration, settings, tracked
identities, and failure history. It never initializes a game or opens a save.

The checks also exercise the actual assembly's readiness predicates,
wrong-world/disarmed early callbacks, and unload with no bound world services.
They confirm that an old instance cannot clear another instance's process gates.
Instance fields use emitted field access to avoid reflection eagerly running
unrelated Unity-backed static hash initialization in this external process.
This does not execute full world binding, native listener cleanup, registration
or UI construction. Those require fresh-game testing. Hook-result and retained
membership fixtures are documented in the sibling ProcessHookHarness folder.

The Hive checks invoke the production transpiler against the installed game's
instruction stream without installing a patch. They verify both anchors,
unchanged native instructions, fail-closed mismatches and replay the inserted
comparisons with test distances. They also check the native fuel-component
classifier and saved preference. To check composition with a known, reviewed
enumeration-only transpiler, optionally append the absolute companion DLL path
and fully qualified transpiler type. This invokes that transpiler offline;
do not point the harness at untrusted code.

These are metadata, instruction replay and persistence checks, **not** live
haul dispatch/completion, inventory side-effect, pathfinding, or UI tests.
