using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace AutoUtilitiesModFramework;

// This service serializes its own operations, not foreign Harmony users. Call
// only on the quiescent game thread. It never owns world readiness or cleanup.
internal sealed class ProcessHookRegistry
{
    private readonly object sync = new object();
    private readonly IProcessHookBackend backend;
    private readonly Dictionary<GroupKey, Entry> entries = new Dictionary<GroupKey, Entry>();
    private bool operating;

    internal ProcessHookRegistry(IProcessHookBackend backend)
    {
        this.backend = backend ?? throw new ArgumentNullException(nameof(backend));
    }

    internal ProcessHookResult Ensure(ProcessHookGroup group)
    {
        lock (sync)
        {
            if (operating)
                return Reject("Reentrant process-hook operations are not supported.");
            if (group == null) return Reject("A hook group is required.");
            operating = true;
            try { return EnsureCore(group); }
            finally { operating = false; }
        }
    }

    private ProcessHookResult EnsureCore(ProcessHookGroup group)
    {
        var key = new GroupKey(group.ConsumerId, group.GroupId);
        if (entries.TryGetValue(key, out Entry existing))
        {
            // A changed declaration cannot hide an already recorded restart
            // requirement for this key; the original declaration stays frozen.
            if (existing.Result.RestartRequired) return existing.Result;
            if (!SameGroup(existing.Group, group))
                return Reject("This process-hook key already has different immutable declarations.");
            return CheckRetained(existing);
        }

        // Failed groups retain their reservations. A new key cannot retry the
        // same potentially installed methods after an uncertain failure.
        foreach (Entry other in entries.Values)
        {
            if (string.Equals(other.Group.HarmonyOwnerId, group.HarmonyOwnerId,
                    StringComparison.Ordinal)
                && !string.Equals(other.Group.ConsumerId, group.ConsumerId,
                    StringComparison.Ordinal))
                return Reject("A Harmony owner is already reserved by another consumer.");
            foreach (ProcessHookPatch patch in group.Patches)
                foreach (ProcessHookPatch reserved in other.Group.Patches)
                    if (SamePair(patch, reserved))
                        return Reject("An original and patch-method pair is already reserved by another group.");
        }

        List<Batch> batches = MakeBatches(group);
        try
        {
            // Complete every read and collision check before the first Patch.
            foreach (Batch batch in batches)
            {
                batch.Before = Read(batch.Original);
                foreach (ProcessHookPatch patch in batch.Patches)
                    if (batch.Before.Any(m => HookIdentity.SameMethod(m.PatchMethod, patch.PatchMethod)))
                        return Reject("A declared patch method is already present on its original under an owner or kind.");
            }
        }
        catch (Exception)
        {
            return Reject("Public patch metadata could not be inspected before installation.");
        }

        var entry = new Entry(group);
        entries.Add(key, entry);
        var attempted = new List<Batch>();
        try
        {
            foreach (Batch batch in batches)
            {
                // Reserve BEFORE calling Harmony: detour construction can fail
                // after changing executable code but before publishing metadata.
                attempted.Add(batch);
                backend.Patch(group.HarmonyOwnerId, batch.Original, batch.Patches);
            }
            foreach (Batch batch in batches)
            {
                IReadOnlyList<ProcessHookMembership> observed = Read(batch.Original);
                foreach (ProcessHookPatch patch in batch.Patches)
                {
                    ProcessHookMembership member = FindExclusive(observed, patch);
                    if (member == null || !MatchesDeclaration(member, patch, group.HarmonyOwnerId))
                        throw new InvalidOperationException("Installed membership differs from its declaration.");
                    entry.OwnIndices.Add(patch, member.Index);
                }
                ProcessHookMembership[] foreign = observed.Where(m =>
                    !batch.Patches.Any(p => HookIdentity.SameMethod(p.PatchMethod, m.PatchMethod))).ToArray();
                if (!SameMembershipSet(batch.Before, foreign))
                    throw new InvalidOperationException("Other patch membership changed during installation.");
            }
            entry.Result = new ProcessHookResult(ProcessHookStatus.Installed,
                "Hook membership installed and verified. World readiness and gameplay safety remain consumer-owned.");
            return entry.Result;
        }
        catch (Exception)
        {
            // Metadata absence cannot prove that an executable detour was
            // restored. This state is permanent even when cleanup calls succeed.
            entry.Result = new ProcessHookResult(
                ProcessHookStatus.FailedRestartRequiredCleanupUnconfirmed,
                "Hook installation failed. Best-effort cleanup cannot confirm executable restoration; restart is required. Do not activate this group.");
            CleanupAttempted(group.HarmonyOwnerId, attempted);
            return entry.Result;
        }
    }

