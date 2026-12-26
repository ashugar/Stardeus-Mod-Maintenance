# Native recovery contract regressions

This test-only harness exercises the actual compiled Orbotron candidate against private copies of explicitly supplied Stardeus managed assemblies. It does not launch the game, change installed assemblies/mods, edit saves/settings, apply Harmony patches, deploy or publish.

Requirements: PowerShell 7.2+, .NET 10 SDK, the built candidate DLL, the matching installed Managed directory and an explicitly supplied local Mono.Cecil DLL. Cecil is used only by this fixture tool and is not added to the production mod or release package. No dependency is downloaded by the runner.

Set absolute paths locally, then run:

    pwsh -NoProfile -File ./Tests/NativeContracts/Run-NativeContracts.ps1 -CandidateDll $CandidateDll -ManagedRoot $ManagedRoot -CecilAssemblyPath $CecilAssemblyPath -OutputRoot $PrivateOutput

Run from the mod folder, or supply the script's absolute path. OutputRoot must be a new private directory outside the checkout, game, player data and input directories. All fixture copies and build artifacts stay there. The runner pins selected input/test-source hashes, retains each case's exact private report/console output and returns nonzero on any failure.

For the 1.0 build add `-AgeContracts` to run six additional refusal cases covering age admission, getter visibility, slot age flags, work eligibility, baby ownership and combat versus work lookup. Use separate output directories for each target.

The 33 shared cases include:

- The actual current native binary, a changed module identity, and a semantic metadata rebuild that changes token allocation, local numbers, branch encoding and harmless nops.
- Wrong insertion priority, level provenance or ownership; wrong existing-slot return and existing-slot mutation.
- Missing, duplicate, static or generic insertion signatures; unexpected extra effects and indirect owner writes; reordered owner/level initialization.
- Internal flag, any/all ability, affinity precedence and coordinated affinity enum/literal changes.
- Missing or misdirected skill notification, attack refresh, action availability/index invalidation and signal delivery.
- A same-full-name foreign-assembly helper and a stale signal range check that retains a dummy fresh-count call.
- Callback/refresh reordering, an affinity membership early-false path, and wrong-overload, foreign-assembly or effectful diagnostic calls.

The real insertion signature is Jobs.AddJob(JobType, byte). The recovery literal level1 binds that overload. The test mutator never silently substitutes an int overload.

For negative cases, the actual candidate aggregate and uncached inspection must refuse with a bounded reason. Target readiness, preview, planning and directly forced execution must reject; a seeded existing job's object identity, fields and collection remain unchanged. Missing insertion members also test JIT-safe wrappers; an uncaught MissingMethodException is a failure.

Hashes and module identities in output identify exact artifacts only. They never approve the runtime recovery feature. The changed-identity and rebuilt positives verify this distinction.

These tests supplement the portable coordinator tests and actual native preservation/rollback/batch suites. They do not establish fresh startup, loaded-world signal behavior, optional Harmony detours, rendered UI, arbitrary subscriber behavior, game performance or save-file integration. User-controlled gameplay and separate-save save/reload acceptance remain separate.
