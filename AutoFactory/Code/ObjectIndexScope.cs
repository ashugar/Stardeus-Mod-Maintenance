using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Threading;

namespace AutoFactory
{
    // Only the membership lookup can be reused. Loaded assemblies are diagnostic
    // context, never proof that an object will retain its definition.
    internal sealed class ObjectIndexScope : IDisposable
    {
        private int generation;
        private bool disposed;
        private readonly string diagnosticPath;
        private readonly Func<MethodBase, bool> isPatched;
        private ScopeDiagnostics diagnostics;
        private bool diagnosticsDisabled;
        private Type checkedRecord, checkedProduct;
        private MethodBase[] dependencies;
        private int reportedGeneration = -1;
        private string reportedReason;

        internal string Reason { get; private set; } = "Not checked";

        // Portable fixtures provide an isolated log and can simulate patch changes.
        internal ObjectIndexScope(string path) : this(path, method => false) { }

        internal ObjectIndexScope(string path, Func<MethodBase, bool> patchCheck)
        {
            isPatched = patchCheck;
            try
            {
                diagnosticPath = path ?? Path.Combine(Path.GetDirectoryName(
                    typeof(ObjectIndexScope).Assembly.Location) ?? "", "..", "Logs", "ObjectIndexScope.log");
            }
            catch (Exception) { diagnosticsDisabled = true; }
            AppDomain.CurrentDomain.AssemblyLoad += OnAssemblyLoad;
        }

        private void OnAssemblyLoad(object sender, AssemblyLoadEventArgs args)
        {
            Interlocked.Increment(ref generation);
        }

        internal int Generation => Volatile.Read(ref generation);
        internal bool IsCurrentGeneration(int observed) => !disposed && observed == Generation;

        internal bool CanReuse<T>(Type record, HashSet<T> products) where T : class
        {
            if (disposed) return false;
            ObserveNative();
            try
            {
                if (record == null || products == null || products.GetType() != typeof(HashSet<T>)
                    || !ReferenceEquals(products.Comparer, EqualityComparer<T>.Default))
                    return Decide(false, "Unsupported membership catalog or comparer", record);
                if (dependencies == null || checkedRecord != record || checkedProduct != typeof(T))
                {
                    dependencies = null;
                    var failure = Resolve<T>(record, products.Comparer, out var methods);
                    if (failure != null) return Decide(false, failure, record);
                    checkedRecord = record;
                    checkedProduct = typeof(T);
                    dependencies = methods;
                }
                if (!MethodsUnchanged()) return false;
                return Decide(true, "Eligible for live negative membership checks", record);
            }
            catch (Exception)
            {
                return Decide(false, "Membership metadata unavailable", record);
            }
        }

        internal bool MethodsUnchanged()
        {
            if (disposed || dependencies == null) return false;
            if (isPatched == null) return Decide(false, "Membership patch state unavailable", checkedRecord);
            try
            {
                foreach (var method in dependencies)
                    if (isPatched(method))
                        return Decide(false, "Patched membership method " + method.DeclaringType.Name + "." + method.Name, checkedRecord);
                return true;
            }
            catch (Exception)
            {
                return Decide(false, "Membership patch state unavailable", checkedRecord);
            }
        }

        private static string Resolve<T>(Type record, IEqualityComparer<T> comparer,
            out MethodBase[] dependencies) where T : class
        {
            dependencies = null;
            var product = typeof(T);
            const BindingFlags instance = BindingFlags.Public | BindingFlags.Instance;
            var field = record.GetField("Def", instance | BindingFlags.DeclaredOnly);
            if (!record.IsSealed || !record.IsClass || field == null || field.FieldType != product
                || field.IsInitOnly || field.IsStatic || field.GetRequiredCustomModifiers().Length != 0)
                return "Unsupported live Def field";
            if (!product.IsSealed || product.BaseType != typeof(object)
                || typeof(IEquatable<T>).IsAssignableFrom(product))
                return "Unsupported definition equality";
            foreach (var m in product.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.DeclaredOnly))
                if (m.Name == "op_Equality" || m.Name == "op_Inequality")
                    return "Unsupported definition equality operator";

