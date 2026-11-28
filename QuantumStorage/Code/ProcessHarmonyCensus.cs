using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;

namespace Game.Systems.QuantumStorage
{
    // Public metadata only, once at installation/load. Never recreate wrappers to
    // repair a changed owner set silently; refusal leaves native behavior available.
    internal sealed class ProcessHarmonyCensus
    {
        private readonly string owner;
        private readonly Func<MethodInfo, bool> include;
        private string[] expected;
        internal ProcessHarmonyCensus(string owner, Func<MethodInfo, bool> include = null) { this.owner = owner; this.include = include; }
        internal void Capture() { expected = Read(); }
        internal void Validate()
        {
            if (expected == null || !expected.SequenceEqual(Read()))
                throw new InvalidOperationException("Retained Quantum hook membership changed; restart required.");
        }
        private string[] Read()
        {
            var result = new List<string>();
            foreach (var target in Harmony.GetAllPatchedMethods())
            {
                var info = Harmony.GetPatchInfo(target);
                if (info == null) continue;
                void Add(IEnumerable<Patch> patches, string kind)
                {
                    foreach (var patch in patches.Where(p => p.owner == owner && (include == null || include(p.PatchMethod))))
                        result.Add(Id(target) + kind + Id(patch.PatchMethod) + ":" + patch.priority + ":" + patch.index +
                            ":" + string.Join(",", patch.before ?? Array.Empty<string>()) + ":" + string.Join(",", patch.after ?? Array.Empty<string>()));
                }
                Add(info.Prefixes, "pre"); Add(info.Postfixes, "post");
                Add(info.Transpilers, "il"); Add(info.Finalizers, "fin");
            }
            result.Sort(StringComparer.Ordinal);
            return result.ToArray();
        }
        private static string Id(MethodBase method) => method.Module.ModuleVersionId + ":" + method.MetadataToken + ":";
    }
}
