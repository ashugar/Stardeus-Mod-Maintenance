# Local compatibility regression harness

Requires .NET 10, a local Mono.Cecil assembly, and the installed game's
Managed directory (including its Harmony assembly). From the repository root:

    dotnet run --project AutoHauling/Tests/CompatibilityHarness -c Release -p:CecilPath="$CecilDll" -p:ManagedDir="$ManagedDir" -- "$CandidateDll" "$Baseline120Dll" "$ManagedDir" "$AumfDir"

All four paths must be absolute and exist. Use the preserved **1.2.0**
DLL as baseline and the exact installed game/framework dependencies. No game
or mod dependency assemblies are bundled.

The harness resolves compiled Core/framework references, checks native Forbidden
access and unreachable refusal paths, and compares unchanged system/bridge IL
with 1.2.0. It also invokes the real mod's Save/Load methods with isolated,
in-memory Core containers to check defaults, schema migration, settings, tracked
identities, and failure history. It never initializes a game or opens a save.

The 1.2.1 checks also exercise the actual assembly's readiness predicates,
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
