using System.Collections.Generic;
using System.Reflection;

// Deliberately inert public metadata shapes. No generated wrapper/detour behavior.
namespace HarmonyLib
{
    public sealed class Patch
    {
        public string owner;
        public MethodInfo PatchMethod;
        public int priority, index;
        public string[] before, after;
    }
    public sealed class Patches
    {
        public readonly List<Patch> Prefixes = new(), Postfixes = new(), Transpilers = new(), Finalizers = new();
    }
    public static class Harmony
    {
        public static readonly Dictionary<MethodBase, Patches> Info = new();
        public static readonly List<MethodBase> Targets = new();
        public static IEnumerable<MethodBase> GetAllPatchedMethods() => Targets;
        public static Patches GetPatchInfo(MethodBase method) => Info.TryGetValue(method, out var info) ? info : null;
    }
}
