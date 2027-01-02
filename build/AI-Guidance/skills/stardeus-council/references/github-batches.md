# One GitHub PR for overlapping Workshop tasks

Use this by default for authorized Workshop changes in ashugar/Stardeus-Mod-Maintenance. Respect explicit standalone or narrower instructions. Keep read-only work, private mods and unrelated repositories out. This is the user's standing exception to per-task PR submission for concurrent work. Each task still pushes its own branch. The batch integration branch is the task branch submitted to main. All other live instructions apply.

## Register before editing

Verify origin, current main and the canonical checkout. Use separate linked worktrees and task branches from current main. Compare git rev-parse --path-format=absolute --git-common-dir with the canonical checkout. The queue coordinates only participating chats sharing this directory on one machine. Independent clones, existing PRs and chats already underway are invisible. Check existing branches, PRs and worktrees for overlaps. Never silently enroll another chat, absorb an existing PR, or assume an unregistered task is done.

Use PowerShell 7 and the installed helper from inside the worktree. Run each command at its indicated stage. Use a unique task ID, retain the returned batch ID and store private evidence outside the repository in a durable location accessible to other participants.

~~~powershell
$p = "$HOME/.agents/skills/stardeus-council/scripts/pr-batch.ps1"
& $p status
$task = 'mod-unique-task-id'
$batch = (& $p join $task -Note 'Mod, owned paths, branch, base SHA, scope, deployment limits and evidence path' | ConvertFrom-Json).id
~~~

Inspect the roster after joining. Resolve overlapping file ownership before editing. Defer dependent edits until their prerequisite is available. Never overwrite another task's work. Do not combine incompatible publication, review or deployment constraints. Isolate explicitly separate PRs and refresh main before processing them. On queue failure, preserve work, diagnose and retry. Do not bypass uncertain ownership.

## Hand off a completed contribution

Finish applicable dual-version checks, independent validation and contribution closure. Push the reviewed task branch and verify its remote tip equals clean local HEAD. Record base, tip, intended paths, checks, artifact hashes, dependencies, rollback and authorized deployment instructions in the private evidence. Record pending runtime checks separately. Pinning a commit freezes the contribution. Do not advance it while ready.

~~~powershell
& $p ready $task $batch -Commit (git rev-parse HEAD) -Note 'Branch, verified remote SHA, validation and handoff evidence path'
& $p claim $task $batch
~~~

Every ready participant attempts claim. Re-read status after contention. The first successful claimant of the oldest fully ready batch becomes sole integrator. A single participant proceeds immediately. New arrivals after claim join the next batch. Only act on a successful claim with matching owner and batch. If others are working, report the contribution as ready with PR, merge and deployment pending. The last ready participant normally handles integration. No chat messages, background watcher or automatic wakeup are implied.

Use hold with a reason before revising an unclaimed contribution, then revalidate and mark ready again. A blocked or silent task remains outstanding. Use withdraw only for an explicitly cancelled or excluded contribution, with evidence. Recheck dependencies and try claim again from a remaining ready task. Never expire someone by age. For a claimed batch, the owner must first stop integration and release it. If interrupted, inspect actual remote state and resume under the recorded task ID only after confirming the original worker is inactive. Preserve the queue and history.

## Process exactly one PR

1. Re-read status and handoffs. Verify every active member is ready, authorized and independently reviewed. Fetch current main and compare every remote tip to its pin. Check for existing integration branches and PRs, including merged ones. Resume by batch ID. Stop on drift, missing evidence, scope changes or uncertain ownership.
2. For one task use its branch if current and suitable. Otherwise use a dedicated clean worktree and branch named council/batch-<batch-id> from current main. Merge only the pinned contributions in dependency order. Check the complete diff against the union of authorized paths. Route semantic conflicts to the responsible task for revalidation. Never blindly select a side, include unrelated commits or force-push.
3. Repeat affected builds, cross-mod and packaging checks for both targets on the combined result. Obtain independent validation. Push and open one PR into main only after all contributions are complete. Include per-mod scope, tests and pending work, keeping private records out. Recheck current main, PR head, checks and required reviews before normal protected merge. Refresh and retest affected work on drift. Respect open-only requests. No direct main pushes or protection bypasses.
4. Verify merged contents and follow each task's recorded deployment authority. Only perform authorized per-mod installation with fresh live drift checks, rollback and hash verification. No Workshop publication. Report PR, merged SHA, deployment and remaining checks per mod. Perform automatic remote contribution cleanup below, then obtain independent closure for the combined outcome. Recheck after material corrections.