            var equals = product.GetMethod("Equals", instance, null, new[] { typeof(object) }, null);
            var hash = product.GetMethod("GetHashCode", instance, null, Type.EmptyTypes, null);
            if (equals?.DeclaringType != typeof(object) || equals.ReturnType != typeof(bool)
                || hash?.DeclaringType != typeof(object) || hash.ReturnType != typeof(int))
                return "Unsupported definition Equals or GetHashCode";
            var set = typeof(HashSet<T>);
            var contains = set.GetMethod("Contains", instance | BindingFlags.DeclaredOnly,
                null, new[] { product }, null);
            if (contains == null || contains.ReturnType != typeof(bool) || contains.IsGenericMethod)
                return "Unsupported HashSet.Contains signature";
            var implementation = comparer.GetType();
            var equalPair = implementation.GetMethod("Equals", instance, null, new[] { product, product }, null);
            var hashOne = implementation.GetMethod("GetHashCode", instance, null, new[] { product }, null);
            if (implementation.Assembly != typeof(EqualityComparer<>).Assembly
                || equalPair == null || equalPair.ReturnType != typeof(bool)
                || hashOne == null || hashOne.ReturnType != typeof(int))
                return "Unsupported default comparer methods";
            // Use the declaring type even when reflection returns an inherited wrapper.
            equals = typeof(object).GetMethod("Equals", new[] { typeof(object) });
            hash = typeof(object).GetMethod("GetHashCode", Type.EmptyTypes);
            var methods = new List<MethodBase> { contains, equals, hash, equalPair, hashOne };
            // The installed Mono uses InternalGetHashCode. CoreCLR uses FindItemIndex.
            foreach (var name in new[] { "InternalGetHashCode", "FindItemIndex" })
            {
                var helper = set.GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic
                    | BindingFlags.DeclaredOnly, null, new[] { product }, null);
                if (helper == null) continue;
                if (helper.ReturnType != typeof(int) || helper.IsGenericMethod)
                    return "Unsupported membership helper " + name;
                methods.Add(helper);
            }
            if (methods.Count == 5) return "Unknown HashSet lookup implementation";
            var helperMethod = methods[5];
            var comparerContract = typeof(IEqualityComparer<T>);
            var compare = comparerContract.GetMethod("Equals", new[] { product, product });
            var compute = comparerContract.GetMethod("GetHashCode", new[] { product });
            var lookup = helperMethod.Name == "FindItemIndex" ? helperMethod : contains;
            if (methods.Count != 6 || !Calls(contains, helperMethod)
                || !Calls(lookup, compare) || !Calls(helperMethod, compute)
                || !Calls(equalPair, equals) || !Calls(hashOne, hash))
                return "Unsupported membership lookup or equality dispatch";
            dependencies = methods.ToArray();
            return null;
        }

        // Check the dependency edges we rely on, independent of offsets or binary identity.
        internal static bool Calls(MethodBase caller, MethodBase expected)
        {
            if (expected == null) return false;
            var matches = 0;
            var budget = 128;
            var context = caller.DeclaringType.GetGenericArguments();
            return IlObservation.Analyze(caller.GetMethodBody()?.GetILAsByteArray(), (token, kind) =>
            {
                if (kind == "method" && expected.Equals(
                    caller.Module.ResolveMethod(token, context, Type.EmptyTypes))) matches++;
                return "checked";
            }, _ => { }, ref budget, new IlObservation.Progress(), callsOnly: true) && matches == 1;
        }

        private bool Decide(bool eligible, string reason, Type record)
        {
            Reason = reason;
            var current = Generation;
            if (reportedReason != reason || reportedGeneration != current)
            {
                reportedGeneration = current;
                reportedReason = reason;
                try { ReportDecision(record?.Assembly, record?.Module, -1, current); }
                catch (Exception) { diagnosticsDisabled = true; }
            }
            return eligible;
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


        public void Dispose()
        {
            if (disposed)
            {
                return;
            }
            disposed = true;
            dependencies = null;
            AppDomain.CurrentDomain.AssemblyLoad -= OnAssemblyLoad;
            diagnostics?.Dispose();
            diagnostics = null;
        }

    }
}
