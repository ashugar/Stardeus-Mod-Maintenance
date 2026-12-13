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
        private readonly string diagnosticPath;
        private ScopeDiagnostics diagnostics;
        private bool diagnosticsDisabled;
        private bool missingTableReported;

        internal string Reason { get; private set; } = "Not checked";

        internal ObjectIndexScope() : this(null)
        {
        }

        // The alternate path is used only by isolated diagnostic fixtures.
        internal ObjectIndexScope(string diagnosticLogPath)
        {
            try
            {
                var libraryDirectory = Path.GetDirectoryName(
                    typeof(ObjectIndexScope).Assembly.Location);
                diagnosticPath = diagnosticLogPath ?? Path.Combine(
                    libraryDirectory ?? "", "..", "Logs", "ObjectIndexScope.log");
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
                if (disposed)
                {
                    return false;
                }
                ObserveNative();
                if (reviewedModules == null)
                {
                    if (!missingTableReported)
                    {
                        missingTableReported = true;
                        ReportDecision(null, null, -1, Generation);
                    }
                    return false;
                }
                var observed = Volatile.Read(ref generation);
                if (checkedGeneration == observed)
                {
                    return supported;
                }
                supported = false;
                Assembly inspectedAssembly = null;
                Module inspectedModule = null;
                var ordinal = -1;
                try
                {
                    var ownAssembly = typeof(ObjectIndexScope).Assembly;
                    foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
                    {
                        ordinal++;
                        inspectedAssembly = assembly;
                        inspectedModule = null;
                        if (ReferenceEquals(assembly, ownAssembly))
                        {
                            continue;
                        }
                        if (assembly.IsDynamic)
                        {
                            Reason = "Dynamic assembly";
                            checkedGeneration = observed;
                            ReportDecision(assembly, null, ordinal, observed);
                            return false;
                        }
                        foreach (var module in assembly.GetModules())
                        {
                            inspectedModule = module;
                            if (!IsReviewedModule(module.ModuleVersionId))
                            {
                                Reason = "Unreviewed executable module";
                                checkedGeneration = observed;
                                ReportDecision(assembly, module, ordinal, observed);
                                return false;
                            }
                        }
                    }
                    if (observed != Volatile.Read(ref generation))
                    {
                        Reason = "Assembly set changed during review";
                        ReportDecision(null, null, -1, observed);
                        return false;
                    }
                    // The module inventory is evidence only. No stored identity
                    // establishes that future in-place definition writes are safe.
                    Reason = "Full scan required during membership trial";
                    checkedGeneration = observed;
                    ReportDecision(null, null, -1, observed);
                    return false;
                }
                catch (Exception)
                {
                    Reason = "Executable scope could not be checked";
                    checkedGeneration = observed;
                    ReportDecision(inspectedAssembly, inspectedModule, ordinal, observed);
                    return false;
                }
            }
        }

        internal bool ObservationUnavailable => disposed || diagnosticsDisabled || diagnostics == null || diagnostics.Disabled;
        internal int NativeSample => diagnostics?.NativeSample ?? 0;
        internal bool NativeFinished => diagnostics?.NativeFinished == true;
        internal void ReportMembership(int sample, string summary)
        {
            if (!disposed && !diagnosticsDisabled) diagnostics?.ReportMembership(sample, summary);
        }

        private void ObserveNative()
        {
            if (diagnosticsDisabled || disposed) return;
            try
            {
                if (diagnostics == null)
                    diagnostics = new ScopeDiagnostics(diagnosticPath, generationProvider: () => Generation);
                diagnostics.MaybeObserveNative(Generation);
            }
            catch (Exception) { diagnosticsDisabled = true; }
        }
        private void ReportDecision(Assembly assembly, Module module,
            int ordinal, int observed)
        {
            if (diagnosticsDisabled || disposed)
            {
                return;
            }
            try
            {
                if (diagnostics == null)
                {
                    diagnostics = new ScopeDiagnostics(diagnosticPath,
                        generationProvider: () => Generation);
                }
                diagnostics.Report(Reason, assembly, module, ordinal, observed);
            }
            catch (Exception)
            {
                // Diagnostics must not escape into the system's game-log path.
                diagnosticsDisabled = true;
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
            diagnostics?.Dispose();
            diagnostics = null;
        }

    }
}
