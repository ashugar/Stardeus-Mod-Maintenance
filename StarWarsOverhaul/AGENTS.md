# Star Wars Overhaul repository mirror policy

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