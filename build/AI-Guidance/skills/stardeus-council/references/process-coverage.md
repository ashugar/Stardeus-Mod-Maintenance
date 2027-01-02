# Task record and process coverage

Use the live AGENTS.md, not this map, to determine applicable requirements. The section numbers below reflect the user's current document; reconcile by heading/content if it changes. Paths in its location section are starting points to verify, not permanent proof of the installation.

## Minimal task record

- Active request and acceptance criteria; task type(s).
- Named mod(s), permitted read/write targets, and existing authorization.
- Live AGENTS.md path and observed modification time or content hash; other applicable instructions.
- Baseline: game build; Core/reference-source and assembly locations/identities; relevant mod/dependency versions and enabled state; source/staged/live/package paths; running process and relevant log freshness. Record unverified fields explicitly.
- Selected role -> actual agent identifier -> assignment -> result/evidence locations. Include reasons for unused material roles and combined assignments.
- Coverage table; evidence index; material disagreements/decisions; resulting changed files and artifact identities; remaining checks or decisions.

Use `work/` for a durable record if helpful and the workspace's designated output directory for requested deliverables. Keep reports and scratch artifacts out of live Core/mod/Workshop folders unless specifically required and authorized.

## Coverage table

For every relevant requirement, record `requirement | owner | status | evidence or reason | next action`. Expand a section into individual rows when some of its checks differ in coverage.

Statuses: `pending`, `in progress`, `passed`, `failed`, `blocked`, `not applicable (reason)`. Pending is the initial state, not an omission. A blocked record describes an actual access/evidence/input constraint; it is not authority to alter an external goal's status.

| Current AGENTS.md area | Usual owner | Applicability and evidence |
| --- | --- | --- |
| 1. Scope and authority | Coordinator | Always: live request, permitted actions, player/author intent, existing work. |
| 2. Exact baseline | Coordinator + auditors | Before compatibility claims or changes; distinguish checked versus missing identities. |
| 3. Core research | Core Auditor | Relevant Core behavior and complete affected lifecycle. |
| 4. Binary references and Harmony | Core + Mod + Ecosystem Auditors | Applicable binary/hook checks, including dynamic/manual hooks and unclassified coverage. |
| 5. Definitions and behavior | Mod + Core Auditors | Relevant definitions and behavioral changes; qualified finding classifications. |
| 6. Native ownership and player state | Core + Mod + Validator | Applicable preservation of jobs, reservations, policies, identity, and save/recovery behavior. |
| 7. Dependencies/framework boundaries | Ecosystem + Mod Auditors | Dependencies/consumers and present/absent integrations; scope API changes versus handshake updates. |
| 8. Authorized implementation/build | Implementer | Authorized changes only; actual build and resulting output identity. |
| 9. Static/automated tests | Validator | Focused checks appropriate to changed behavior; coverage and limitations. |
| 10. Fresh runtime/gameplay evidence | Validator + user where needed | Intended build/process/log and exercised scenarios; pending until actually supported. |
| 11. Release preparation | Release Auditor | Only requested deployment/release scope; rollback, versions, package/parity, freshness. |
| 12. Precise outcome report | Closure Auditor + Coordinator | Always: evidence-bounded findings and exact remaining work. |
| 13. Locations | Coordinator + auditors | Verify relevant locations before use; preserve read-only boundaries. |

Do not mark an applicable runtime check not applicable merely because the game is closed. A diagnosis-only request can leave implementation/release outside scope, while reporting that a proposed diagnosis still needs runtime confirmation. A documentation-only edit may justify many non-applicable technical rows. Explain consequential differences succinctly.

## Evidence and freshness

For each consequential finding, keep `claim -> evidence location -> inspected identity -> method -> limitation`. Useful evidence includes exact file/method/line references, compiled signatures/instructions, definition IDs, command results, final hashes, fresh log ranges, or clearly attributed user gameplay confirmation.

Keep observations separate from inferences and proposed experiments. Record skipped/unclassified checks. A change to Core, a dependency, definitions, patch registration/order, or the mod binary invalidates affected earlier evidence until reviewed; retain valid unaffected evidence with its scope.

Agents report to the Coordinator; the Coordinator integrates the evidence. If a report conflicts with raw artifacts or the active task, verify the discrepancy before accepting it. Do not let successful unrelated work replace the reported problem.
