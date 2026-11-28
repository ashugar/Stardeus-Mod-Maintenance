using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;

namespace AutoUtilitiesModFramework;

// A snapshot of Harmony's public membership metadata, not executable detour state.
internal sealed class ProcessHookMembership
{
    internal MethodInfo PatchMethod { get; }
    internal FrameworkHookKind Kind { get; }
    internal string OwnerId { get; }
    internal int Priority { get; }
    internal IReadOnlyList<string> Before { get; }
    internal IReadOnlyList<string> After { get; }
    internal int Index { get; }

    internal ProcessHookMembership(MethodInfo patchMethod, FrameworkHookKind kind,
        string ownerId, int priority, IEnumerable<string> before,
        IEnumerable<string> after, int index)
    {
        PatchMethod = patchMethod;
        Kind = kind;
        OwnerId = ownerId;
        Priority = priority;
        // Foreign metadata is copied exactly; it is not subject to declaration validation.
        Before = Array.AsReadOnly((before ?? new string[0]).ToArray());
        After = Array.AsReadOnly((after ?? new string[0]).ToArray());
        Index = index;
    }
}

internal interface IProcessHookBackend
{
    IReadOnlyList<ProcessHookMembership> Read(MethodBase original);
    void Patch(string ownerId, MethodBase original,
        IReadOnlyList<ProcessHookPatch> patches);
    void Unpatch(MethodBase original, MethodInfo patchMethod);
}

internal sealed class HarmonyProcessHookBackend : IProcessHookBackend
{
    public IReadOnlyList<ProcessHookMembership> Read(MethodBase original)
    {
        var result = new List<ProcessHookMembership>();
        Patches info = Harmony.GetPatchInfo(original);
        if (info != null)
        {
            Add(result, info.Prefixes, FrameworkHookKind.Prefix);
            Add(result, info.Postfixes, FrameworkHookKind.Postfix);
            Add(result, info.Transpilers, FrameworkHookKind.Transpiler);
            Add(result, info.Finalizers, FrameworkHookKind.Finalizer);
        }
        return result.AsReadOnly();
    }

    private static void Add(List<ProcessHookMembership> result,
        IEnumerable<Patch> patches, FrameworkHookKind kind)
    {
        foreach (Patch patch in patches)
            result.Add(new ProcessHookMembership(patch.PatchMethod, kind,
                patch.owner, patch.priority, patch.before, patch.after, patch.index));
    }

    public void Patch(string ownerId, MethodBase original,
        IReadOnlyList<ProcessHookPatch> patches)
    {
        HarmonyMethod prefix = null, postfix = null, transpiler = null, finalizer = null;
        foreach (ProcessHookPatch patch in patches)
        {
            var method = new HarmonyMethod(patch.PatchMethod)
            {
                priority = patch.Priority,
                before = patch.Before.ToArray(),
                after = patch.After.ToArray()
            };
            switch (patch.Kind)
            {
                case FrameworkHookKind.Prefix: prefix = method; break;
                case FrameworkHookKind.Postfix: postfix = method; break;
                case FrameworkHookKind.Transpiler: transpiler = method; break;
                case FrameworkHookKind.Finalizer: finalizer = method; break;
                default: throw new ArgumentOutOfRangeException(nameof(patches));
            }
        }
        new Harmony(ownerId).Patch(original, prefix, postfix, transpiler, finalizer);
    }

    public void Unpatch(MethodBase original, MethodInfo patchMethod)
    {
        // Harmony's method overload is not owner scoped. The registry must first
        // establish exclusive matching membership on this original.
        new Harmony("AutoUtilitiesModFramework.ProcessHookCleanup")
            .Unpatch(original, patchMethod);
    }
}
