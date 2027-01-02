---
name: stardeus-png-maintenance
description: "Reduce Stardeus mod PNG footprint with the pinned local oxipng workflow, explicit asset scope and independent image-preservation checks. Use for PNG size audits or authorized optimization; setup alone does not authorize asset edits or hook installation."
---

# Stardeus PNG maintenance

Read the current AGENTS.md at the repository root and the maintained checkout's build/ModMaintenance/PngOptimization.README.md before selecting assets or options. The adjacent Oxipng.tool.json is the authoritative pin and conservative preset. If the checkout moved, verify its origin and locate that guide; do not use a stale duplicate.

Distinguish setup, copy-only measurement, authorized asset changes, hook integration, deployment and publication. Stay within the user's current scope. Use authoritative development source, preserving live differences, private local-only mods and SWO's publication/mirroring policy.

Resolve the executable beneath LOCALAPPDATA from the manifest; check its SHA-256 and exact version. Retain upstream license and provenance. Do not change global PATH, download latest silently or bundle the executable into mods.

Begin with the pinned -o 2 --nx --interlace keep preset and explicit private input/output copies. No --alpha, --scale16, stripping, repair, forced output, format conversion or resizing without separate review. Retain originals, reject failures and independently compare original-precision samples, alpha/hidden RGB, dimensions and required metadata. APNG/frame/timing and special chunks require separate support. Preview representative textures; static checks are distinct from runtime acceptance.

Record explicit file lists, per-file bytes/savings/hashes, tool hash/version/arguments, preservation findings and gaps. Keep originals for unchanged/larger or unverified outputs. Synthetic setup fixtures are not a general image validator or evidence of real-asset savings.

Preserve the privacy hook and partial staging. Do not install hooks or git-add entire partially staged files as an optimization side effect. Follow current protected review, rollback, deployment and publication instructions when those stages are authorized. Do not launch or stop Stardeus.
