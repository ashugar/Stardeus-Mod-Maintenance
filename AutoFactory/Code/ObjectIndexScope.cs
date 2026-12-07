using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Threading;

namespace AutoFactory
{
    // The public ObjData.Def field has no invalidation signal. Reuse is therefore
    // restricted to the reviewed executable scope; unknown code uses the full scan.
    // This is a compatibility guard, not a security boundary for untrusted code.
    internal sealed class ObjectIndexScope : IDisposable
    {
        private int generation;
        private int checkedGeneration = -1;
        private bool supported;
        private bool disposed;
        private readonly HashSet<Guid> reviewedModules;

        internal string Reason { get; private set; } = "Not checked";

        internal ObjectIndexScope()
        {
            try
            {
                var libraryDirectory = Path.GetDirectoryName(
                    typeof(ObjectIndexScope).Assembly.Location);
                var file = Path.Combine(libraryDirectory ?? "", "..",
                    "ObjectIndexScope.modules");
                if (!TryParseModules(File.ReadAllLines(file), out reviewedModules))
                {
                    Reason = "Executable scope table is invalid";
                }
            }
            catch (Exception)
            {
                Reason = "Executable scope table is unavailable";
            }
            AppDomain.CurrentDomain.AssemblyLoad += OnAssemblyLoad;
        }

        private void OnAssemblyLoad(object sender, AssemblyLoadEventArgs args)
        {
            Interlocked.Increment(ref generation);
        }

        internal int Generation => Volatile.Read(ref generation);

        internal bool IsCurrentGeneration(int observed)
        {
            return !disposed && observed == Volatile.Read(ref generation);
        }

        internal void ValidateUnchanged(int observed)
        {
            if (!IsCurrentGeneration(observed))
            {
                throw new InvalidOperationException(
                    "Executable scope changed during inventory counting.");
            }
        }

        internal bool IsSupported
        {
            get
            {
                if (disposed || reviewedModules == null)
                {
                    return false;
                }
                var observed = Volatile.Read(ref generation);
                if (checkedGeneration == observed)
                {
                    return supported;
                }
                supported = false;
                try
                {
                    var ownAssembly = typeof(ObjectIndexScope).Assembly;
                    foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
                    {
                        if (ReferenceEquals(assembly, ownAssembly))
                        {
                            continue;
                        }
                        if (assembly.IsDynamic)
                        {
                            Reason = "Dynamic assembly";
                            checkedGeneration = observed;
                            return false;
                        }
                        foreach (var module in assembly.GetModules())
                        {
                            if (!IsReviewedModule(module.ModuleVersionId))
                            {
                                Reason = "Unreviewed executable module";
                                checkedGeneration = observed;
                                return false;
                            }
                        }
                    }
                    if (observed != Volatile.Read(ref generation))
                    {
                        Reason = "Assembly set changed during review";
                        return false;
                    }
                    supported = true;
                    Reason = "Reviewed executable scope";
                    checkedGeneration = observed;
                    return true;
                }
                catch (Exception)
                {
                    Reason = "Executable scope could not be checked";
                    checkedGeneration = observed;
                    return false;
                }
            }
        }

        internal bool IsReviewedModule(Guid module)
        {
            return reviewedModules?.Contains(module) == true;
        }

        internal static bool TryParseModules(IEnumerable<string> lines,
            out HashSet<Guid> modules)
        {
            modules = null;
            if (lines == null)
            {
                return false;
            }
            var parsed = new HashSet<Guid>();
            foreach (var line in lines)
            {
                if (line == null || !Guid.TryParseExact(line, "D", out var id)
                    || id == Guid.Empty || !parsed.Add(id))
                {
                    return false;
                }
            }
            if (parsed.Count == 0)
            {
                return false;
            }
            modules = parsed;
            return true;
        }

        public void Dispose()
        {
            if (disposed)
            {
                return;
            }
            disposed = true;
            supported = false;
            AppDomain.CurrentDomain.AssemblyLoad -= OnAssemblyLoad;
        }

    }
}
