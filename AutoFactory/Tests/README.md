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

## Private scope diagnostics

Run `dotnet run --project AutoFactory/Tests/ScopeDiagnostics.csproj -c Release` with .NET 10. No game or framework assemblies are needed. The harness links the actual production `ScopeDiagnostics` and `ObjectIndexScope` sources, builds a separate fixture PE, and keeps all generated output beneath a private temporary directory. Set `SCOPE_DIAGNOSTIC_TEST_ROOT` to an explicit private output directory when retaining a validation run.

Fixtures include a real Reflection.Emit dynamic assembly and an ordinary PE loaded from bytes with an empty assembly location. The latter exposes HarmonySharedState-like fields plus a static initializer and attribute-constructor marker; metadata collection must leave both markers untouched. Tests cover rebuilt assemblies, changed equality and field contracts, patch rejection, decision deduplication, generation refresh, cached checks without writes between native-observer deadlines, visibility of late generated assemblies despite earlier rejection/text pressure, partial/unavailable metadata, decision/snapshot/row/member/text bounds, locked or unwritable files, log rotation/failure, and disposal/unsubscription. Console output is captured while diagnostics run to check that this sink does not use a fallback console log.

These are isolated .NET source/reflection/I/O checks. They do not run Unity, native Mono, saves, surgery, ownership evaluation or a game capture. Metadata array enumeration can allocate before cooperative caps are applied; the harness does not establish a hard reflection-time or memory bound, identify the creator of a live generated assembly, or approve generated code. The existing actual-DLL object-count fixtures use explicit private diagnostic paths.
## Observer-only generated-code coverage

Run `dotnet run --project AutoFactory/Tests/NativeObservation.csproj -c Release` with .NET 10. This portable harness links the actual production observer, shape validator, IL parser, opcode table, scope diagnostics and scope guard. Set `NATIVE_OBSERVATION_TEST_ROOT` to retain private generated test logs; otherwise a unique temporary directory is used. No game assemblies or external metadata packages are required.

The fixtures check ordinary in-memory PE shapes for HarmonySharedState and GetManagedSizeHelper, semantic `sizeof` generic-parameter resolution, altered fields/types/methods, exact individual helper signature predicate results and single-read/ordered-first-failure behavior (including private attributes, implementation flags and parameter-count refusals), assembly Retargetable flags, method header flags/stack limits, all BCL opcode descriptors and operand forms, malformed/truncated IL, raw unresolved tokens, indirect writes/calls, field addresses, call/accessor/callback targets, quotas and private-output bounds. The WindowsRuntime identity fixture and generic-varargs helper fixture are rejected by the .NET host loader before the corresponding production predicates can inspect them; those negative branches remain explicitly unexercised. No generated method or observed accessor is invoked.

Sampling fixtures check access-driven initial/5-second/15-second samples, delayed sampling without catch-up bursts, disposal/failure/reentrancy, same-assembly formatter growth without an AssemblyLoad event, priority coverage of newly observed formatter targets under pressure, aggregate-only handling of stable unrelated formatters, continuation into previously unprinted relevant operands, changed-body cursor resets, rejected-output accounting, and exact Obj/Being/ObjDataData write-target coverage with reviewed producer names despite 180 earlier unrelated formatter types, plus refusal of a misleading name hint with an unrelated interface target. Selection uses bounded name hints followed by exact interface-target verification; arbitrary unhinted formatter types beyond the 128-type inspection cap remain unobserved. Scope integration checks verify that membership decisions and unsupported contracts still permit observation without changing approval. Reflected Match is only an observed contract result: complete PE validation remains Unavailable and does not approve a generated assembly or enable index reuse.

The initial candidate window remains capped at 512 emitted types; relevant formatters outside that window remain unobserved even if their names match the selection hints.

For the separate native-game observation, load the save and let it run for at least 20 real seconds while object-count callbacks occur, then inspect the private mod log. Sampling is triggered by callbacks rather than a timer. These isolated .NET checks do not establish native Mono behavior, producer provenance, complete raw metadata tables, DynamicMethod bodies, serializer execution/transitive writes, actual callback lifecycle, save/load or FPS. Reflection enumeration has cooperative caps, not a hard allocation/time guarantee; unknown generated code must retain full-scan fallback.
