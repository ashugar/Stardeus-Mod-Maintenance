using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;

namespace AutoUtilitiesModFramework;

/// <summary>The supported ordinary Harmony patch kinds.</summary>
public enum FrameworkHookKind
{
    Prefix,
    Postfix,
    Transpiler,
    Finalizer
}

/// <summary>An immutable declaration of one exact original and static patch.</summary>
/// <remarks>
/// This declaration does not validate a patch's gameplay behavior or make a
/// transpiler atomic. Consumers must review native fallback and partial failure.
/// Patch methods must be non-generic static methods on non-generic types:
/// Harmony 2.2.2's stored patch identity does not preserve generic context.
/// </remarks>
public sealed class ProcessHookPatch
{
    public MethodBase Original { get; }
    public MethodInfo PatchMethod { get; }
    public FrameworkHookKind Kind { get; }
    public int Priority { get; }
    public IReadOnlyList<string> Before { get; }
    public IReadOnlyList<string> After { get; }

    public ProcessHookPatch(MethodBase original, MethodInfo patch,
        FrameworkHookKind kind, int priority = 400, string[] before = null,
        string[] after = null)
    {
        HookIdentity.ValidateMethod(original, nameof(original));
        HookIdentity.ValidateMethod(patch, nameof(patch));
        if (!patch.IsStatic)
            throw new ArgumentException("Patch methods must be static.", nameof(patch));
        if (patch.IsGenericMethod || patch.DeclaringType.IsGenericType)
            throw new ArgumentException("Generic patch methods and generic patch declaring types are not supported.", nameof(patch));
        if (typeof(MethodInfo).IsAssignableFrom(patch.ReturnType))
            throw new ArgumentException("Patch factories are not supported.", nameof(patch));
        if (!Enum.IsDefined(typeof(FrameworkHookKind), kind))
            throw new ArgumentOutOfRangeException(nameof(kind));
        Original = original;
        PatchMethod = patch;
        Kind = kind;
        // Harmony 2.2.2 treats -1 as its default-priority sentinel and publishes
        // priority 400. Freeze that effective value for verification and cleanup.
        Priority = priority == -1 ? 400 : priority;
        Before = HookIdentity.CopyOwners(before, nameof(before));
        After = HookIdentity.CopyOwners(after, nameof(after));
    }
}

/// <summary>A fixed process-lifetime hook group owned by one registered consumer.</summary>
/// <remarks>
/// A group retains method declarations, never world state or callbacks. Once
/// attempted, its identity and declarations cannot be changed until restart.
/// </remarks>
public sealed class ProcessHookGroup
{
    public string ConsumerId { get; }
    public string GroupId { get; }
    public string HarmonyOwnerId { get; }
    public IReadOnlyList<ProcessHookPatch> Patches { get; }

    public ProcessHookGroup(string consumerId, string groupId,
        string harmonyOwnerId, IEnumerable<ProcessHookPatch> patches)
    {
        HookIdentity.ValidateId(consumerId, nameof(consumerId));
        HookIdentity.ValidateId(groupId, nameof(groupId));
        HookIdentity.ValidateId(harmonyOwnerId, nameof(harmonyOwnerId));
        if (patches == null) throw new ArgumentNullException(nameof(patches));
        ProcessHookPatch[] copy = patches.ToArray();
        if (copy.Length == 0 || copy.Any(p => p == null))
            throw new ArgumentException("A group requires non-null patches.", nameof(patches));
        for (int i = 0; i < copy.Length; i++)
        {
            for (int j = 0; j < i; j++)
            {
                if (!HookIdentity.SameMethod(copy[i].Original, copy[j].Original)) continue;
                if (copy[i].Kind == copy[j].Kind)
                    throw new ArgumentException("Only one patch of each kind per original is supported.", nameof(patches));
                if (HookIdentity.SameMethod(copy[i].PatchMethod, copy[j].PatchMethod))
                    throw new ArgumentException("A patch method cannot occupy multiple kinds on one original.", nameof(patches));
            }
        }
        ConsumerId = consumerId;
        GroupId = groupId;
        HarmonyOwnerId = harmonyOwnerId;
        Patches = new ReadOnlyCollection<ProcessHookPatch>(copy);
    }
}

/// <summary>Installation metadata outcomes, not gameplay activation states.</summary>
public enum ProcessHookStatus
{
    Installed,
    Retained,
    RejectedBeforeMutation,
    DriftedRestartRequired,
    FailedRestartRequiredCleanupUnconfirmed
}

/// <summary>A bounded outcome that does not retain exceptions or world objects.</summary>
public sealed class ProcessHookResult
{
    public ProcessHookStatus Status { get; }
    public bool Success => Status == ProcessHookStatus.Installed
        || Status == ProcessHookStatus.Retained;
    public bool RestartRequired => Status == ProcessHookStatus.DriftedRestartRequired
        || Status == ProcessHookStatus.FailedRestartRequiredCleanupUnconfirmed;
    public bool CleanupUnconfirmed => Status
        == ProcessHookStatus.FailedRestartRequiredCleanupUnconfirmed;
    public string Message { get; }

    internal ProcessHookResult(ProcessHookStatus status, string message)
    {
        Status = status;
        string text = message ?? string.Empty;
        Message = text.Length <= 512 ? text : text.Substring(0, 512);
    }
}

internal static class HookIdentity
{
    internal static void ValidateId(string value, string parameter)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("A nonblank identity is required.", parameter);
    }

    internal static void ValidateMethod(MethodBase method, string parameter)
    {
        if (method == null) throw new ArgumentNullException(parameter);
        try
        {
            // Harmony rejects inherited original aliases and reconstructs
            // patch methods from their declaring module, not ReflectedType.
            if (method is DynamicMethod || method.DeclaringType == null
                || method.ReflectedType != method.DeclaringType
                || method.Module.Assembly.IsDynamic || method.ContainsGenericParameters
                || method.DeclaringType.ContainsGenericParameters
                || (method.MetadataToken & unchecked((int)0xff000000)) != 0x06000000
                || method.Module.ModuleVersionId == Guid.Empty)
                throw new ArgumentException("A stable, closed metadata method is required.", parameter);
        }
        catch (ArgumentException) { throw; }
        catch (Exception)
        {
            throw new ArgumentException("Method identity could not be established.", parameter);
        }
    }

    internal static IReadOnlyList<string> CopyOwners(IEnumerable<string> owners,
        string parameter)
    {
        string[] copy = owners == null ? new string[0] : owners.ToArray();
        if (copy.Any(string.IsNullOrWhiteSpace)
            || copy.Distinct(StringComparer.Ordinal).Count() != copy.Length)
            throw new ArgumentException("Ordering owners must be nonblank and unique.", parameter);
        return new ReadOnlyCollection<string>(copy);
    }

    internal static bool SameMethod(MethodBase a, MethodBase b) => Equals(a, b);

    internal static bool SameStrings(IReadOnlyList<string> a, IReadOnlyList<string> b)
    {
        if (a.Count != b.Count) return false;
        for (int i = 0; i < a.Count; i++)
            if (!string.Equals(a[i], b[i], StringComparison.Ordinal)) return false;
        return true;
    }

    internal static bool SamePatch(ProcessHookPatch a, ProcessHookPatch b) =>
        SameMethod(a.Original, b.Original) && SameMethod(a.PatchMethod, b.PatchMethod)
        && a.Kind == b.Kind && a.Priority == b.Priority
        && SameStrings(a.Before, b.Before) && SameStrings(a.After, b.After);
}
