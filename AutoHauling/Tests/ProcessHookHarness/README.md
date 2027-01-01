# Process-hook lifecycle fixture

This fixture source-links Auto Hauling's production `HiveRefillRankingPatch`
and AUMF1.5.0's production hook models, registry and backend. A controlled
backend supplies public membership rows and failure windows. The AUMF API facade
models registration refusal; an unarmed AH-system stub and logging sink replace
Unity-specific boundaries. The selected target's Core and Harmony are read-only
references. Run separately against each target's exact reference set. The actual
AH transpiler reads that target's native selector IL without
executing a game tick or installing a detour.

Supply matching source/reference paths and place all output outside the repository,
live player data, game and Workshop trees. Example from this directory:

```powershell
dotnet build ProcessHookHarness.csproj -c Release `
  -p:ManagedDir="$ManagedRoot" -p:AumfSourcesPath="$AumfSourceRoot" `
  -p:BaseIntermediateOutputPath="$PrivateOutput/obj/" -o "$PrivateOutput/bin"
$cases = 'installed-retained','shape-refusal','feature-rejection',
  'preexisting-collision','drift','unpublished-failure','published-failure',
  'cleanup-failure','verification-failure','foreign-rebuild-refusal',
  'unexpected-setup-exception','logging-failure','no-world'
foreach ($case in $cases) {
  dotnet "$PrivateOutput/bin/ProcessHookHarness.dll" $case "$ManagedRoot"
  if ($LASTEXITCODE -ne 0) { throw "Failed fixture: $case" }
}
```

For an archived compile-only reference set, set `AH_REFERENCE_SUPPLEMENT` to
absolute matching-target transitive dependency directories separated by the
platform path separator. The selected `ManagedRoot` is always searched first.
Use independent output/intermediate directories for each target and clear that
environment variable for a complete current installation. No native assemblies
are committed with this fixture.

Each case uses a fresh process; no production reset/repair API is added for tests.
The fixture checks immutable declarations, installed/retained separation, rewrite
compatibility, collision/drift/mutation failures, narrow cleanup and sticky refusal.
The backend never calls its real Harmony counterpart. Assertions over metadata
cleanup do not establish executable restoration. Registration/UI initialization
and complete world readiness are not executed. `../CompatibilityHarness`
separately checks the actual built consumer's metadata, saved preferences,
field-based world gates, early callbacks and empty-state unload. Neither fixture
validates full world initialization, actual UI registration or complete gameplay
transitions. Native target-resolution/descriptor exceptions before entering the
AUMF API are source-reviewed rather than fault-injected here.

No Unity/Mono detours, feature gameplay, active reservations, world transitions,
save safety, memory saving or FPS benefit is established by this desktop fixture.
