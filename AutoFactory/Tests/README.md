## Testing both game versions

From the repository root, run this command separately with GameTarget set to
`0.15` and `1.0`. Supply the matching Managed directory and framework DLL for
each build. Keep both outputs for the package check.

```
dotnet build AutoFactory/.vscode/mod.csproj -c Release -t:Rebuild -p:GameTarget=0.15 -p:StardeusManagedPath="<Managed directory>" -p:AutoUtilitiesModFrameworkPath="<framework DLL>"
python -B AutoFactory/tools/test_dual_package.py
```

The Python check also accepts an extracted mod root. The research progression
check selects the definition set from the native Datoid catalog. Review cost
advisories separately from conversion parity. See [DualVersion.md](DualVersion.md)
for disposable-save checks on both branches.

# Goal viewport geometry regression checks

Run with .NET 10:

```powershell
dotnet run --project AutoFactory/Tests/GoalViewportRange.csproj -c Release
```

The harness compiles the actual production `GoalViewportRange` helper. An independent linear intersection oracle checks exact boundaries, partially visible rows, header gaps, empty/short lists, changing viewport positions/heights, and randomized catalogs. A 100,000-product case verifies that the active row range stays bounded by a 620-pixel viewport.

These checks validate range geometry only. They do not run Unity layout, pooled controls, input focus, gamepad text input, gameplay or FPS. Those remain separate runtime acceptance checks.
## Being count grouping

Run `dotnet run --project BeingCountGroups.csproj -c Release` from this folder. This links the production grouping implementation and uses minimal records to check exact product identity, registry order, clearing, empty queries, and membership-stable eligibility changes. It explicitly detects the species-arrival counterexample; that is a boundary test, not parity evidence.

`BeingCountNative.csproj` optionally checks the real candidate DLL against installed Core types in an isolated .NET process. Supply `-p:StardeusManagedPath=<Managed folder>` and environment variables `MANAGED_ROOT` (same folder), `MOD_DLL` (candidate AutoFactory.dll), and `LIVE_MODS` (dependency lookup only). It never launches Stardeus. Fixtures use uninitialized native records with selected fields populated; they check the ownership predicate, group membership/order, stable-membership faction/availability mutations, accounting, and actual refresh query scheduling/cleanup. The refresh fixture covers zero/one/two robotic products, null/empty registries, last-record removal, biological/unresolved fallback (missing container and seeded native count cache), and query exceptions. They do not establish Unity lifecycle, actual callback dispatch, native count-cache rebuilding, or save/load behavior. No game assemblies are included.

The native harness also benchmarks the independent original concrete registry loop against the candidate's grouping and ownership helpers on identical immutable real-type records. It checks each product's output and record order before timing, separates fresh scratch from warmed reusable scratch, alternates order, and excludes setup/output. Zero/one-product measurements are same-loop controls for the retained direct path; twenty-product measurements invoke the candidate helpers through prebound compiled delegates. Product classification and delivery accounting are excluded. Report elapsed time and allocated bytes separately; the group build retains a small warm allocation from enumerating its product set. This is a .NET microbenchmark, not observed game FPS. For consistent JIT behavior, set `DOTNET_TieredCompilation=0` before running.

## Live definition membership benchmark

Run the ObjectCountNative harness below with DOTNET_TieredCompilation=0.
Use the rowBench records for the active cache. The row benchmark alternates seven
paired runs of the same compiled builder with caching disabled and enabled.
It times 50 calls per leg (500 for the small case), checking every result against
the original traversal outside timing. It reports median milliseconds and
thread allocations per scan, the median paired time ratio, and aggregate counters.
A forced cold pass clears the cache before timing. The 44-change case toggles
ordinary definition references to approximate observed row turnover. It does
not replay a save. Registry size, eligible density, definition distribution and
catalog churn are synthetic. The member-heavy case and changing catalog exercise
adaptive fallback. Completed-pass counters omit partial passes that backed off.
These .NET timings do not establish Unity performance or FPS.

## Brain/Core membership

`ObjectCountNative.csproj` is an optional isolated actual-DLL harness. Supply the same installed-game reference property and `MANAGED_ROOT`, `MOD_DLL`, and `LIVE_MODS` environment variables described above, then run:

```powershell
dotnet run --project AutoFactory/Tests/ObjectCountNative.csproj -c Release -p:StardeusManagedPath="$env:MANAGED_ROOT"
```

Fixtures use installed types and the compiled builder with a simulated unpatched
method provider. They compare results against ordinary traversal across live
definition changes, registry and catalog changes, nested calls, callback
mutations, delivery accounting and failure cleanup. Portable fixtures simulate
patch changes. Actual Harmony lookup cost, Unity callbacks and persistence
require separate in-game validation.

## Membership guard and instruction decoder

Run both portable .NET 10 checks from the repository root.

    dotnet run --project AutoFactory/Tests/ScopeDiagnostics.csproj -c Release
    dotnet run --project AutoFactory/Tests/NativeObservation.csproj -c Release

ScopeDiagnostics covers the live field and lookup contracts, assembly changes,
simulated patches, disposal, silent success, bounded refusals and file failures.
NativeObservation retains its CI project name and tests the instruction decoder
used by the guard. The release contains no timed observers or membership trials.
The compiled object-count fixture checks for retired observer types as well as
count parity. Use a fresh game session to check actual Harmony integration.
