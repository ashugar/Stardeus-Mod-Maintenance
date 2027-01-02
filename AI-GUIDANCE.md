# Stardeus AI starter kit

Start with [AGENTS.md](AGENTS.md). It explains how to inspect an installed game, distinguish source from deployed binaries, preserve saves and test a mod. The examples below work as a reading list even if your assistant has no skill loader.

## First session

1. Use a separate development checkout. Read [the build guide](BUILDING.md) and the instructions in the mod you are working on, such as [Star Wars Overhaul](StarWarsOverhaul/AGENTS.md). Resolve your own game, user data and Workshop paths using section 13 of AGENTS.md. Keep personal paths and logs out of commits.
2. Open the [Council](build/AI-Guidance/skills/stardeus-council/SKILL.md) and [PNG maintenance](build/AI-Guidance/skills/stardeus-png-maintenance/SKILL.md) skills. To install, copy the two directories under [skills](build/AI-Guidance/skills/) into your assistant's skill search path, preserving their subdirectories. For Codex you can use `$HOME/.agents/skills/`. Review existing copies before replacing them. Reload your skill list and confirm both names appear.
3. For a different repository, adapt the origin, mod scope, supported versions, review rules, local paths and publication permissions first. This sample grants no permission to push upstream, delete branches, run the game or install changes. Disable any workflow you cannot support. Without independent agents, label your results as a single review and leave independent closure pending.
4. Start with a read-only request. For example, “Use stardeus-council to inspect Auto Hauling for compatibility with both supported Stardeus versions. Show the evidence for each version and flag anything that still needs a game session. Do not edit or launch anything.”

## Choose a workflow

| Task | Read |
|---|---|
| Assign specialists, track work and check conclusions | [Roles](build/AI-Guidance/skills/stardeus-council/references/roles.md), [coverage](build/AI-Guidance/skills/stardeus-council/references/process-coverage.md), [independent closure](build/AI-Guidance/skills/stardeus-council/references/closure.md) |
| Investigate a regression | [Evidence tools](build/ModMaintenance/EvidenceTools.WORKFLOW.md), [memory and reload analysis](build/AI-Guidance/skills/stardeus-council/references/memory-churn.md) |
| Review artwork | [PNG review](build/AI-Guidance/skills/stardeus-council/references/png-assets.md), [pinned optimizer](build/ModMaintenance/PngOptimization.README.md) |
| Coordinate multiple chats | [Batching and branch cleanup](build/AI-Guidance/skills/stardeus-council/references/github-batches.md), [local queue helper](build/AI-Guidance/skills/stardeus-council/scripts/pr-batch.ps1) |
| Submit, validate or install changes | [Automation](AUTOMATION.md), [privacy checks](build/RepositoryPrivacy/README.md), [maintenance tooling](build/ModMaintenance/README.md) |
| Review the whole collection | [Weekly audit prompt](build/AI-Guidance/Weekly-Audit.md) |

## Maintaining this mirror

The original maintainer uses local instructions and installed skills as sources. Readers using the repository copies can skip this step. No scheduled service is installed.

From a reviewed checkout of current main, run the following in PowerShell 7.2 or newer. The default check does not write files.

~~~powershell
pwsh -NoProfile -File ./build/AI-Guidance/Sync-Guidance.ps1
~~~

The script compares the local instructions and explicit skill file list, normalizes paths and line endings, and retains the repository-only section of AGENTS.md. Override source locations with `-Instructions`, `-Council`, `-Png` and `-Audit`. Inspect any remaining private paths manually. If a source is missing, restore it or review the removal. For new skills or files, review them and extend the allowlist and index deliberately. The weekly audit uses a change checksum only. On drift, adapt the public template manually and refresh the checksum from the quoted prompt value with LF line endings after review. Never export a raw automation, local history, account settings or private evidence.

For an authorized update, follow the [batch guide](build/AI-Guidance/skills/stardeus-council/references/github-batches.md). Compare public edits since the last sync with local changes before writing. In a clean dedicated task worktree run the same command with `-Write` to regenerate the listed files. Review tracked and new files, validate links and PowerShell syntax, run the default check again and follow the repository privacy and protected PR process. The script never stages, commits, pushes, deploys or deletes files. Read-only tasks report drift for a later authorized run.