~~~powershell
# Choose one outcome. Keep existing PR and branch identities in the note.
& $p release $task $batch -Note 'Paused, reason, remote state and exact next step'
& $p finish $task $batch -Note 'Verified final disposition, PR, SHA and per-mod evidence'
~~~

Release preserves the sealed roster for retry. Never release while another merge or auto-merge can proceed unattended. Finish only after authorized processing is accounted for. Re-read status after finish or withdrawal. If the next batch is ready, continue as its integrator under a ready member's recorded handoff using that member's task ID, with the same claim check. Otherwise the next ready participant or resumed council handles it. On resumption reconcile existing PR, merge and deployment evidence before repeating any step. Report unresolved blockers and exact resume state. The helper serializes local claims only. It cannot enforce GitHub behavior or revive stopped chats.

## Automatic remote contribution cleanup

The integrator performs this step after a verified merge, before combined closure and finish. This is standing authorization for eligible GitHub contribution branches only. It applies to single and combined PRs unless the user limits cleanup. No scheduled job or separate confirmation is needed. The queue helper records outcomes. It does not delete refs.

1. Identify each included task from the claimed roster and its reviewed handoff. Record the verified origin fetch and push URLs, exact source branch, full pinned tip, reviewed contribution base (fork point), PR number, reviewed PR head, merge result and fresh main SHA. Use each task's actual PR for separately merged work. Never infer ownership from a name, age or branch list. Exclude withdrawn, private, unrelated, protected, default, main, integration-only and user-retained branches. Preserve local branches, worktrees, tags and recovery evidence.
2. Confirm GitHub reports the expected PR merged into this repository's main at the reviewed head. Fetch main and confirm the actual merge result is an ancestor of current origin/main. For squash or rebase, use the resulting commit on main. Check every contribution's complete base-to-pin delta against both the merged result and current main. Include binaries, file modes, additions, deletions, renames and shared files. Ancestry, a closed PR, passing checks or a patch ID alone cannot prove retained changes.
3. For a conservative proof, compare each changed path's complete tree entry at the pin with both destinations, including expected absence. For shared files with unrelated edits, compare every intended hunk, keyed row and removal against both destinations, with exact binary and mode checks. Record the evidence. A clean no-change merge simulation can corroborate this. If any change is missing, reverted, ambiguous or superseded without exact proof, retain the branch. Never resolve uncertainty by editing main.
4. Recheck active queue entries, branch ownership, in-progress work and open PRs using the branch as head or base. Skip reused, active or uncertain refs. Verify the remote tip still equals the pin. Record absent refs as already removed only after a successful query. Preserve a private verified recovery bundle containing the pinned commits before deletion. A local worktree at a finished pin can remain intact.
5. Immediately recheck origin, main and source tip. If main moved, repeat verification. Delete only the exact eligible remote ref with a lease on its full reviewed SHA. Run separately per branch. In PowerShell 7, use the verified short branch name and full pinned SHA.

~~~powershell
$ref = "refs/heads/$branch"
git check-ref-format $ref
if ($LASTEXITCODE -ne 0 -or $branch -ieq 'main' -or $pin -cnotmatch '^[0-9a-f]{40}$') { throw 'Invalid cleanup target' }
git push "--force-with-lease=${ref}:$pin" origin ":${ref}"
if ($LASTEXITCODE -ne 0) { throw 'Cleanup failed. Preserve the branch and investigate.' }
git ls-remote --heads origin
if ($LASTEXITCODE -ne 0) { throw 'Remote verification pending' }
~~~

The lease guards deletion against concurrent pushes. Never rewrite history, use wildcard deletions, bypass protections or retry against a new pin. Confirm main still exists and the exact deleted ref is absent from the fresh listing. If a branch reappears, preserve it. Record deleted, already absent, retained or unverified per branch with reasons, evidence and recovery location in private records. Include dispositions in the finish note, independent closure and final report. Continue independent eligible cleanup and deployment if one deletion fails. On interruption, reconcile remote state before retrying. Never claim a clean remote without checking it.
