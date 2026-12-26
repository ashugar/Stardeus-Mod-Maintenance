# Orbotron Upgrades 2.4.0

This Stardeus v0.15 and v1.0 compatibility update preserves the original Orbotron mod's additional jobs and abilities. Full credit for the original mod belongs to its original author: https://steamcommunity.com/sharedfiles/filedetails/?id=3318634071. The existing Workshop identity and compatibility-update attribution remain in ModInfo.json.

## Restore missing jobs on an existing mind

Select one active, living player-owned **Orbotron mind**. If eligible and any job in its current configured starter list is absent, the native action bar offers **Restore jobs**. Review the listed missing jobs and choose **Restore** or **Cancel**.

On **v1.0**, Core checks both the mind's age and the body's life stage. If any missing job is age-restricted, the whole mind is skipped, including in the action count. Try again when the mind and body qualify. Combat uses Core's separate fighting rules.

You can also select multiple Beings, including **Select all** in **Worker Robots**, and use the same **Restore jobs** action. One preview shows how many eligible Orbotron minds and missing job records will be restored. Other robots/beings and already-complete minds are counted and skipped. Eligibility follows the mind's species and player ownership, so another species' mind in an Orbotron frame is not a recovery target.

**Restore jobs ×N** counts only eligible Orbotron minds with missing configured jobs when the action menu is built. The Beings panel and the preview's **Selected** total still describe the full selection, including skipped beings. A complete or ineligible mind does not contribute to the action badge. A selection with no eligible incomplete Orbotron minds has no Restore jobs action. Confirmation rechecks the captured targets before modification.

The confirmation applies only to the displayed subset of the captured selection. Changing membership, losing the initiating action or changing the game invalidates it; sorting the same selected beings does not add targets. Every confirmed mind is checked before recovery starts, then each pending mind is checked again. Existing skill values and priorities can change naturally without recovery overwriting them.

A batch keeps earlier successful restorations if a later mind cannot be restored. Clean local refusals/rollbacks are reported while other valid targets can continue. Incomplete cleanup or a failed native refresh stops the remainder with explicit recovery guidance. Results show actual restored jobs, refusals and unattempted minds. There is one confirmation and one result, rather than a popup per mind. Cancel performs no recovery.

- Only genuinely missing job records are created. Present jobs keep the same records, learned levels, progress, daily XP, flags and priorities, including disabled/incapable jobs and Skill Cap Mod's exact learned values.
- New capable skills start at level **1**. Role/trait skill bonuses and old random generation rolls are not reapplied. Current native role/trait incapability remains level 0; native love/incapability rules still apply to new jobs.
- New public jobs start **off**, so choose their priorities in the normal Jobs interface. A newly missing internal **Task** is enabled at native priority 3; an existing Task is never changed.
- Missing or unusable body parts still prevent the corresponding work. Adding a skill does not grant an ability, replace a part, clear a restriction or force a task.
- Restored skills can affect passive combat bonuses even while new public jobs are off. Any conflicting remaining history for a genuinely missing job is replaced by its new initialization; unknown past experience is not reconstructed.
- Complete minds are unchanged. There is no automatic on-load repair or global sweep. Detached/stasis/dead/hidden minds, nonplayer minds and mismatched identity records are not recovery targets. An Orbotron mind transferred into another body can qualify; an unrelated mind in an Orbotron frame cannot.

The action uses Core's native selection, pooled buttons and confirmation popup. It does not use the developer console, Harmony, AUMF or a Skill Cap Mod API. Optional Skill Cap Mod receives new slots through its existing native Level setter hook; no other mod is changed. The single and batch paths share a transient invocation guard. A batch confirmation can execute only once and cannot silently gain newly eligible targets after preview.

After recovery, only newly available actions belonging to the restored jobs are added to that being's native action cache. Existing actions, their order and the native running-action flag are preserved. The action index is marked for rebuilding without cancelling current goals or reservations.

## Compatibility and validation

Recovery validates exact native signatures and the insertion, ownership, initialization, affinity, ability and refresh behavior it directly relies on. Module identities, assembly versions and whole-method hashes do not approve recovery. Harmless metadata rebuilds can remain supported. A missing, ambiguous, meaningfully changed or unrecognized required contract disables only recovery with a bounded method-specific startup diagnostic. The two additive JSON patches and spawn/progression operation are unchanged.

