# Stardeus PNG maintenance with oxipng

Use oxipng for authorized PNG footprint work. Setup alone does not authorize a bulk pass, rewriting mod assets, deployment or Workshop publication. Begin with explicit private copies and report measured savings; do not infer savings from fixture results. This is a local tool workflow, not an installed pre-commit optimizer.

## Pinned tool

[Oxipng 10.2.1](https://github.com/oxipng/oxipng/releases/tag/v10.2.1) is pinned in [Oxipng.tool.json](Oxipng.tool.json), including official Windows x64 archive SHA-256, executable SHA-256, relative install paths and conservative arguments. The archive digest was verified against GitHub's official release-asset API. This is transport/integrity verification against the upstream publisher, not an independent signature verification.

Keep the executable, upstream license/manual and private installation receipt under the manifest's directory beneath LOCALAPPDATA, outside the repository, live Mods, game and Steam libraries. Do not bundle it with any mod or change global PATH. On another PC, download the exact pinned archive from DownloadUrl, verify ArchiveSha256 before extracting, reject archive traversal, retain the license and check the executable hash and version. Never silently follow latest or replace an existing installation. Updates require review of new provenance/options and fresh fixture checks.

Resolve the tool from the maintained checkout:

~~~powershell
$pin = Get-Content -LiteralPath 'build/ModMaintenance/Oxipng.tool.json' -Raw | ConvertFrom-Json
$install = Join-Path $env:LOCALAPPDATA $pin.InstallRelativeToLocalAppData
$oxipng = Join-Path $install $pin.ExecutableRelativePath
if ((Get-FileHash -LiteralPath $oxipng -Algorithm SHA256).Hash -cne $pin.ExecutableSha256) {
    throw 'Pinned oxipng executable does not match.'
}
$reportedVersion = (& $oxipng --version) -join [Environment]::NewLine
if ($LASTEXITCODE -ne 0 -or $reportedVersion -cne ('oxipng ' + $pin.Version)) {
    throw 'Pinned oxipng version check failed.'
}
~~~

## Conservative starting preset

Use the exact DefaultArguments from the pin: optimization level 2, --nx, --interlace keep. These disable pixel-format transformations and retain existing interlacing. Do not add --alpha, --scale16, --strip, --keep, --fix, --force, palette/colour conversion or resizing without a separate justified review. In particular, --alpha changes RGB beneath fully transparent pixels, which can matter to texture filtering. Do not adopt the upstream web-image preset unchanged.

Even with this preset, verify output rather than assuming every ancillary chunk is preserved: upstream can recompress ancillary data or discard certain chunks. Unexpected metadata changes require review or retention of the original. APNGs, signed PNGs and unfamiliar/special chunks need separate handling; static-image checks do not validate animation frames/timing. Optimization reduces encoded bytes; it does not establish lower decoded texture memory or better gameplay performance.

## Select, compare, then apply within scope

- Establish the authoritative development source, named mods and explicit PNG list. Keep live/Workshop originals read-only. Respect local-only source boundaries and SWO's publication/mirroring policy.
- Preserve originals and their file hashes; use a private work directory outside tracked source and protected game/player roots. Inventory dimensions, bit depth, colour type, palette, transparency, interlace, colour profiles/gamma and other required metadata.
- Run on copies using explicit output paths. Check exit codes; failures, malformed inputs or missing output are failures, not optimization success. Retain paths and per-file before/after byte counts and hashes, tool version/hash and arguments. Keep originals when no savings are obtained.
- Independently compare decoded samples at the original precision, including alpha and hidden RGB, dimensions and required metadata. A visual preview or equality after converting everything to 8-bit is insufficient. This setup's synthetic smoke tests are not a general PNG/APNG validator; choose a suitable independent decoder/checker before processing real assets.
- Review any changed representation/metadata and preview representative sprites/atlases, edges and transparency as appropriate. Report static pixel preservation separately from game-loader/rendering acceptance.
- Replace only reviewed files in the authorized development checkout/private source. Preserve partial staging; stage only intended results. Use the existing privacy scan, exact-commit review and protected PR process for public mods. Follow controlled deployment/parity/rollback and publication authority separately. Do not bump versions or deploy merely because this guide was read.

Example for one private copy, after resolving the pinned tool above:

~~~powershell
$inputCopy = Read-Host 'Absolute private PNG copy'
$outputCopy = Read-Host 'New absolute private output PNG'
if (Test-Path -LiteralPath $outputCopy) { throw 'Choose a new output path.' }
$optimizerArguments = @($pin.DefaultArguments)
& $oxipng @optimizerArguments --out $outputCopy -- $inputCopy
if ($LASTEXITCODE -ne 0 -or -not (Test-Path -LiteralPath $outputCopy -PathType Leaf)) {
    throw 'PNG optimization failed; preserve the original.'
}
# Independently validate pixels/metadata before considering any replacement.
~~~

## Existing hooks and privacy verification

[AUTOMATION.md](../../AUTOMATION.md) remains authoritative. Do not replace the installed privacy hook with the supplied shell example or automatically git-add whole working files. A later authorized hook integration must handle NUL-delimited names, spaces/non-ASCII names, partial staging, missing tools, failures and worktrees, and scan the final exact staged bytes after any transformation. Do not install a hook during setup.

The privacy sanitizer's existing PNG preservation check intentionally expects retained chunks/IDAT bytes to stay identical while removing private text. Recompression changes IDAT bytes, so that sanitizer check is not a pixel-equivalence validator for oxipng. Keep both purposes separate; never weaken privacy checks to accept optimization.

## Current setup validation

The pinned executable version and hash were checked. Synthetic RGBA8 and RGBA16 fixtures, including fully transparent coloured pixels and partial alpha, passed an independent sample decoder plus exact non-IDAT chunk-data comparison using this preset. Only synthetic temporary files were optimized. These checks do not quantify savings or certify preservation for mod assets.