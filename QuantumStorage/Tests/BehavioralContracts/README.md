# Compiled behavioral contract discrimination

This independent executable modifies private copies of the installed `Game.dll` with Cecil and invokes the exact compiled Quantum Storage guards in isolated load contexts. It never invokes native callbacks, installs Harmony, creates game objects, or changes the installed game. Both guards are asserted for every fixture to verify feature isolation.

Supply the installed Managed directory, intended candidate DLL, and a private output directory outside tracked content. Outputs contain game assemblies and must remain private. Set `MonoCecilPath` to a local Cecil assembly, for example from ILSpy. Runtime requirement: .NET 10 SDK.

```powershell
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
dotnet run --project QuantumStorage/Tests/BehavioralContracts/BehavioralContracts.Tests.csproj -p:MonoCecilPath="$Cecil" -- "$Managed" "$Candidate" "$PrivateOutput"
```

The executable pins an immutable copy of the candidate by SHA256 before loading any fixtures. Hashes identify test artifacts and never approve compatibility. It tests the unmodified installed Core directly, a rewritten baseline, harmless metadata/compiler/diagnostic changes, material control/data-flow changes, effect injection and feature-specific refusal. `direct`, `dump`, or `prepare` as an optional fourth argument selects a narrow diagnostic mode.

A passing matrix establishes only static guard discrimination for the authored mutations. It does not establish Unity/Mono startup, rendered widget behavior, gameplay, save/load safety, FPS, or user acceptance. The advisory lifecycle suite separately uses controlled native/Harmony/contract substitutes.
