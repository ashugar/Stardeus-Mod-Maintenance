# CARAU focused checks

Run `dotnet run --project EnemyConversionSettings.Tests.csproj` from this
folder. The harness checks the Enemy Conversion opt-in defaults, schema-5
migration, schema-6 round trip, route-state transitions, final-route master
shutdown, Obey-only restoration after an explicit re-enable, invalid no-route
state normalization and save projection, stable appended settings and tracking
MessagePack keys, and invalid-priority fallback without requiring Stardeus to
run.

Run `pwsh -File Test-DualPackage.ps1 -PackageRoot <mod folder>` after both
production builds or against an extracted release. It verifies the library
chosen by each loader, the shared graphics path, and the absence of stale or
bundled DLLs in the selected payload.