    private ProcessHookResult CheckRetained(Entry entry)
    {
        try
        {
            foreach (Batch batch in MakeBatches(entry.Group))
            {
                IReadOnlyList<ProcessHookMembership> observed = Read(batch.Original);
                foreach (ProcessHookPatch patch in batch.Patches)
                {
                    ProcessHookMembership member = FindExclusive(observed, patch);
                    if (member == null
                        || !MatchesDeclaration(member, patch, entry.Group.HarmonyOwnerId)
                        || member.Index != entry.OwnIndices[patch])
                        return MarkDrift(entry);
                }
            }
            // Changes to unrelated foreign hooks are not a compatibility pass.
            // The consumer must independently revalidate its actual interactions.
            return new ProcessHookResult(ProcessHookStatus.Retained,
                "Previously installed hook membership is retained without reapplying. Revalidate consumer compatibility and world readiness separately.");
        }
        catch (Exception) { return MarkDrift(entry); }
    }

    private static ProcessHookResult MarkDrift(Entry entry)
    {
        entry.Result = new ProcessHookResult(ProcessHookStatus.DriftedRestartRequired,
            "Retained hook membership changed or could not be verified. No hooks were repaired or removed; restart is required before this group can be used.");
        return entry.Result;
    }

    private void CleanupAttempted(string owner, List<Batch> attempted)
    {
        for (int batchIndex = attempted.Count - 1; batchIndex >= 0; batchIndex--)
        {
            Batch batch = attempted[batchIndex];
            for (int patchIndex = batch.Patches.Count - 1; patchIndex >= 0; patchIndex--)
            {
                ProcessHookPatch patch = batch.Patches[patchIndex];
                try
                {
                    ProcessHookMembership member = FindExclusive(Read(batch.Original), patch);
                    // The method overload removes across owners and kinds. Do
                    // not use it if any matching metadata is foreign/ambiguous.
                    if (member != null && MatchesDeclaration(member, patch, owner))
                        backend.Unpatch(batch.Original, patch.PatchMethod);
                }
                catch (Exception)
                {
                    // Continue only with independently inspectable exact pairs.
                    // The published result remains cleanup-unconfirmed regardless.
                }
            }
        }
    }

    private IReadOnlyList<ProcessHookMembership> Read(MethodBase original)
    {
        IReadOnlyList<ProcessHookMembership> result = backend.Read(original);
        if (result == null || result.Any(m => m == null || m.PatchMethod == null))
            throw new InvalidOperationException("Invalid public patch membership snapshot.");
        return Array.AsReadOnly(result.ToArray());
    }

    private static ProcessHookMembership FindExclusive(
        IReadOnlyList<ProcessHookMembership> memberships, ProcessHookPatch patch)
    {
        ProcessHookMembership found = null;
        foreach (ProcessHookMembership member in memberships)
        {
            if (!HookIdentity.SameMethod(member.PatchMethod, patch.PatchMethod)) continue;
            if (found != null) return null;
            found = member;
        }
        return found;
    }

