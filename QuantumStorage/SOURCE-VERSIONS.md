# Source and binary versions

Package version: 1.3.14. Root ModInfo.json, cover and Workshop identity are shared. The intentionally empty DLLFiles list selects the first complete Libraries directory, containing only the Quantum Storage DLL, for each target. Loader selection, not the GameVersion display label, selects these payloads:

| Game | Shipped binary | Source and provenance |
| --- | --- | --- |
| v0.15 | 0.15/Libraries/QuantumStorage.dll, assembly/file 1.3.13.0 | Unchanged accepted baseline binary, SHA256 CFA265AC955F53C96FD10089093BE00167D51A2CB40CE618219E0071E767BD4A. Exact original source and project are preserved at the immutable links below. No new legacy build is claimed. |
| v1.0 | 1.0/Libraries/QuantumStorage.dll, assembly/file 1.3.14.0 | Current maintained Code/ and mod.csproj, built with StardeusTargetVersion=1.0 against v1.0.0-rc18.3291. |

Exact frozen legacy source: [Code at bca0b0c0](https://github.com/ashugar/Stardeus-Mod-Maintenance/tree/bca0b0c0a041537750859759aa81361570bbe542/QuantumStorage/Code); [original project](https://github.com/ashugar/Stardeus-Mod-Maintenance/blob/bca0b0c0a041537750859759aa81361570bbe542/QuantumStorage/mod.csproj). The package includes all 44 current maintained C# files and the current production project for transparency. They describe the new maintained source, rather than asserting the frozen legacy DLL was rebuilt from them.

Current shared source retains compile-time legacy/current API branches. To build an intended target, explicitly supply its version and verified Managed reference directory; the project refuses an unspecified or unsupported target:

```powershell
dotnet build QuantumStorage/mod.csproj -c Release --no-incremental "-p:StardeusTargetVersion=1.0" "-p:StardeusManagedPath=$ManagedRoot" "-p:PathMap=$RepoRoot=/_/src"
```

Use StardeusTargetVersion=0.15 only with a verified legacy reference set when deliberately rebuilding legacy in future. Target outputs and compilation intermediates are isolated; the 1.0 selector supplies STARDEUS_1_0_OR_NEWER. Normal builds exclude temporary Relay profiling. Do not copy game/framework dependencies into either payload. There is no shipped root Libraries DLL to create a third fallback.

The legacy binary's known compatibility is carried forward at the user's direction. Supplementary metadata fixtures using authentic old Core and disclosed newer framework files are not a new v0.15 build or Mono gameplay test. New v1.0 static/build evidence likewise does not establish gameplay, inventories, save/reload or multi-mod compatibility. Keep per-target startup and gameplay evidence separate. Steam switching and game sessions remain user-controlled.
