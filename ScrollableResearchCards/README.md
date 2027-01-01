# Scrollable Research Cards

Version 1.2.0 supports Stardeus v0.15 and v1.0 in one Workshop package. It requires Auto Utilities Mod Framework 1.5.0. The framework remains an external dependency.

Cards with more than 12 unlocks show three rows of four icons. Point at the unlock grid and scroll one row at a time. Smaller cards keep Core's layout. Native unlock order, preview/effect icons, discovery and seasonal behavior, localized tooltips and Codex links use Core's existing data and widget paths.

## Package layout

The root manifest, cover, Workshop identity and production source are shared. Each game selects its own complete Libraries folder.

```text
ScrollableResearchCards/
  ModInfo.json
  ModCover.jpg
  SteamWorkshopItemId
  mod.csproj
  Code/
  0.15/Libraries/ScrollableResearchCards.dll
  1.0/Libraries/ScrollableResearchCards.dll
```

The root `DLLFiles` entry stays `ScrollableResearchCards.dll`. Both named DLLs must be present because Core resolves explicit DLL entries file by file. A missing 1.0 DLL can otherwise fall back to the 0.15 DLL. Keep the root Libraries folder free of old DLLs. CommonPre can take precedence over both version folders.

There are no owned Definitions, Patches, Config or save schemas to duplicate. The inspected unlock-renderer and lifecycle contracts are compatible across both targets, so the production C# source is shared. Method-specific guards still validate the installed Core implementation during initialization. Recognized native scrolling or an unsupported renderer leaves the affected feature inactive with a diagnostic.

This layout follows [Spajus's version guide](https://github.com/kodolinija/stardeus-mod-template/blob/master/GameVersions.md).

## Build

Supply the Managed directory for the exact target and the AUMF DLL that its loader selects. The project requires an explicit `StardeusTargetVersion`. It sets separate intermediate directories before importing SDK properties and maps source paths to a neutral location.

```powershell
dotnet build mod.csproj -c Release --no-incremental `
  -p:StardeusTargetVersion=0.15 `
  "-p:StardeusManagedPath=$LegacyManaged" `
  "-p:AutoUtilitiesModFrameworkPath=$LegacyAumf"

dotnet build mod.csproj -c Release --no-incremental `
  -p:StardeusTargetVersion=1.0 `
  "-p:StardeusManagedPath=$CurrentManaged" `
  "-p:AutoUtilitiesModFrameworkPath=$CurrentAumf"
```

The 1.0 build defines `STARDEUS_1_0_OR_NEWER`. An assembly metadata tag records the build target for package verification. Runtime feature approval uses method contracts.

## Automated validation

Run the installed-Core contract harness separately for each target in a fresh process. Build `Tests/ContractTests.csproj` with that target's `StardeusManagedPath`, then pass its Managed directory, candidate DLL, AUMF directory and target label to the executable.

The portable `Tests/HookLifecycle.Tests.csproj` links production lifecycle code to substituted game/framework boundaries. `Tests/HookHarmonyTests.csproj` additionally exercises the production lifecycle and framework registry with real Harmony on toy methods.

`Tests/LoaderSelectionTests.csproj` copies the selected Core's native `ModInfo.ModFilePath` body into an isolated fixture. It substitutes only the load-order field access, using order data extracted from that Core's initializer. Arguments are the Managed directory, package folder, target label and a fresh private fixture directory. It checks normal selection, missing-DLL fallback and CommonPre shadowing. This proves path-selection behavior for the inspected body; a game session establishes actual loader acceptance.

## Per-version game checks

Use separate disposable saves or copies for each branch. Preserve the original saves and retain each branch's log before switching. The release has no owned save data or save migration.

| Version | Preparation and expected selected file |
| --- | --- |
| v0.15 | Enable this mod and AUMF for v0.15. Start a disposable v0.15 save. Player.log should select `0.15/Libraries/ScrollableResearchCards.dll`. |
| v1.0 | Enable both mods separately for v1.0. Start a disposable v1.0 save. Player.log should select `1.0/Libraries/ScrollableResearchCards.dll`. |

Repeat these actions in each version:

1. Open a small research card and an overflow card. Expect Core's small-card layout, then four columns with three visible rows and a scroll indicator on the overflow card. Reach its final icon. Automated boundary cases cover 12, 13, 16 and 17 unlocks.
2. Scroll over icons, gaps and the indicator, including both endpoints. Expect row scrolling with no tree zoom. Move outside the pane and confirm normal tree zoom and pan.
3. Hover icons before and after scrolling. Expect the corresponding localized tooltip and Codex entry. Icons outside the visible rows must not receive hover. Include a research-effect icon and an out-of-season card when available.
4. Repeat in the full card view and the lifted card shown at lower zoom. Close/reopen the research tree and trigger a normal tree rebuild. Expect the same behavior each time. In v1.0 also check its native research progress/pause displays.
5. Save/reload the disposable save, then load another disposable save. Reopen research and repeat an overflow-card scroll and tooltip check. Expect the hook to remain effective without stale-card actions in the new world.

Before switching branches, retain Player.log, screenshots of the small and overflow cards, the exact game/mod/AUMF versions, and the selected DLL paths. Record which actions passed. This mod owns no JSON patches, so Patched provenance is inapplicable to its payload. Capture any `Scrollable Research Cards` compatibility or AUMF restart-required messages. A restart-required message ends that test session.

Both targets require fresh startup, gameplay and save-transition validation for the new dual package. Earlier 1.1.0 results apply to their tested game sessions and artifacts.