    private static bool MatchesDeclaration(ProcessHookMembership member,
        ProcessHookPatch patch, string owner) =>
        member.Kind == patch.Kind
        && string.Equals(member.OwnerId, owner, StringComparison.Ordinal)
        && member.Priority == patch.Priority
        && HookIdentity.SameStrings(member.Before, patch.Before)
        && HookIdentity.SameStrings(member.After, patch.After);

    private static bool SameMembership(ProcessHookMembership a, ProcessHookMembership b) =>
        HookIdentity.SameMethod(a.PatchMethod, b.PatchMethod) && a.Kind == b.Kind
        && string.Equals(a.OwnerId, b.OwnerId, StringComparison.Ordinal)
        && a.Priority == b.Priority && a.Index == b.Index
        && HookIdentity.SameStrings(a.Before, b.Before)
        && HookIdentity.SameStrings(a.After, b.After);

    private static bool SameMembershipSet(IReadOnlyList<ProcessHookMembership> a,
        IReadOnlyList<ProcessHookMembership> b)
    {
        if (a.Count != b.Count) return false;
        var matched = new bool[b.Count];
        foreach (ProcessHookMembership item in a)
        {
            bool found = false;
            for (int i = 0; i < b.Count; i++)
            {
                if (matched[i] || !SameMembership(item, b[i])) continue;
                matched[i] = true;
                found = true;
                break;
            }
            if (!found) return false;
        }
        return true;
    }

    private static bool SamePair(ProcessHookPatch a, ProcessHookPatch b) =>
        HookIdentity.SameMethod(a.Original, b.Original)
        && HookIdentity.SameMethod(a.PatchMethod, b.PatchMethod);

    private static bool SameGroup(ProcessHookGroup a, ProcessHookGroup b)
    {
        if (!string.Equals(a.HarmonyOwnerId, b.HarmonyOwnerId, StringComparison.Ordinal)
            || a.Patches.Count != b.Patches.Count) return false;
        for (int i = 0; i < a.Patches.Count; i++)
            if (!HookIdentity.SamePatch(a.Patches[i], b.Patches[i])) return false;
        return true;
    }

    private static List<Batch> MakeBatches(ProcessHookGroup group)
    {
        var result = new List<Batch>();
        foreach (IGrouping<MethodBase, ProcessHookPatch> target in group.Patches.GroupBy(p => p.Original))
            result.Add(new Batch(target.Key, Array.AsReadOnly(target.ToArray())));
        return result;
    }

    private static ProcessHookResult Reject(string message) =>
        new ProcessHookResult(ProcessHookStatus.RejectedBeforeMutation, message);

    private sealed class Batch
    {
        internal readonly MethodBase Original;
        internal readonly IReadOnlyList<ProcessHookPatch> Patches;
        internal IReadOnlyList<ProcessHookMembership> Before;

        internal Batch(MethodBase original, IReadOnlyList<ProcessHookPatch> patches)
        {
            Original = original;
            Patches = patches;
        }
    }

    private sealed class Entry
    {
        internal readonly ProcessHookGroup Group;
        internal readonly Dictionary<ProcessHookPatch, int> OwnIndices =
            new Dictionary<ProcessHookPatch, int>();
        internal ProcessHookResult Result;

        internal Entry(ProcessHookGroup group) { Group = group; }
    }

    private readonly struct GroupKey : IEquatable<GroupKey>
    {
        private readonly string consumer;
        private readonly string group;
        internal GroupKey(string consumer, string group)
        {
            this.consumer = consumer;
            this.group = group;
        }
        public bool Equals(GroupKey other) =>
            string.Equals(consumer, other.consumer, StringComparison.Ordinal)
            && string.Equals(group, other.group, StringComparison.Ordinal);
        public override bool Equals(object obj) => obj is GroupKey other && Equals(other);
        public override int GetHashCode() => unchecked(
            StringComparer.Ordinal.GetHashCode(consumer) * 397
            ^ StringComparer.Ordinal.GetHashCode(group));
    }
}
