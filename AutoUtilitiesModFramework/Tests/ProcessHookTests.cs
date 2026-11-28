// Compiles the production Code/Hooks source, not a copied implementation.
// The fake backend exposes controlled failure windows. A separately compiled
// executable exercises the installed Harmony 2.2.2 against isolated toy methods.
// Neither suite validates Unity, consumer activation, world cleanup, saves,
// production detours, retained-memory bytes, or concurrent third-party patching.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using AutoUtilitiesModFramework;
using HarmonyLib;

internal static class ProcessHookTests
{
    private static int passed;
    private static int assertions;
    private static readonly MethodInfo TargetA = Method(nameof(ToyA));
    private static readonly MethodInfo TargetB = Method(nameof(ToyB));
    private static readonly MethodInfo PatchA = Method(nameof(EmptyPrefix));
    private static readonly MethodInfo PatchB = Method(nameof(OtherPrefix));
    private static readonly MethodInfo PatchC = Method(nameof(EmptyPostfix));

    private static MethodInfo Method(string name) => typeof(ProcessHookTests).GetMethod(name, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
    private static void Check(bool condition, string message)
    {
        assertions++;
        if (!condition) throw new Exception(message);
    }
    private static void ThrowsArgument(Action action, string message)
    {
        try { action(); }
        catch (ArgumentException) { assertions++; return; }
        throw new Exception(message);
    }
    private static void Test(string name, Action action)
    {
        action(); passed++;
        Console.WriteLine("PASS " + name);
    }
    private static ProcessHookPatch Patch(MethodBase original = null, MethodInfo patch = null,
        FrameworkHookKind kind = FrameworkHookKind.Prefix, int priority = 400,
        string[] before = null, string[] after = null) =>
        new ProcessHookPatch(original ?? TargetA, patch ?? PatchA, kind, priority, before, after);
    private static ProcessHookGroup Group(string groupId = "group", string owner = "tests.owner",
        string consumer = "consumer", params ProcessHookPatch[] patches) =>
        new ProcessHookGroup(consumer, groupId, owner, patches.Length == 0 ? new[] { Patch() } : patches);
    private static void Status(ProcessHookResult result, ProcessHookStatus expected)
    {
        Check(result.Status == expected, "Expected " + expected + ", got " + result.Status + ": " + result.Message);
        Check(result.Success == (expected == ProcessHookStatus.Installed || expected == ProcessHookStatus.Retained), "Success does not match status");
        Check(result.RestartRequired == (expected == ProcessHookStatus.DriftedRestartRequired || expected == ProcessHookStatus.FailedRestartRequiredCleanupUnconfirmed), "RestartRequired does not match status");
        Check(result.CleanupUnconfirmed == (expected == ProcessHookStatus.FailedRestartRequiredCleanupUnconfirmed), "CleanupUnconfirmed does not match status");
        Check(!string.IsNullOrWhiteSpace(result.Message), "Result must explain the outcome");
    }

    private sealed class FakeBackend : IProcessHookBackend
    {
        internal readonly Dictionary<MethodBase, List<ProcessHookMembership>> Rows = new Dictionary<MethodBase, List<ProcessHookMembership>>();
        internal readonly List<string> Mutations = new List<string>();
        internal int PatchCalls, UnpatchCalls, ReadCalls, NextIndex;
        internal Action<MethodBase> BeforeRead;
        internal Action<MethodBase> BeforePatch;
        internal Action<MethodBase> AfterPatch;
        internal Action<MethodBase, MethodInfo> BeforeUnpatch;
        internal List<ProcessHookMembership> At(MethodBase original)
        {
            if (!Rows.TryGetValue(original, out var rows)) Rows.Add(original, rows = new List<ProcessHookMembership>());
            return rows;
        }
        internal void Seed(MethodBase original, MethodInfo method, string owner,
            FrameworkHookKind kind = FrameworkHookKind.Prefix, int priority = 400,
            string[] before = null, string[] after = null, int? index = null)
        {
            At(original).Add(new ProcessHookMembership(method, kind, owner, priority,
                before ?? new string[0], after ?? new string[0], index ?? NextIndex++));
        }
        public IReadOnlyList<ProcessHookMembership> Read(MethodBase original)
        {
            ReadCalls++; BeforeRead?.Invoke(original); return At(original).ToArray();
        }
        public void Patch(string ownerId, MethodBase original, IReadOnlyList<ProcessHookPatch> patches)
        {
            PatchCalls++; Mutations.Add("patch:" + original.Name); BeforePatch?.Invoke(original);
            foreach (var patch in patches)
                Seed(original, patch.PatchMethod, ownerId, patch.Kind, patch.Priority, patch.Before.ToArray(), patch.After.ToArray());
            AfterPatch?.Invoke(original);
        }
        public void Unpatch(MethodBase original, MethodInfo patchMethod)
        {
            UnpatchCalls++; Mutations.Add("unpatch:" + original.Name + ":" + patchMethod.Name);
            BeforeUnpatch?.Invoke(original, patchMethod);
            // Deliberately models Harmony's broad method-based removal across
            // owner and kind; the production registry must refuse collisions.
            At(original).RemoveAll(x => x.PatchMethod.Equals(patchMethod));
        }
    }

    private static void NoMutation(FakeBackend backend)
    {
        Check(backend.PatchCalls == 0 && backend.UnpatchCalls == 0, "Preflight touched Harmony");
    }
    private static void StickyFailure(ProcessHookRegistry registry, ProcessHookGroup group, FakeBackend backend)
    {
        int patches = backend.PatchCalls, removals = backend.UnpatchCalls;
        Status(registry.Ensure(group), ProcessHookStatus.FailedRestartRequiredCleanupUnconfirmed);
        Check(backend.PatchCalls == patches && backend.UnpatchCalls == removals, "Failure retry mutated hooks");
    }
    private static void ExpectRejected(Action attempt, FakeBackend backend)
    {
        // Constructor validation and registry preflight are both legitimate
        // before-mutation refusals for contradictory declarative input.
        try { attempt(); }
        catch (ArgumentException) { assertions++; }
        NoMutation(backend);
    }

    private static void FakeTests()
    {
        Test("descriptor and group collections are defensive immutable copies", () => {
            var before = new[] { "before.owner" }; var after = new[] { "after.owner" };
            var patch = Patch(before: before, after: after);
            var patches = new List<ProcessHookPatch> { patch };
            var group = new ProcessHookGroup("consumer", "group", "tests.owner", patches);
            before[0] = "changed"; after[0] = "changed"; patches.Clear();
            Check(patch.Before.Single() == "before.owner" && patch.After.Single() == "after.owner", "Ordering arrays were retained by reference");
            Check(group.Patches.Count == 1 && ReferenceEquals(group.Patches[0], patch), "Descriptor enumeration was not copied");
            if (patch.Before is IList<string> mutableBefore)
            {
                bool refused = false; try { mutableBefore[0] = "bad"; } catch (NotSupportedException) { refused = true; }
                Check(refused, "Public ordering collection can be mutated");
            }
            if (group.Patches is IList<ProcessHookPatch> mutablePatches)
            {
                bool refused = false; try { mutablePatches.Clear(); } catch (NotSupportedException) { refused = true; }
                Check(refused, "Public descriptor collection can be mutated");
            }
        });
        Test("invalid registration and unstable method identities are rejected", () => {
            ThrowsArgument(() => new ProcessHookGroup("", "group", "owner", new[] { Patch() }), "Blank consumer accepted");
            ThrowsArgument(() => new ProcessHookGroup("consumer", " ", "owner", new[] { Patch() }), "Blank group accepted");
            ThrowsArgument(() => new ProcessHookGroup("consumer", "group", "", new[] { Patch() }), "Blank owner accepted");
            ThrowsArgument(() => new ProcessHookGroup("consumer", "group", "owner", null), "Null descriptors accepted");
            ThrowsArgument(() => new ProcessHookGroup("consumer", "group", "owner", new ProcessHookPatch[0]), "Empty descriptors accepted");
            ThrowsArgument(() => new ProcessHookGroup("consumer", "group", "owner", new ProcessHookPatch[] { null }), "Null descriptor accepted");
            ThrowsArgument(() => new ProcessHookPatch(null, PatchA, FrameworkHookKind.Prefix), "Null original accepted");
            ThrowsArgument(() => new ProcessHookPatch(TargetA, null, FrameworkHookKind.Prefix), "Null patch accepted");
            ThrowsArgument(() => Patch(kind: (FrameworkHookKind)999), "Invalid kind accepted");
            ThrowsArgument(() => Patch(patch: typeof(InstancePatch).GetMethod(nameof(InstancePatch.Prefix))), "Instance patch accepted");
            ThrowsArgument(() => Patch(patch: Method(nameof(GenericPrefix))), "Open generic patch accepted");
            ThrowsArgument(() => Patch(patch: Method(nameof(GenericPrefix)).MakeGenericMethod(typeof(int))), "Closed generic patch accepted despite Harmony identity loss");
            ThrowsArgument(() => Patch(original: Method(nameof(GenericOriginal))), "Open generic original accepted");
            ThrowsArgument(() => Patch(patch: typeof(GenericHolder<>).GetMethod(nameof(GenericHolder<int>.Prefix))), "Patch on open generic declaring type accepted");
            ThrowsArgument(() => Patch(patch: typeof(GenericHolder<int>).GetMethod(nameof(GenericHolder<int>.Prefix))), "Patch on closed generic declaring type accepted despite Harmony identity loss");
            ThrowsArgument(() => Patch(patch: Method(nameof(PatchFactory))), "Patch factory accepted");
            ThrowsArgument(() => Patch(before: new[] { "owner", "owner" }), "Duplicate ordering owners accepted");
            ThrowsArgument(() => Patch(after: new[] { " " }), "Blank ordering owner accepted");
            var dynamicPatch = new DynamicMethod("dynamic_patch", typeof(void), Type.EmptyTypes);
            dynamicPatch.GetILGenerator().Emit(OpCodes.Ret);
            ThrowsArgument(() => Patch(patch: dynamicPatch), "Dynamic patch accepted");
        });
        Test("null registry inputs and bounded diagnostics do not mutate", () => {
            ThrowsArgument(() => new ProcessHookRegistry(null), "Null backend accepted");
            var backend = new FakeBackend(); var registry = new ProcessHookRegistry(backend);
            Status(registry.Ensure(null), ProcessHookStatus.RejectedBeforeMutation); NoMutation(backend);
            var result = new ProcessHookResult(ProcessHookStatus.RejectedBeforeMutation, new string('x', 2000));
            Check(result.Message.Length <= 512, "Diagnostic message is unbounded");
        });
        Test("Harmony default priority sentinel is normalized for retain and cleanup", () => {
            var patch = Patch(priority: -1);
            Check(patch.Priority == 400, "Harmony default-priority sentinel was not normalized");
            var backend = new FakeBackend(); var registry = new ProcessHookRegistry(backend);
            var group = Group(patches: new[] { patch });
            Status(registry.Ensure(group), ProcessHookStatus.Installed);
            Check(backend.At(TargetA).Single().Priority == 400, "Backend saw the sentinel rather than effective priority");
            Status(registry.Ensure(Group(patches: new[] { Patch(priority: 400) })), ProcessHookStatus.Retained);
            Check(backend.PatchCalls == 1 && backend.UnpatchCalls == 0, "Equivalent effective priority rebuilt hooks");
            var failedBackend = new FakeBackend { AfterPatch = _ => throw new InvalidOperationException("sentinel cleanup") };
            var failedRegistry = new ProcessHookRegistry(failedBackend);
            Status(failedRegistry.Ensure(group), ProcessHookStatus.FailedRestartRequiredCleanupUnconfirmed);
            Check(failedBackend.UnpatchCalls == 1 && failedBackend.At(TargetA).Count == 0, "Effective-priority comparison prevented safe cleanup");
            StickyFailure(failedRegistry, group, failedBackend);
        });
        Test("closed generic patch rejection occurs before any backend operation", () => {
            var backend = new FakeBackend(); var registry = new ProcessHookRegistry(backend);
            ThrowsArgument(() => registry.Ensure(Group(patches: new[] { Patch(patch: Method(nameof(GenericPrefix)).MakeGenericMethod(typeof(int))) })), "Closed generic method reached registration");
            ThrowsArgument(() => registry.Ensure(Group(patches: new[] { Patch(patch: typeof(GenericHolder<int>).GetMethod(nameof(GenericHolder<int>.Prefix))) })), "Closed generic declaring type reached registration");
            NoMutation(backend); Check(backend.ReadCalls == 0, "Rejected generic identity reached the backend");
        });
        Test("inherited original and static patch aliases are rejected before backend use", () => {
            var inheritedOriginal = typeof(AliasDerived).GetMethod(nameof(AliasBase.Original));
            var inheritedPatch = typeof(AliasDerived).GetMethod(nameof(AliasBase.Prefix), BindingFlags.Static | BindingFlags.Public | BindingFlags.FlattenHierarchy);
            Check(inheritedOriginal.ReflectedType != inheritedOriginal.DeclaringType && inheritedPatch.ReflectedType != inheritedPatch.DeclaringType, "Alias fixture did not produce inherited reflection contexts");
            var backend = new FakeBackend(); var registry = new ProcessHookRegistry(backend);
            ThrowsArgument(() => registry.Ensure(Group(patches: new[] { Patch(original: inheritedOriginal) })), "Inherited original alias reached registration");
            ThrowsArgument(() => registry.Ensure(Group(patches: new[] { Patch(patch: inheritedPatch) })), "Inherited static patch alias reached registration");
            NoMutation(backend); Check(backend.ReadCalls == 0, "Rejected alias reached the backend");
            var declaredOriginal = typeof(AliasBase).GetMethod(nameof(AliasBase.Original));
            var declaredPatch = typeof(AliasBase).GetMethod(nameof(AliasBase.Prefix), BindingFlags.Static | BindingFlags.Public);
            Check(new ProcessHookPatch(declaredOriginal, declaredPatch, FrameworkHookKind.Prefix).Original.Equals(declaredOriginal), "Direct declaring-type methods were incorrectly rejected");
        });
        Test("first install and repeated retain never rebuild wrappers", () => {
            var backend = new FakeBackend(); var registry = new ProcessHookRegistry(backend); var group = Group();
            Status(registry.Ensure(group), ProcessHookStatus.Installed);
            Check(backend.PatchCalls == 1 && backend.UnpatchCalls == 0, "First install was not one target batch");
            for (int i = 0; i < 30; i++) Status(registry.Ensure(Group()), ProcessHookStatus.Retained);
            Check(backend.PatchCalls == 1 && backend.UnpatchCalls == 0 && backend.At(TargetA).Count == 1, "Retain recreated or duplicated hooks");
        });
        Test("prefix and finalizer share one original batch", () => {
            var backend = new FakeBackend(); var registry = new ProcessHookRegistry(backend);
            var group = Group(patches: new[] { Patch(), Patch(patch: Method(nameof(EmptyFinalizer)), kind: FrameworkHookKind.Finalizer) });
            Status(registry.Ensure(group), ProcessHookStatus.Installed);
            Check(backend.PatchCalls == 1 && backend.At(TargetA).Count == 2, "Pair installed through separate target mutations");
        });
        Test("same key cannot be rebound to another owner or descriptor", () => {
            var backend = new FakeBackend(); var registry = new ProcessHookRegistry(backend);
            Status(registry.Ensure(Group()), ProcessHookStatus.Installed);
            Status(registry.Ensure(Group(owner: "changed.owner")), ProcessHookStatus.RejectedBeforeMutation);
            Status(registry.Ensure(Group(patches: new[] { Patch(priority: 399) })), ProcessHookStatus.RejectedBeforeMutation);
            Status(registry.Ensure(Group(patches: new[] { Patch(patch: PatchB) })), ProcessHookStatus.RejectedBeforeMutation);
            Check(backend.PatchCalls == 1 && backend.UnpatchCalls == 0, "Rejected rebind mutated established group");
        });
        Test("same consumer may share one owner across disjoint groups", () => {
            var backend = new FakeBackend(); var registry = new ProcessHookRegistry(backend);
            var first = Group(); var second = Group("other", patches: new[] { Patch(TargetB, PatchB) });
            Status(registry.Ensure(first), ProcessHookStatus.Installed);
            Status(registry.Ensure(second), ProcessHookStatus.Installed);
            Status(registry.Ensure(first), ProcessHookStatus.Retained);
            Check(backend.PatchCalls == 2 && backend.UnpatchCalls == 0, "Disjoint shared-owner groups interfered");
        });
        Test("another consumer cannot claim an established owner", () => {
            var backend = new FakeBackend(); var registry = new ProcessHookRegistry(backend);
            Status(registry.Ensure(Group()), ProcessHookStatus.Installed);
            Status(registry.Ensure(Group("other", consumer: "other.consumer", patches: new[] { Patch(TargetB, PatchB) })), ProcessHookStatus.RejectedBeforeMutation);
            Check(backend.PatchCalls == 1 && backend.UnpatchCalls == 0, "Cross-consumer owner claim mutated hooks");
        });
        Test("same original patch pair cannot span kinds or groups", () => {
            var backend = new FakeBackend(); var registry = new ProcessHookRegistry(backend);
            ExpectRejected(() => Status(registry.Ensure(Group(patches: new[] { Patch(), Patch(kind: FrameworkHookKind.Postfix) })), ProcessHookStatus.RejectedBeforeMutation), backend);
            var backend2 = new FakeBackend(); var registry2 = new ProcessHookRegistry(backend2);
            Status(registry2.Ensure(Group()), ProcessHookStatus.Installed);
            Status(registry2.Ensure(Group("other", patches: new[] { Patch(kind: FrameworkHookKind.Postfix) })), ProcessHookStatus.RejectedBeforeMutation);
            Check(backend2.PatchCalls == 1 && backend2.UnpatchCalls == 0, "Pair collision changed established hook");
        });
        Test("one patch kind per original batch is enforced", () => {
            var backend = new FakeBackend(); var registry = new ProcessHookRegistry(backend);
            ExpectRejected(() => Status(registry.Ensure(Group(patches: new[] { Patch(), Patch(patch: PatchB) })), ProcessHookStatus.RejectedBeforeMutation), backend);
        });
        Test("existing same-method hooks are refused across owners and kinds", () => {
            foreach (var owner in new[] { "tests.owner", "foreign.owner" })
            foreach (var kind in new[] { FrameworkHookKind.Prefix, FrameworkHookKind.Postfix })
            {
                var backend = new FakeBackend(); backend.Seed(TargetA, PatchA, owner, kind);
                var registry = new ProcessHookRegistry(backend);
                Status(registry.Ensure(Group()), ProcessHookStatus.RejectedBeforeMutation); NoMutation(backend);
                Check(backend.At(TargetA).Count == 1, "Existing hook was adopted or removed");
            }
        });
        Test("unrelated foreign hook metadata and indices survive", () => {
            var backend = new FakeBackend(); backend.Seed(TargetA, PatchB, "foreign.owner", priority: 700, before: new[] { "one" }, after: new[] { "two" }, index: 42);
            var foreign = backend.At(TargetA).Single(); var registry = new ProcessHookRegistry(backend);
            var group = Group(patches: new[] { Patch(priority: 123, before: new[] { "later" }, after: new[] { "foreign.owner" }) });
            Status(registry.Ensure(group), ProcessHookStatus.Installed); Status(registry.Ensure(group), ProcessHookStatus.Retained);
            Check(ReferenceEquals(backend.At(TargetA)[0], foreign) && foreign.Index == 42 && foreign.Priority == 700, "Foreign member/index changed");
            Check(foreign.Before.SequenceEqual(new[] { "one" }) && foreign.After.SequenceEqual(new[] { "two" }), "Foreign ordering changed");
            var own = backend.At(TargetA).Single(x => x.OwnerId == "tests.owner");
            Check(own.Priority == 123 && own.Before.SequenceEqual(new[] { "later" }) && own.After.SequenceEqual(new[] { "foreign.owner" }), "Declared ordering was lost");
        });
        Test("all originals are preflighted before the first mutation", () => {
            var backend = new FakeBackend(); backend.Seed(TargetB, PatchB, "foreign.owner");
            var registry = new ProcessHookRegistry(backend);
            Status(registry.Ensure(Group(patches: new[] { Patch(), Patch(TargetB, PatchB) })), ProcessHookStatus.RejectedBeforeMutation); NoMutation(backend);
        });
        Test("preflight metadata read failure is nonmutating", () => {
            var backend = new FakeBackend { BeforeRead = _ => throw new InvalidOperationException("read unavailable") };
            var registry = new ProcessHookRegistry(backend);
            Status(registry.Ensure(Group()), ProcessHookStatus.RejectedBeforeMutation); NoMutation(backend);
        });
        Test("missing retained member is sticky drift without automatic repair", () => {
            var backend = new FakeBackend(); var registry = new ProcessHookRegistry(backend); var group = Group();
            Status(registry.Ensure(group), ProcessHookStatus.Installed);
            var member = backend.At(TargetA).Single(); backend.At(TargetA).Clear();
            Status(registry.Ensure(group), ProcessHookStatus.DriftedRestartRequired);
            backend.At(TargetA).Add(member);
            Status(registry.Ensure(group), ProcessHookStatus.DriftedRestartRequired);
            Check(backend.PatchCalls == 1 && backend.UnpatchCalls == 0, "Drift triggered repair or removal");
        });
        Test("retained ordering priority kind owner and duplicate drift refuse", () => {
            for (int variant = 0; variant < 7; variant++)
            {
                var backend = new FakeBackend(); var registry = new ProcessHookRegistry(backend); var group = Group();
                Status(registry.Ensure(group), ProcessHookStatus.Installed);
                var old = backend.At(TargetA).Single(); backend.At(TargetA).Clear();
                backend.Seed(TargetA, PatchA, variant == 0 ? "foreign" : old.OwnerId,
                    variant == 1 ? FrameworkHookKind.Postfix : old.Kind,
                    variant == 2 ? 999 : old.Priority,
                    variant == 3 ? new[] { "new.before" } : old.Before.ToArray(),
                    variant == 4 ? new[] { "new.after" } : old.After.ToArray(),
                    variant == 5 ? old.Index + 1 : old.Index);
                if (variant == 6) backend.At(TargetA).Add(old);
                Status(registry.Ensure(group), ProcessHookStatus.DriftedRestartRequired);
                Check(backend.PatchCalls == 1 && backend.UnpatchCalls == 0, "Drift altered membership");
            }
        });
        Test("retained metadata read failure does not attempt a reinstall", () => {
            var backend = new FakeBackend(); var registry = new ProcessHookRegistry(backend); var group = Group();
            Status(registry.Ensure(group), ProcessHookStatus.Installed);
            backend.BeforeRead = _ => throw new InvalidOperationException("read failed");
            Status(registry.Ensure(group), ProcessHookStatus.DriftedRestartRequired);
            Check(backend.PatchCalls == 1 && backend.UnpatchCalls == 0, "Failed retained read caused mutations");
        });
        Test("throw on first patch is sticky even before visible metadata", () => {
            var backend = new FakeBackend { BeforePatch = _ => throw new InvalidOperationException("detour state unknown") };
            var registry = new ProcessHookRegistry(backend); var group = Group();
            Status(registry.Ensure(group), ProcessHookStatus.FailedRestartRequiredCleanupUnconfirmed);
            StickyFailure(registry, group, backend);
        });
        Test("partial two-original failure rolls back only attempted pairs", () => {
            var backend = new FakeBackend(); backend.Seed(TargetA, PatchC, "foreign.owner", FrameworkHookKind.Postfix, index: 52);
            var foreign = backend.At(TargetA).Single();
            backend.AfterPatch = original => { if (original.Equals(TargetB)) throw new InvalidOperationException("after mutation"); };
            var registry = new ProcessHookRegistry(backend); var group = Group(patches: new[] { Patch(), Patch(TargetB, PatchB) });
            Status(registry.Ensure(group), ProcessHookStatus.FailedRestartRequiredCleanupUnconfirmed);
            Check(backend.At(TargetA).Count == 1 && ReferenceEquals(backend.At(TargetA)[0], foreign) && backend.At(TargetB).Count == 0, "Rollback removed foreign or retained own visible membership");
            var removals = backend.Mutations.Where(x => x.StartsWith("unpatch:", StringComparison.Ordinal)).ToArray();
            Check(removals.Length == 2 && removals[0].StartsWith("unpatch:ToyB:", StringComparison.Ordinal) && removals[1].StartsWith("unpatch:ToyA:", StringComparison.Ordinal), "Attempted-target rollback was not reverse scoped");
            StickyFailure(registry, group, backend);
        });
        Test("post-patch metadata-read failure leaves cleanup unconfirmed", () => {
            var backend = new FakeBackend(); bool failedRead = false;
            backend.BeforeRead = _ => { if (backend.PatchCalls > 0 && !failedRead) { failedRead = true; throw new InvalidOperationException("post-patch metadata failed"); } };
            var registry = new ProcessHookRegistry(backend); var group = Group();
            Status(registry.Ensure(group), ProcessHookStatus.FailedRestartRequiredCleanupUnconfirmed);
            Check(failedRead, "Post-patch verification was not executed"); StickyFailure(registry, group, backend);
        });
        Test("rollback exception is isolated and never permits a retry", () => {
            var backend = new FakeBackend { AfterPatch = _ => throw new InvalidOperationException("patch failed"), BeforeUnpatch = (_, __) => throw new InvalidOperationException("rollback failed") };
            var registry = new ProcessHookRegistry(backend); var group = Group();
            Status(registry.Ensure(group), ProcessHookStatus.FailedRestartRequiredCleanupUnconfirmed);
            Check(backend.At(TargetA).Count == 1 && backend.UnpatchCalls == 1, "Failure fixture did not leave uncertain membership");
            StickyFailure(registry, group, backend);
        });
        Test("failed optional group preserves established same-owner group", () => {
            var backend = new FakeBackend(); var registry = new ProcessHookRegistry(backend); var established = Group();
            Status(registry.Ensure(established), ProcessHookStatus.Installed);
            var originalMember = backend.At(TargetA).Single();
            backend.AfterPatch = original => { if (original.Equals(TargetB)) throw new InvalidOperationException("optional group failed"); };
            var optional = Group("optional", patches: new[] { Patch(patch: PatchC, kind: FrameworkHookKind.Postfix), Patch(TargetB, PatchB) });
            Status(registry.Ensure(optional), ProcessHookStatus.FailedRestartRequiredCleanupUnconfirmed);
            Check(backend.At(TargetA).Count == 1 && ReferenceEquals(backend.At(TargetA).Single(), originalMember), "Optional rollback removed established same-owner hooks");
            Status(registry.Ensure(established), ProcessHookStatus.Retained);
            StickyFailure(registry, optional, backend);
        });
        Test("failure reservations cannot be bypassed with changed or fresh keys", () => {
            var backend = new FakeBackend { AfterPatch = _ => throw new InvalidOperationException("sticky") };
            var registry = new ProcessHookRegistry(backend); var group = Group();
            Status(registry.Ensure(group), ProcessHookStatus.FailedRestartRequiredCleanupUnconfirmed);
            int patches = backend.PatchCalls, removals = backend.UnpatchCalls;
            Status(registry.Ensure(Group(patches: new[] { Patch(patch: PatchB) })), ProcessHookStatus.FailedRestartRequiredCleanupUnconfirmed);
            Status(registry.Ensure(Group("new-key")), ProcessHookStatus.RejectedBeforeMutation);
            Check(backend.PatchCalls == patches && backend.UnpatchCalls == removals, "Changed declarations or key bypassed sticky failure");
        });
        Test("foreign metadata changes during install cause scoped failure", () => {
            var backend = new FakeBackend(); backend.Seed(TargetA, PatchB, "foreign.owner", index: 37);
            backend.AfterPatch = original => backend.At(original).RemoveAll(x => x.OwnerId == "foreign.owner");
            var registry = new ProcessHookRegistry(backend); var group = Group();
            Status(registry.Ensure(group), ProcessHookStatus.FailedRestartRequiredCleanupUnconfirmed);
            Check(!backend.At(TargetA).Any(x => x.OwnerId == "tests.owner"), "Foreign drift did not clean up the safely identified own pair");
            StickyFailure(registry, group, backend);
        });
        Test("new foreign same-method collision makes rollback skip that pair", () => {
            var backend = new FakeBackend();
            backend.AfterPatch = original => { if (original.Equals(TargetB)) { backend.Seed(TargetB, PatchB, "foreign.new", FrameworkHookKind.Postfix); throw new InvalidOperationException("collision during mutation"); } };
            var registry = new ProcessHookRegistry(backend); var group = Group(patches: new[] { Patch(), Patch(TargetB, PatchB) });
            Status(registry.Ensure(group), ProcessHookStatus.FailedRestartRequiredCleanupUnconfirmed);
            Check(backend.At(TargetB).Any(x => x.OwnerId == "foreign.new"), "Rollback deleted a foreign same-method hook");
            Check(!backend.Mutations.Any(x => x.StartsWith("unpatch:ToyB:", StringComparison.Ordinal)), "Ambiguous method-based removal was attempted");
            Check(backend.At(TargetA).Count == 0, "Independent safe cleanup was abandoned"); StickyFailure(registry, group, backend);
        });
        Test("reentrant installation is refused without a second mutation", () => {
            var backend = new FakeBackend(); var registry = new ProcessHookRegistry(backend); var group = Group(); ProcessHookResult nested = null;
            backend.BeforePatch = _ => nested = registry.Ensure(group);
            Status(registry.Ensure(group), ProcessHookStatus.Installed);
            Check(nested != null && !nested.Success && backend.PatchCalls == 1 && backend.UnpatchCalls == 0, "Reentrant call mutated or reported success");
        });
    }

    private sealed class CountingBackend : IProcessHookBackend
    {
        private readonly IProcessHookBackend inner = new HarmonyProcessHookBackend();
        internal int PatchCalls, UnpatchCalls;
        public IReadOnlyList<ProcessHookMembership> Read(MethodBase original) => inner.Read(original);
        public void Patch(string ownerId, MethodBase original, IReadOnlyList<ProcessHookPatch> patches) { PatchCalls++; inner.Patch(ownerId, original, patches); }
        public void Unpatch(MethodBase original, MethodInfo patchMethod) { UnpatchCalls++; inner.Unpatch(original, patchMethod); }
    }
    private static readonly List<string> ToyEvents = new List<string>();
    private static int finalizerCalls, finalizerState, rollbackPrefixCalls, transpilerRuns, defaultPriorityPrefixCalls;
    private static void RealTests()
    {
        Test("fixture uses exactly installed Harmony 2.2.2.0", () => {
            Check(typeof(Harmony).Assembly.GetName().Version.Equals(new Version(2, 2, 2, 0)), "This fixture requires the inspected Harmony 2.2.2.0");
        });
        Test("actual Harmony preserves foreign prefix and batches prefix postfix finalizer", () => {
            const string foreignOwner = "aumf.fixture.foreign"; const string ownOwner = "aumf.fixture.owned";
            var original = Method(nameof(RealToy));
            new Harmony(foreignOwner).Patch(original, prefix: new HarmonyMethod(Method(nameof(RealForeignPrefix))) { priority = 700 });
            var before = Harmony.GetPatchInfo(original).Prefixes.Single(p => p.owner == foreignOwner);
            var backend = new CountingBackend(); var registry = new ProcessHookRegistry(backend);
            var group = Group(owner: ownOwner, patches: new[] {
                new ProcessHookPatch(original, Method(nameof(RealPrefix)), FrameworkHookKind.Prefix, 400, null, new[] { foreignOwner }),
                new ProcessHookPatch(original, Method(nameof(RealPostfix)), FrameworkHookKind.Postfix),
                new ProcessHookPatch(original, Method(nameof(RealFinalizer)), FrameworkHookKind.Finalizer)
            });
            Status(registry.Ensure(group), ProcessHookStatus.Installed);
            Check(backend.PatchCalls == 1, "Same-original trio was not one Harmony transaction");
            ToyEvents.Clear(); finalizerCalls = 0;
            Check(RealToy(4) == 11, "Patched toy result incorrect");
            Check(ToyEvents.SequenceEqual(new[] { "foreign", "prefix", "postfix", "finalizer" }), "Actual ordering incorrect: " + string.Join(",", ToyEvents));
            Check(finalizerState == 4 && finalizerCalls == 1, "Prefix/finalizer state linkage failed");
            ToyEvents.Clear(); bool nativeThrown = false;
            try { RealToy(-1); } catch (InvalidOperationException ex) { nativeThrown = ex.Message == "native toy exception"; }
            Check(nativeThrown && finalizerCalls == 2 && finalizerState == -1, "Native exception or finalizer was not preserved");
            Check(ToyEvents.SequenceEqual(new[] { "foreign", "prefix", "finalizer" }), "Exceptional path executed incorrect hooks");
            for (int i = 0; i < 25; i++) Status(registry.Ensure(group), ProcessHookStatus.Retained);
            Check(backend.PatchCalls == 1 && backend.UnpatchCalls == 0, "Actual retain recreated wrappers");
            var info = Harmony.GetPatchInfo(original); var after = info.Prefixes.Single(p => p.owner == foreignOwner);
            Check(after.index == before.index && after.priority == before.priority && after.PatchMethod.Equals(before.PatchMethod), "Actual foreign patch metadata changed");
            Check(info.Prefixes.Count(p => p.owner == ownOwner) == 1 && info.Postfixes.Count(p => p.owner == ownOwner) == 1 && info.Finalizers.Count(p => p.owner == ownOwner) == 1, "Actual membership duplicated");
        });
        Test("actual Harmony partial failure is sticky and preserves foreign hooks", () => {
            var first = Method(nameof(RealRollbackToy)); var second = Method(nameof(RealBadToy));
            const string owner = "aumf.fixture.failure"; const string foreign = "aumf.fixture.failure.foreign";
            new Harmony(foreign).Patch(first, postfix: new HarmonyMethod(Method(nameof(EmptyPostfix))));
            var backend = new CountingBackend(); var registry = new ProcessHookRegistry(backend);
            var group = Group("failure", owner, "failure.consumer",
                new ProcessHookPatch(first, Method(nameof(RealRollbackPrefix)), FrameworkHookKind.Prefix, -1),
                new ProcessHookPatch(second, Method(nameof(RealInvalidFieldPrefix)), FrameworkHookKind.Prefix));
            Status(registry.Ensure(group), ProcessHookStatus.FailedRestartRequiredCleanupUnconfirmed);
            Check(backend.PatchCalls == 2, "Failure did not reach second original");
            Check(Harmony.GetPatchInfo(first).Postfixes.Any(p => p.owner == foreign), "Actual rollback removed foreign patch");
            Check(!Harmony.GetPatchInfo(first).Owners.Contains(owner), "Actual rollback retained successful first hook metadata");
            rollbackPrefixCalls = 0; Check(RealRollbackToy(2) == 5 && rollbackPrefixCalls == 0, "First toy still executes rolled-back prefix");
            int patchCalls = backend.PatchCalls, unpatchCalls = backend.UnpatchCalls;
            Status(registry.Ensure(group), ProcessHookStatus.FailedRestartRequiredCleanupUnconfirmed);
            Check(backend.PatchCalls == patchCalls && backend.UnpatchCalls == unpatchCalls, "Actual failure retried mutations");
        });
        Test("actual Harmony default priority normalizes to 400 and retains", () => {
            var original = Method(nameof(RealDefaultPriorityToy)); var patch = Method(nameof(RealDefaultPriorityPrefix));
            var backend = new CountingBackend(); var registry = new ProcessHookRegistry(backend);
            var group = Group("priority", "aumf.fixture.priority", "priority.consumer",
                new ProcessHookPatch(original, patch, FrameworkHookKind.Prefix, -1));
            Status(registry.Ensure(group), ProcessHookStatus.Installed);
            Check(Harmony.GetPatchInfo(original).Prefixes.Single(p => p.owner == "aumf.fixture.priority").priority == 400, "Actual Harmony priority was not normal");
            defaultPriorityPrefixCalls = 0;
            Check(RealDefaultPriorityToy(2) == 15 && defaultPriorityPrefixCalls == 1, "Default-priority prefix did not execute");
            var equivalent = Group("priority", "aumf.fixture.priority", "priority.consumer",
                new ProcessHookPatch(original, patch, FrameworkHookKind.Prefix, 400));
            Status(registry.Ensure(equivalent), ProcessHookStatus.Retained);
            Check(backend.PatchCalls == 1 && backend.UnpatchCalls == 0, "Equivalent default priority changed actual hooks");
        });
        Test("actual Harmony transpiler executes once and retained calls do not rebuild", () => {
            var backend = new CountingBackend(); var registry = new ProcessHookRegistry(backend);
            var group = Group("transpiler", "aumf.fixture.transpiler", "transpiler.consumer",
                new ProcessHookPatch(Method(nameof(RealTranspilerToy)), Method(nameof(RealTranspiler)), FrameworkHookKind.Transpiler));
            transpilerRuns = 0;
            Status(registry.Ensure(group), ProcessHookStatus.Installed);
            Check(RealTranspilerToy(3) == 12 && transpilerRuns == 1, "Actual transpiler was not applied once");
            for (int i = 0; i < 10; i++) Status(registry.Ensure(group), ProcessHookStatus.Retained);
            Check(transpilerRuns == 1 && backend.PatchCalls == 1 && backend.UnpatchCalls == 0, "Retained transpiler rebuilt or was removed");
        });
    }

    private sealed class InstancePatch { public void Prefix() { } }
    private sealed class GenericHolder<T> { public static void Prefix() { } }
    private class AliasBase { public int Original(int value) => value; public static void Prefix() { } }
    private sealed class AliasDerived : AliasBase { }
    private static void EmptyPrefix() { }
    private static void OtherPrefix() { }
    private static void EmptyPostfix() { }
    private static Exception EmptyFinalizer(Exception __exception) => __exception;
    private static void GenericPrefix<T>() { }
    private static int GenericOriginal<T>(int value) => value;
    private static MethodInfo PatchFactory() => PatchA;
    [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
    private static int ToyA(int value) => value + 1;
    [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
    private static int ToyB(int value) => value + 2;
    [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
    private static int RealToy(int value) { if (value < 0) throw new InvalidOperationException("native toy exception"); return value * 2; }
    private static void RealForeignPrefix() => ToyEvents.Add("foreign");
    private static void RealPrefix(int value, ref int __state) { __state = value; ToyEvents.Add("prefix"); }
    private static void RealPostfix(ref int __result) { __result += 3; ToyEvents.Add("postfix"); }
    private static Exception RealFinalizer(Exception __exception, int __state) { finalizerCalls++; finalizerState = __state; ToyEvents.Add("finalizer"); return __exception; }
    [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
    private static int RealRollbackToy(int value) => value + 3;
    [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
    private static int RealBadToy(int value) => value + 11;
    private static void RealRollbackPrefix() { rollbackPrefixCalls++; }
    private static void RealInvalidFieldPrefix(int ___AFieldThatDoesNotExist) { }
    [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
    private static int RealDefaultPriorityToy(int value) => value + 13;
    private static void RealDefaultPriorityPrefix() { defaultPriorityPrefixCalls++; }
    [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
    private static int RealTranspilerToy(int value) => value + 7;
    private static IEnumerable<CodeInstruction> RealTranspiler(IEnumerable<CodeInstruction> instructions)
    {
        transpilerRuns++; int replacements = 0;
        foreach (var instruction in instructions)
        {
            if (instruction.opcode == OpCodes.Ldc_I4_7)
            {
                instruction.opcode = OpCodes.Ldc_I4; instruction.operand = 9; replacements++;
            }
            yield return instruction;
        }
        if (replacements != 1) throw new InvalidOperationException("Toy transpiler expected exactly one constant");
    }

    public static int Main()
    {
        try
        {
#if HARMONY_FIXTURE
            RealTests();
#else
            FakeTests();
#endif
            Console.WriteLine("PASS " + passed + " cases, " + assertions + " assertions");
            Console.WriteLine("LIMITATION: isolated production-helper tests, not game, consumer lifecycle, save-safety or memory evidence.");
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine("FAIL after " + passed + " cases: " + ex); return 1; }
    }
}