User gameplay validation of **2.1.1 on rc344.3226** confirmed restoration on an existing Orbotron mind in a separate save, preservation of existing skill values and job priorities, and persistence after saving and loading. Earlier 2.1.0 recovery was also accepted on rc335.3217. The user also confirmed 2.2.1 mixed-selection counting and Orbotron-only restoration on the earlier supported Core. On 2.3.0 the user confirmed preservation of skills and priorities after save/reload and Orbotron-only counts and restoration in mixed selections. Verify startup, preview, cancellation, restoration and save/reload separately for each 2.4.0 build on a disposable save.

The portable harness source-links the actual production coordinator and checks selection snapshots/filtering/deduplication, stale/consumed confirmation, reentrancy, per-target revalidation, every recovery outcome and bounded summaries. Callback fixtures do not prove native eligibility or Unity behavior. Separate compiled checks for 2.3.0 covered missing-only restoration, unchanged existing records/priorities, restrictions, rollback, native synthetic persistence and action-cache preservation, with Skill Cap 0.1.4 semantics and without that dependency. Synthetic native tests use a private managed substitute for Unity's native string-hash primitive and directly invoke the compiled new-slot setter integration; they do not exercise actual Harmony, the native interface or Skill Cap's full save component.

The build maps debugger document paths to portable paths instead of retaining private local build folders. Recovery does not reset existing values or override native load rules or other mods' normal UI/save processing. Repeated native job-matrix redraws can affect large-batch responsiveness; no in-game performance measurement is claimed.

## Saves and rollback

Save separately before using recovery. Added jobs are saved normally by Core and optional Skill Cap Mod; removing the DLL or reverting configuration does **not** undo jobs already saved. Restore an untouched pre-recovery save for exact rollback. Do not delete newly restored jobs after training them or changing their priorities as an assumed lossless reversal.

A precommit insertion failure removes only this operation's own new records. An incomplete cleanup is reported explicitly. After structural success, a refresh failure is reported as **jobs restored, refresh failed**; committed records are retained because native observers may already have seen them. Existing player orders, reservations, inventory, roles/traits, species and ownership are not rewritten.

## Source and build

`Code/RecoveryNativeContracts.cs` and its contract groups validate only the native behavior recovery uses, caching reflection facts without world or being references. `Code/RecoveryService.cs` owns the narrow missing-only planner/transaction. `Code/RecoveryTarget.cs` checks native state/identity and refreshes the actual owning body. `Code/RecoveryBatch.cs` adapts native selection/eligibility to the transient coordinator in `Code/BatchRecovery.cs`; `Code/RecoveryResult.cs` shares the unchanged per-mind result types. `Code/OrbotronRecoveryAction.cs` registers the user-triggered native action. `Code/AssemblyInfo.cs` contains explicit 2.4.0 assembly/file/informational metadata. `Tests/` contains the portable source-linked harness and is not runtime payload.

The runtime payload includes both versioned DLLs, shared patches and public documentation. Maintained Code sources, project and build script are in the repository; legacy source/build files in a live installation are not selected by the runtime installer.

Build twice from this directory, supplying the matching Managed assemblies for each target. The PowerShell helper uses the installed .NET SDK compiler directly with no NuGet restore. It refuses to run while Stardeus is open.

```powershell
./Build.ps1 -GameTarget 0.15 -ManagedPath $Managed015
./Build.ps1 -GameTarget 1.0 -ManagedPath $Managed10
```

For MSBuild, set `GameTarget` and `StardeusManagedPath` accordingly. Both routes use net481/x64, embedded portable symbols with mapped paths, and non-copying references. Only the 1.0 build defines `STARDEUS_1_0_OR_NEWER`. The single package has one DLL each in `0.15/Libraries` and `1.0/Libraries` with no root DLL. Keep Core, Unity, optional integrations, tests and build caches out of the package.

## Changes

2.4.0 ships separate builds with shared species patches. The v1.0 build validates native job age restrictions and combat eligibility. The v0.15 build keeps the earlier recovery rules.

2.3.0 replaces the module-identity gate with narrow method-specific behavioral contracts and bounded symbolic control/data-flow analysis. It retains the missing-only transaction, eligible-mind count, existing records and player priorities. A failed required contract disables only recovery. Current native arrays/curves, abilities, spawn operation, attribution and Workshop identity are preserved. Saved minds change only after explicit confirmation. See CHANGELOG.md for release history.
