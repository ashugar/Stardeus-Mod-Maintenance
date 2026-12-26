# Workshop-to-GitHub mirror

This mod is a published Workshop release mirror, not a per-edit development feed. The user's explicit SWO policy overrides the repository's usual immediate-update cadence for this mod.

- Mirror only after the user has published the corresponding update to Steam Workshop.
- Mirror no more than once in any seven-day period. This is a maximum frequency, not a scheduled task or an instruction to publish automatically.
- Initial mirror: 29 November 2026, SWO 0.4.75, Workshop item 3847884315.
- Keep unpublished development, candidates, diagnostic captures, local evidence, backups and caches private. Record the exact released version and selected payload hashes before a later mirror; do not infer publication from a changed local version alone.
- Keep live installs and Workshop downloads read-only during mirroring. Do not overwrite the user's cover, descriptions, settings or other live files as a side effect of a repository import.
- Use an isolated branch/worktree, the reviewed privacy guard, exact staged/outgoing-history checks, generated catalog updates, independent review and the protected pull-request/merge workflow.
- Preserve established Harmony owner identifiers. They are compatibility identities, not personal paths to rename.
- Repository archival, static validation and a merged PR do not certify gameplay, save/load or every asset's in-game fit. Retain the Phase 10 review and Phase 11 cleanup deferrals.

No recurring automation is created by this policy. A future mirror requires the publication trigger and the seven-day minimum interval, unless the user explicitly revises this policy.

## Published snapshot — 0.4.97

The user confirmed publication of SWO 0.4.97 and the Scrollable Research Cards Required Items relationship on 5 December 2026. This snapshot mirrors that published payload, including the added droid batches and Porg, the required SRC dependency, and current Phase 10/11 documentation. Existing release documents are preserved as published snapshots; pre-publication wording within them records their preparation state rather than undoing the user-confirmed publication.

The user explicitly authorized a one-time early mirror on 5 December 2026, following the initial 29 November mirror. The normal maximum of one mirror per seven days, triggered only by a Workshop publication, remains in force for subsequent updates. No recurring automation is created.

Only the published Phase 6 default-affiliation planning file is retained. Unfinished experimental planning, private progress workbooks, diagnostic captures, backups and build caches remain outside the repository. Source, runtime assets, translations, metadata, and promotional images are mirrored without rebuilding gameplay binaries. GitHub archival does not establish new gameplay or save/load validation.

### Repository-only privacy preservation

The pre-commit privacy guard rejected workstation paths embedded in the PNG `File` text metadata of 48 copied native robot-shadow files (four unique images reused across droids). The reviewed repository sanitizer removes only those offending text chunks from the repository copies. All image pixels, ordered image-data chunks, dimensions and other PNG chunks are preserved. Live and Workshop assets remain unchanged. These 48 metadata-only differences are intentional; all other selected published files retain exact byte parity. No unsafe candidate commit was created or pushed before correction.

## Phase 5 snapshot — 0.5.0

On 11 December 2026 the owner authorized a one-time mirror before Workshop publication and within the seven-day interval. Future mirrors retain both standing rules. Workshop publication and runtime checks for this build are pending.

The snapshot covers 13,538 selected files, including the existing 48 metadata-only PNG differences. The DLL SHA-256 is BB3930CDF0A01F4E22DDA26B445E3B25EA3D927D84DA649F07D11B57B5BB1902. The private selected-file manifest SHA-256 is 92FF7511B0C364078DBB67D4A605AF87D5922BA6F0AB185AE4F05A08859C4C44.

## Compatibility snapshot — 0.5.1

On 13 December 2026 the maintainer authorized this mirror before Workshop publication and within the seven-day interval. Both normal rules remain in effect for future releases. Workshop publication is a separate action.

The selected payload contains 13,548 files. The 48 previously sanitized PNGs retain identical decoded pixels. The DLL SHA-256 is 0B0B61398480EFF40601AD1CDB32AB32C4E01F2448A0D93BA277885FD8AB3053. The private selected-file manifest SHA-256 is CF048C394BA75085B0ECF71135C3E517BE498346CB5CA8DA3975F0A4384E4354.

Runtime observations cover the preceding development build. The release rebuild updates the consumer and assembly version. Fresh gameplay validation remains pending.

## Player faction snapshot — 0.6.9

On 23 December 2026 the maintainer requested a pre-publication mirror and its version correction. Version 0.6.9 supersedes the unpublished 0.5.2 candidate from PR #163. The correction follows the [release numbering convention](ROADMAP.md#release-numbering). The exception applies to this release only. Future mirrors retain the publication trigger and seven-day interval.

The snapshot includes the player faction work through 6A.9.5.1. NPC faction conversion remains in planning. Workshop publication is pending. See [current status](CURRENT-STATUS.md) for the distinction between development gameplay evidence and the release rebuild.

## Published snapshot — 0.6.10

The maintainer confirmed Workshop publication of 0.6.9 and then 0.6.10. The 26 December 2026 mirror has a one-time exception to the seven-day interval. The standing schedule and publication requirement remain unchanged.

This snapshot includes the revised changelog and dual-version cover. It replaces the shared library with branch-specific builds. The published package inventory contains 15,091 files. Existing repository-only records and previously sanitized artwork are retained. C7 acceptance covers the development builds. See [current status](CURRENT-STATUS.md) for validation limits.

| Artifact | SHA-256 |
| --- | --- |
| 0.15 library | B2DA7D1B556971E3F7DE8CB37B5242547CB9BDFA01E005A3E2C193F8DDB2982E |
| 1.0 library | 3FF5BEE208DF52966145C14F83A686B8391D18CE9C81E53E034F9BA1F548A098 |
| ModCover.jpg | 28149855663BCE9CF9A182924AAC8F7F7A7CBFDB5FDF91F67F28CCB9202D59AC |
