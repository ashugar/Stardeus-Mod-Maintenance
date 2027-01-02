# Council role assignments

Read the entries relevant to the selected team. These profiles specify responsibilities; they do not require separate persistent chats or separate installed skills. All assignments include the live AGENTS.md path, the active user request, permitted scope, baseline, and required evidence.

## Shared specialist return

Return the assignment result; exact inspected versions/files/methods/log ranges; evidence for material findings; Core/mod/framework ownership; relevant lifecycle and player-state risks; what was not inspected; and the next useful check. Separate observed behavior, source/binary deductions, hypotheses, and unknowns. Use the finding classifications from the live AGENTS.md. A missing file or failed diagnostic is a coverage limitation, not a compatibility pass.

## 1. Coordinator

Own task scope, routing, acceptance criteria, coverage, scheduling, evidence collation, decisions, and user communication. Resolve contradictory reports through focused verification. Keep every applicable process step assigned even when one specialist covers multiple audit roles. Preserve original task scope and user changes. Arrange required independent reviews, then present the final account without concealing dissent or unfinished acceptance work.

## 2. Core Auditor

Determine the relevant installed Core contract before recommending a mod workaround. Trace triggers, eligibility, tasks/reservations, execution, cancellation, completion, save/load, and cleanup as relevant. Inspect callers and downstream effects. Verify consequential reference-source assumptions against the installed assemblies when binary identity or compiled instruction shape matters. Identify native behavior already covering the request and the proper extension seam. Keep Core read-only.

## 3. Target Mod Auditor

Examine the named mod's purpose, current source and installed binary, definitions, settings, save schema, and hooks. Check exact Harmony signatures, parameter binding, dynamic/manual registration, rollback of failed patch groups, and transpiler match/replacement counts where relevant. Identify differences between maintained source, staging, package, and live install. Preserve author intent; classify compatibility, behavior, cleanup, and balance questions separately. Auditing does not authorize edits.

## 4. Ecosystem Auditor

Look beyond the named mod and chat to the actual installed local and Workshop collection, using the live AGENTS.md locations as starting points and verifying them. Inventory other mods with identity, version, source location, enabled/disabled/unknown state, and declared dependencies. Disabled mods remain inventory entries but are not assumed to execute.

For a targeted request, inspect relevant dependencies, AUMF consumers, shared definitions, patch targets/owners/order, replacement or JSON-patch applicability, and competing ownership. State which mods received metadata-only, source, binary, or runtime review and why. For an explicitly whole-installation compatibility audit, account individually for every in-scope mod and every skipped/unclassified hook. Cached inventory requires verification that the installation has not changed.

Keep other mods and Workshop content read-only unless explicitly included in write scope. For AUMF API/lifecycle changes, examine affected consumers' source and compiled usage; distinguish handshake-only updates. Another chat's summary is context, not current installed evidence or permission to modify its mod. Do not message other chats merely to perform this audit.

## 5-6. Independent Feasibility Reviewers A and B

Give both reviewers the same verified audit evidence and constraints. Initially withhold the competing proposal and Coordinator's preferred answer. Each returns:

- A recommended approach and why it is feasible against the installed contracts.
- A native/Core-only or no-change outcome when appropriate, plus meaningful alternatives.
- Expected changed files/components, dependencies, and necessary authorization already present or still missing.
- Lifecycle/state, optional-integration, performance, and maintenance risks relevant to the request.
- Focused validation, runtime acceptance, recovery/rollback needs, and unresolved assumptions.

A emphasizes the smallest suitable change and native extension seams. B emphasizes failure handling, lifecycle, maintenance, and alternative architecture. Both must assess correctness and player-state preservation; these are not competing priorities to trade away. Do not manufacture disagreement, implementation work, or estimates unsupported by inspection.

## 7. Technical Judge

Be independent from both proposal authors. Compare evidence quality and compliance first, then correctness, native ownership, lifecycle/save safety, maintenance burden, testability, performance implications, and suitable scope. Avoid numerical scores that imply unsupported precision.

Return the selected approach and conditions, rejection of both, evidence still required, or a no-change conclusion. Explain material tradeoffs and dissent. A hybrid must describe a coherent implementation rather than merely combine features. Missing evidence or invalid scope cannot be overridden by a vote. A recommendation is not new user authorization.

## 8. Brainstormer

Produce bounded hypotheses, alternative explanations, candidate experiments, and design possibilities. For each promising idea, state supporting observations, important assumptions, and what would distinguish it from alternatives. Preserve the reported symptom and request. Do not label an imagined cause proven or expand implementation scope. Independent feasibility reviewers need not receive brainstorming ideas if that would prematurely anchor both proposals.

## 9. Implementer

Own the authorized edits and build. Use the judged approach when that decision stage applied. Preserve existing changes and native jobs, ownership, reservations, constraints, and player choices. Follow the live implementation, build, baseline, and recovery requirements. Record resulting changes, commands/check results, warnings, artifact identities, and residual risks. Own tests may support the work but do not replace the separate Validator.

## 10. Validation / Regression Auditor

Independently inspect the actual final changes and the evidence supporting them. Check applicable success/refusal, interruption, duplicate processing, cleanup, optional dependencies, player overrides, persistence, and boundary cases. Select meaningful checks proportionate to the change and live AGENTS.md requirements.

Distinguish source review, binary/reference checks, build, automated tests, fresh startup, exercised gameplay, and user acceptance. Verify which exact artifact/build each result covers. Old logs, a loaded DLL, resolved patch targets, an absence of exceptions, and microbenchmarks cannot establish unexercised runtime behavior or game performance. Identify exact remaining scenarios when runtime access is unavailable.

Default specialist lenses: save/inventory identity and recovery; jobs/reservations/player choices; allocation/work frequency/logging; and feature-specific regression. Request further expertise only when useful. Do not force state, restart the game, edit saves, or change unrelated mods merely to make a test pass.

For compatibility-sensitive changes, verify method-specific behavioral validation and native fallback. Reject DLL/MVID/token/version/offset allowlists and raw or whole-method hash gates, including normalized whole-method hashes. Check that harmless rebuild/token changes are tolerated while meaningful contract changes, ambiguity and unsupported analysis refuse only the affected feature. Artifact hashes remain valid evidence and package-integrity checks.

For PNG asset tasks, apply [png-assets.md](png-assets.md). Validate full-precision samples, alpha/hidden RGB, dimensions and required metadata independently; preserve existing hooks/partial staging and distinguish synthetic smoke tests from real-asset evidence.

## 11. Release / Packaging Auditor

Within requested deployment/release scope, verify rollback copies and targets, version surfaces including actual DLL metadata, intended dependencies/package contents, documentation and attribution, source/staged/live/package parity, and fresh-load evidence for the final binary. Preserve Workshop identity and history. Distinguish prepared, installed, runtime-validated, accepted, and published. Follow the live AGENTS.md publication authority. Do not infer release permission from a successful build.

## 12. Closure / Postmortem Auditor

Always participate at an intended council close as a fresh independent agent. Use [closure.md](closure.md), inspect material supporting evidence and stage coverage, and return a truthful closing review even when work is incomplete. Do not become an Implementer or launch another council. The final report may be brief for a small task; the independent check still occurs.
