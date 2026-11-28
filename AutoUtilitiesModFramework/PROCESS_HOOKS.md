# Process hook groups - AUMF 1.5.0

`AutoUtilitiesApi.EnsureProcessHooks` is an **opt-in installation helper**, not
a world manager, universal event dispatcher or automatic fix for other mods.
Existing consumers keep their existing behavior until their own authors migrate
them. The feature catalog ID is `ProcessHookGroups`.

The intended benefit is to avoid unnecessary removal/reinstallation of suitable
Harmony hooks when loading another world. Centralizing the housekeeping makes
future shared corrections easier to distribute. It does not establish a memory
saving, repair already-retained Harmony history, or make unsafe consumer code safe.

## Ownership and supported scope

AUMF owns immutable hook declarations, process-level installation bookkeeping,
membership checks, collision refusal and best-effort narrowly scoped cleanup
after failed installation. AUMF does not retain consumer callbacks or world
instances. Static patch methods can still retain unsafe state themselves;
preventing that remains the consumer's responsibility.

Consumers own exact targets/signatures, patch behavior, Core and optional-mod
compatibility, native fallback, settings, world identity/readiness, listeners,
caches, operations, reservations and save-state cleanup. Keep these separate:

1. Hooks are installed in this process.
2. The current configuration and other patches are compatible.
3. The particular world from the actual call is ready for this feature.

Success here establishes only the first item at the time of the check.

Supported descriptors explicitly name one original `MethodBase` and one static,
non-generic `MethodInfo` on a non-generic declaring type per patch kind. Prefix,
postfix, transpiler and finalizer are
supported. At most one patch of each kind may target an original within one group;
the kinds for that original are submitted together. Multiple originals are changed
sequentially. Stable existing Harmony owner IDs, priorities and before/after lists
must be preserved. Ordering collections are copied; declarations cannot be mutated
after construction. Harmony's default-priority sentinel `-1` is normalized to its
effective priority `400` before installation and comparison.

There is no `PatchAll`, annotation discovery, dynamic patch factory, reverse patch,
generic dispatcher, automatic retry, unload/dispose/reset operation, or global
Harmony interception. Open generic and transient/dynamic method identities are
not supported. Generic patch methods and patch methods on generic types are also
refused, including closed constructions: the installed Harmony metadata cannot
reliably retain their generic context. Resolve exact overloads explicitly before
registration; a stable closed original target still needs consumer review.
Resolve methods on their actual declaring type, not inherited reflected aliases;
those aliases are rejected for both originals and patches before mutation.

## Important safety limits

**A group is not an atomic transaction.** Hooks may run before the complete group
has been installed. Transpilers run while Harmony generates replacements; the
resulting instructions need not obey an external enabled flag. Only migrate a
group whose author has reviewed safe partial installation and its failure path.
Groups that cannot satisfy this requirement must retain another implementation.

Call on the game thread during a quiescent initialization phase, with no concurrent
foreign patch mutation. AUMF serializes its own operations and rejects reentrancy;
its lock cannot stop another mod from changing Harmony. Do not call per frame,
inside a patch/transpiler, or during teardown.

The combination of consumer ID and group ID identifies an immutable registration.
Do not reuse it with a different owner, targets or ordering. Groups of the same
consumer may share an owner only when their `(original, patch method)` pairs are
disjoint. Different registered consumers cannot claim the same owner. A pair must
also be unique across kinds and groups. AUMF refuses pre-existing occurrences of
that pair under any owner; it does not silently adopt externally installed hooks.

This exclusivity is important: Harmony's method-based removal is broader than a
single owner or kind. On failure, AUMF must not remove a pair that has acquired
ambiguous or foreign membership. It never uses owner-wide `UnpatchAll`.

After a successful installation, repeated calls check retained membership,
priority, ordering directives and recorded insertion index without repatching.
Changes to other mods' distinct patches are not automatically certified compatible.
Even unchanged priorities can behave differently when insertion order changes.
Shared targets still need consumer-level ordering and gameplay review.

## Consumer integration

Build against AUMF 1.5.0 externally with `Private=False`, declare the dependency,
and use the existing four-argument registration handshake with tested framework
level `1.5.0`. Do not simply change the version string without migrating and testing.

