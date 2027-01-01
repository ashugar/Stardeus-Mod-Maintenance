# Auto Hauling source, builds and selected content

One root `ModInfo.json` and Workshop item `3783767356` serve both versions.
`GameVersion` is Core's display label; directory selection controls loaded files.
Shared source remains in `.vscode/Code` in the maintained repository. No gameplay
method currently needs a version-specific branch. Do not use the stale development
source in an older live installation as the authority for its published DLL.

## Build targets

Build from the maintained repository with the .NET SDK. Supply the exact selected
game's Managed directory and an external AUMF 1.5.0 assembly whose relevant API
contracts have been checked for that target. Keep intermediates outside player
data and use a different private directory per target:

```powershell
dotnet build AutoHauling/.vscode/mod.csproj -t:Rebuild -c Release `
  -p:GameTarget=0.15 -p:StardeusManagedPath="$LegacyManaged" `
  -p:AumfDll="$LegacyAumf" -p:BaseIntermediateOutputPath="$BuildWork/0.15/"
dotnet build AutoHauling/.vscode/mod.csproj -t:Rebuild -c Release `
  -p:GameTarget=1.0 -p:StardeusManagedPath="$ModernManaged" `
  -p:AumfDll="$ModernAumf" -p:BaseIntermediateOutputPath="$BuildWork/1.0/"
```

The project also separates its own intermediate paths by GameTarget, rejects
missing/unknown targets or absent references, and defines
`STARDEUS_1_0_OR_NEWER` only for the 1.0 build. `StardeusGameTarget` assembly
metadata identifies the output; it never enables or refuses a gameplay feature.
Game, Unity, Harmony and AUMF assemblies are not bundled.

## Loader selection

Spajus's [version guide](https://github.com/kodolinija/stardeus-mod-template/blob/master/GameVersions.md)
and the inspected Core `Consts.ModDirLoadOrder` / `ModInfo.ModFilePath` contracts
use the first matching content directory, without merging it with later ones.

| Content | v0.15 selection | v1.0 selection |
| --- | --- | --- |
| Auto Hauling code | `0.15/Libraries/AutoHauling.dll` | `1.0/Libraries/AutoHauling.dll` |
| Manifest, cover, Workshop ID | Root | Root |
| Existing documentation/screenshots | Shared root package content | Shared root package content |
| Definitions/Config/JSON patches | Inapplicable: none supplied | Inapplicable: none supplied |
| AUMF code | External dependency, currently its root Libraries | External dependency, currently its root Libraries |

There is no `DLLFiles` override, CommonPre library or root AutoHauling.dll in the
new payload. v1.0 can fall back to 0.15 if its own directory is missing; package
checks must therefore verify both complete library directories. Preserve this
selection when preparing a ZIP and inspect the actual loaded path in Player.log.

## Audit evidence and limits

The target references examined were Core 0.15.27.3277 and 1.0.0-rc20.3293.
The legacy compile set was assembled from hash-pinned archived Core/Unity
references, archived TextMeshPro and matching Harmony. It is not claimed to be
a full original Managed snapshot: three archived BCL inputs postdate the original
compile and TextMeshPro came from an archived native probe's copied transitive
dependency set. Detailed source/hashes and reference-set limits remain recorded
in the private evidence; no arbitrary modern Unity assembly substitutes for legacy
compilation. A live v0.15 branch check remains necessary.

Existing AH direct references and relevant enum/tick contracts resolve on both
targets. Both native Hive comparison sites and the installed Optimization
enumeration transpiler compose in isolated instruction checks. AUMF's relevant
native references and IR/PRU's required primitive reflection API shapes were
checked; complete companion-mod gameplay is outside this mod's audit.

Unsupported required Hive behavior still disables only that optional ranking.
Quality hauling remains fail-closed when IR/PRU ownership cannot be established.
No artifact hash, MVID, version allowlist or whole-method fingerprint enables a
runtime feature. Reference/build checks do not replace per-branch UI, native work,
inventory/reservation, world-transition or save/reload testing.

A reviewed migration from a flat library must preserve its actual preimage and
old receipt, retire only the identified root DLL, verify all selected files and
record recoverable rollback. Never substitute an older DLL for a fresh target
build to satisfy a rename-only installation rule.
