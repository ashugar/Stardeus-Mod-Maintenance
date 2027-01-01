# Corpse disposal regression harness

This portable .NET 10 harness compiles the production corpse policy, registry,
persistence and safety-hook code against controlled models of the inspected
Core contracts. It checks admission refusals, welded and mind slots, exact
ownership, save restoration, callback races, native result preservation,
manual-work isolation and incomplete-hook startup protection.

Run from this directory, keeping generated files in a private temporary folder:

```powershell
$TestArtifacts = Join-Path ([IO.Path]::GetTempPath()) 'IntelligentRecycling-CorpseTests'
dotnet build .\CorpseDisposal.Tests.csproj -c Release --artifacts-path $TestArtifacts
dotnet (Join-Path $TestArtifacts 'bin/CorpseDisposal.Tests/release/CorpseDisposal.Tests.dll')
```

No game assemblies, saved games or running game are used. Passing these checks
does not establish Harmony installation, native movement or cancellation
cleanup, in-game save/load, processor outputs, or gameplay acceptance.

## Process hook callback checks

`Hooks/Hooks.Tests.csproj` links the production hook declaration, event callbacks
and biological threshold UI. Controlled framework and Core models check all
twelve descriptors, repeated framework calls, failure refusal, actual-world
routing, identical object IDs across worlds and stale slider callbacks.

```powershell
$HookArtifacts = Join-Path ([IO.Path]::GetTempPath()) 'IntelligentRecycling-HookTests'
dotnet build .\Hooks\Hooks.Tests.csproj -c Release --artifacts-path $HookArtifacts
dotnet (Join-Path $HookArtifacts 'bin/Hooks.Tests/release/Hooks.Tests.dll')
```

The framework model supplies installation outcomes. These checks do not install
Harmony patches or prove retained membership in Stardeus. Source review covers
initialization and unload integration. A fresh game process must exercise repeated
loads, world transitions, processor controls and actual recycling work.

## Version-specific egg reminder

The EggReminder harness links the actual legacy reminder and v1.0 adapter.
Use different private artifact directories for the two modes:

```powershell
dotnet run --project EggReminder/EggReminder.Tests.csproj --artifacts-path <private-legacy-artifacts> -p:GameTarget=0.15
dotnet run --project EggReminder/EggReminder.Tests.csproj --artifacts-path <private-v1-artifacts> -p:GameTarget=1.0
```

It checks saved decision round trips, legacy research/acknowledgment behavior,
stale queued popup refusal and the v1.0 adapter's inactive hold and popup path.
Controlled Core models supply research and UI state. Real game loading and
native save/reload remain separate session checks.