```csharp
// During initialization, after consumer compatibility checks and with this
// consumer's world behavior still disarmed. Resolve these MethodInfos against
// the exact installed Core and consumer assembly; do not use name-only overloads.
MethodBase original = ResolveReviewedOriginal();       // consumer-owned
MethodInfo postfix = ResolveReviewedStaticPostfix();  // consumer-owned

var group = new ProcessHookGroup(
    ConsumerId,
    "Events",                    // stable group ID
    "existing.author.mod.events", // preserve the actual existing Harmony ID
    new[] {
        new ProcessHookPatch(original, postfix, FrameworkHookKind.Postfix,
            priority: 400, before: null, after: null)
    });

ProcessHookResult result = AutoUtilitiesApi.EnsureProcessHooks(group);
if (!result.Success)
{
    ReportOnceForThisLoad(result.Status, result.Message); // consumer-owned
    // Do not arm dependent behavior or fall back to another PatchAll attempt.
    // RestartRequired means end testing and restart; cleanup may be unconfirmed.
    return;
}

// Consumer-owned: revalidate current compatibility, bind the actual world,
// attach its listeners and arm only after the necessary load/readiness signals.
```

The `Resolve...` and `Report...` names above are illustrative consumer operations,
not AUMF APIs. The helper emits no routine per-frame or repeated-load log messages;
the result supplies bounded diagnostic text for the caller to report appropriately.

Call `EnsureProcessHooks` again on each intended world initialization, even when
the same immutable declaration is kept in a static field. An old success result is
not proof that membership is still intact. Construct descriptors only after the
relevant target/signature checks; avoid a throwing static constructor for optional
targets. Missing optional integrations need not register a group at all.

During **world unload**, disarm that world's consumer behavior, remove its listeners,
clear its state and release only owned work through the existing native paths.
Do not remove the retained process hooks or reset their installation flags.
Late callbacks or unload from world A must not operate on, clear or rebind world B.
Resolve the world from the call's actual arguments/instance where possible; numeric
entity IDs alone are not a world identity. Preserve balanced finalizers and native
exception behavior. Independent safety hooks must not become dependent on AUMF
registration unless their own design explicitly permits that change.

## Result states and failure handling

| Status | Meaning and required action |
| --- | --- |
| `Installed` | This call installed and verified the group. Consumer readiness is still separate. |
| `Retained` | Existing declared membership was verified with no new patch/unpatch calls. |
| `RejectedBeforeMutation` | This request was refused before changing hooks. Inspect the message; do not bypass the refusal. |
| `DriftedRestartRequired` | A previously successful group's membership changed or could not be safely verified. No automatic repair/removal is attempted. Restart required. |
| `FailedRestartRequiredCleanupUnconfirmed` | An error occurred after mutation was attempted. Best-effort cleanup cannot certify executable rollback. Restart required. |

Only `Installed` and `Retained` have `Success == true`. Invalid descriptor arguments
throw before Harmony is invoked. The feature gate rejects unregistered consumers
or consumers declaring a framework level below 1.5.0.

**Empty/restored Harmony metadata is not proof that a detour was restored.** An
exception can occur after executable changes but before metadata publication.
Any exception after mutation begins, including verification failures, remains a
sticky restart-required, cleanup-unconfirmed result even if metadata looks clean.
AUMF attempts only safe, exact-method cleanup of attempted declarations and skips
ambiguous ownership. Do not claim native fallback is guaranteed after such failure.
Do not keep playing to test it, retry patching on reload, clear Harmony's private
dictionaries or force garbage collection as a repair.

## Validation and adoption checklist

The focused runner `.vscode/RunProcessHookTests.ps1` compiles the production helper
source with a fault-injection backend and separately tests toy methods with the
installed Harmony assembly in an isolated desktop process. Outputs belong in a
fresh explicit private directory, never a live mod/game tree. These checks do not
start Stardeus, migrate a consumer or prove Unity/Mono gameplay behavior.

For each adopting consumer, test first/repeated installation, group collisions,
partial/cleanup failures, optional integrations, changed membership and native
fallback. Then use a fresh user-started game process to test no-world/failed-load
handling, same/different saves, A-to-B transitions with late A callbacks/unload,
shared-target ordering, listener/cache/reservation cleanup and actual feature
activation. Count retained-hook reuse separately from measured memory/FPS changes.
Another mod can still rebuild a shared target containing these hooks.

The framework implementation and automated checks are not consumer acceptance.
Consumer migration, in-game validation and a later combined churn/memory comparison
remain separate stages. See [CONSUMER_HOOK_HANDOFF.md](CONSUMER_HOOK_HANDOFF.md).
