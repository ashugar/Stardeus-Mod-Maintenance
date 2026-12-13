# Quantum Storage local regression checks

These optional .NET 10 harnesses remain outside the Workshop payload. Resolve the installed Stardeus Managed directory, candidate DLL, local Mono.Cecil DLL and a new private output directory before running. Game assemblies and rewritten fixtures must remain private.

From the repository root:

```powershell
dotnet run --project QuantumStorage/Tests/MaterialPanelTests.csproj -c Release "-p:StardeusManagedPath=$ManagedRoot" "-p:MonoCecilPath=$MonoCecilPath" -- "$ManagedRoot" "$CandidateDll"
dotnet run --project QuantumStorage/Tests/BehavioralContracts/BehavioralContracts.Tests.csproj -c Release "-p:MonoCecilPath=$MonoCecilPath" -- "$ManagedRoot" "$CandidateDll" "$PrivateOutput"
dotnet run --project QuantumStorage/Tests/RelayTopologyActual/NanoAdvisory.Tests.csproj -c Release
dotnet run --project QuantumStorage/Tests/HookLifecycle/HookLifecycle.Tests.csproj -c Release
```

The panel harness exercises the compiled candidate's row cache, refresh/reorder/structural fallback and diagnostic isolation. It inspects native callbacks without invoking gameplay. The separate [behavioral-contract harness](BehavioralContracts/README.md) checks the actual installed Core and isolated Cecil mutations against both independent guards. Each mutation must preserve acceptance for unrelated changes or refuse only the affected optimization when its required behavior changes. Whole-method fingerprint fixtures have been retired.

The actual-source Nanobot harness covers advisory versus strict scope, requester eligibility, nested ineligible frames, exception cleanup, epochs, thread/world boundaries and native adapter checks. Hook lifecycle fixtures cover retained process hooks and world-state reset. These harnesses install no Harmony detours and launch no game process. Authored stubs and mutations do not establish arbitrary semantic equivalence or compatibility with every foreign patch.

Artifact hashes pin test inputs only. Current-module metadata resolution binds symbolic members; it is not a stored compatibility allowlist. Unsupported relevant behavior must fail closed with the native panel or strict Relay-query fallback independently.

Real Unity panel actions, fresh startup, save/reload, native inventory and reservation behavior remain separate user-operated checks in [COMPATIBILITY-TESTING.md](../COMPATIBILITY-TESTING.md). Historical validation applies only to its recorded binary and scenario. No new FPS or memory result is implied by these tests.
