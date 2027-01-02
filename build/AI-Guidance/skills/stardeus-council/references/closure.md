# Mandatory independent Closure/Postmortem

The Coordinator must obtain this review before every intended final council report, including successful, partial, blocked, and handoff outcomes. Interim progress and specialist replies do not each require closure. User cancellation and platform limits take precedence; never imply a reviewer ran when it did not.

## Dispatch

Spawn a fresh `closure_postmortem` subagent with a fresh/minimal context where supported. Send:

- The user's active request, acceptance criteria, relevant steering, and existing authorization.
- The live AGENTS.md path, this reference, and other applicable workspace instructions.
- The task record, coverage table, selected-agent results, and unresolved disagreements.
- Actual evidence locations, final changes/diff, exact artifact/version identities, log/test records, and rollback location if relevant.
- The expected final claims, explicitly labelled as claims to verify rather than established conclusions.

Assignment: independently read the live guidance and inspect material underlying evidence. Compare request, authorized scope, performed work, final artifacts, and claimed validation. Do not merely paraphrase specialist or Coordinator summaries. If evidence cannot be accessed, identify the coverage gap. Do not modify the reviewed mod, perform missing gameplay tests by manipulating state, contact other chats, or recursively invoke another council.

For a small request, the inspection and report can be brief. For substantial changes, inspect the final diff and evidence for consequential claims; do not silently elevate a sample to exhaustive review. The reviewer has not authored the implementation or either feasibility proposal.

## Review questions

1. Was the active request addressed within authorized scope, preserving existing changes and player/author intent?
2. Were relevant Core, target-mod, other-mod, binary, definition, ownership, and dependency checks performed or honestly limited?
3. Were applicable AGENTS.md steps assigned and accounted for, with valid reasons for non-applicable work?
4. Do findings and decisions follow their evidence, including unresolved dissent and alternative causes?
5. Do build/test/log/gameplay claims apply to the exact final artifact and scenario? Have affected earlier results become stale?
6. Are save/state, cleanup, failure/retry, optional-dependency, performance, and recovery risks covered where applicable?
7. If deployment/release occurred, are authority, exact targets, version/package/parity, rollback, and fresh-load requirements accounted for?
8. Does the user-facing account distinguish completed work from pending acceptance, and avoid exposing private data in public evidence?

For compatibility guards, explicitly check the method-specific rule in AGENTS.md: no DLL/MVID/token/version/offset or whole-method hash approval gates; exact signatures and relevant behavioral assumptions are validated, with scoped native fallback on uncertainty. Do not mistake report/package hash pins for runtime guards.

For PNG footprint tasks, follow [png-assets.md](png-assets.md): verify tool pin/provenance, authorized scope, independent sample/metadata preservation and measured savings. Setup fixtures do not establish real-asset savings or runtime rendering, and setup does not authorize bulk assets or hook installation.

## Return contract

Return a compact, task-sized report containing:

- **Scope and baseline:** request, named mod(s), versions/identities actually examined, and omissions.
- **Outcome:** findings and affected features; changes made or read-only status.
- **Evidence:** exact inspected artifacts and relevant check results. Separate source-reviewed, binary/reference checks passed, build passed, automated tests passed, package/live parity verified, fresh startup verified, specified gameplay scenarios validated, user acceptance confirmed, and published by user. Use only supported statuses.
- **Coverage gaps and dissent:** consequential skipped checks, contradictions, open hypotheses, and unsupported final claims.
- **Remaining work:** concrete next checks, who can perform them, required user decisions, and recovery/rollback details when relevant.
- **Incident postmortem when applicable:** demonstrated cause and contributing conditions, how the fix addresses them, and a suitable prevention/regression measure. If the cause is unresolved, say so. Successful research or design tasks do not need an invented incident cause.
- **Closure verdict:** one of `Ready to report`, `Ready to report with pending work`, or `Corrections required`, with reasons. This verdict evaluates report accuracy and task evidence; it is not permission to deploy, publish, or expand scope.

## After the review

The Coordinator resolves authorized actionable corrections or retains them explicitly as outstanding. Recheck with closure after changes to material evidence, artifact identity, scope, or final completion claims. Cosmetic wording changes that preserve the reviewed meaning do not require another full review.

Do not close a loop by calling missing runtime evidence a pass. When outside access or a user action is required, an honest partial report can use `Ready to report with pending work`; it must state the exact missing acceptance steps. If a `Corrections required` issue cannot be remedied within scope, obtain a recheck of the accurately limited final claims rather than concealing the issue or repeatedly retrying unchanged work.

The Coordinator presents the consolidated report and identifies the independent closure outcome. It may explain a disagreement but preserves the reviewer's consequential findings. Lessons are suggestions only: do not automatically change memory, AGENTS.md, skills, settings, or unrelated mods.
