using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Text;
using AutoFactory;

internal static class Program
{
    private const int FileLimit = 1024 * 1024;
    private static int checks;
    private static string root;
    private static Assembly memory, dynamic;

    private static void Check(bool condition, string name)
    {
        if (!condition) throw new Exception("FAIL: " + name);
        checks++;
    }

    private static string Log(string name)
    {
        var directory = Path.Combine(root, name);
        Directory.CreateDirectory(directory);
        return Path.Combine(directory, "ObjectIndexScope.log");
    }

    private static void Target() { }
    private static Action PointerOnly() => Target;
    private static void SingleCall() => Target();
    private static void DuplicateCall() { Target(); Target(); }

    private static void Main()
    {
        MethodInfo Fixture(string name) => typeof(Program).GetMethod(name, BindingFlags.NonPublic | BindingFlags.Static);
        var target = Fixture(nameof(Target));
        Check(ObjectIndexScope.Calls(Fixture(nameof(SingleCall)), target), "direct call accepted");
        Check(!ObjectIndexScope.Calls(Fixture(nameof(PointerOnly)), target), "function pointer rejected");
        Check(!ObjectIndexScope.Calls(Fixture(nameof(DuplicateCall)), target), "duplicate calls rejected");
        root = Environment.GetEnvironmentVariable("SCOPE_DIAGNOSTIC_TEST_ROOT")
            ?? Path.Combine(Path.GetTempPath(), "AF-ScopeDiagnostics-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        Environment.SetEnvironmentVariable("AF_SCOPE_TEST_CCTOR", null);
        Environment.SetEnvironmentVariable("AF_SCOPE_TEST_ATTRIBUTE", null);
        memory = Assembly.Load(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory,
            "ScopeDiagnosticFixture.dll")));
        dynamic = Generated("ScopeDynamic", 1, 1, 1);
        Check(!memory.IsDynamic && string.IsNullOrEmpty(memory.Location), "ordinary in-memory fixture");
        Check(dynamic.IsDynamic, "dynamic fixture");

        var oldOut = Console.Out; var oldError = Console.Error;
        var capturedOut = new StringWriter(); var capturedError = new StringWriter();
        Console.SetOut(capturedOut); Console.SetError(capturedError);
        try
        {
            DecisionsAndSnapshots();
            ReentrantSnapshot();
            Caps();
            FailuresAndRotation();
            ScopeIntegration();
            Check(string.IsNullOrEmpty(Environment.GetEnvironmentVariable("AF_SCOPE_TEST_CCTOR")),
                "metadata inspection did not execute static initializer");
            Check(string.IsNullOrEmpty(Environment.GetEnvironmentVariable("AF_SCOPE_TEST_ATTRIBUTE")),
                "metadata inspection did not instantiate attribute");
            Check(capturedOut.ToString().Length == 0 && capturedError.ToString().Length == 0,
                "diagnostics never used Console output");
        }
        finally { Console.SetOut(oldOut); Console.SetError(oldError); }
        Console.WriteLine("PASS " + checks + " scope diagnostic assertions. Actual production sources; isolated .NET reflection/IO fixtures.");
        Console.WriteLine("No Unity process, native Mono, gameplay, ownership getters or save/load exercised. Reflection enumeration has cooperative bounds, not a hard allocation/time guarantee.");
        Console.WriteLine("Retained test logs: " + root);
    }

    private static void DecisionsAndSnapshots()
    {
        var path = Log("decisions"); var providerCalls = 0;
        var own = typeof(Program).Assembly;
        using var logger = new ScopeDiagnostics(path, () =>
        {
            providerCalls++; return new[] { own, memory, dynamic };
        });
        Check(!File.Exists(path), "constructor is lazy");
        logger.Report("Unreviewed executable module", own, own.ManifestModule, 4, 7);
        Check(logger.DecisionCount == 1 && logger.SnapshotCount == 1, "first decision and snapshot");
        var first = File.ReadAllText(path);
        Check(first.Contains(own.GetName().Name), "rejecting identity recorded");
        Check(first.Contains(own.ManifestModule.ModuleVersionId.ToString()), "rejecting MVID recorded");
        Check(first.Contains("HarmonySharedState") && first.Contains("originals") && first.Contains("state"),
            "non-dynamic in-memory holder fields recorded despite earlier refusal");
        Check(first.Contains(dynamic.GetName().Name), "later dynamic assembly included despite earlier refusal");
        Check(first.Contains("unknown", StringComparison.OrdinalIgnoreCase), "creator remains unknown");
        for (var i = 0; i < 100; i++) logger.Report("Unreviewed executable module", own, own.ManifestModule, 4, 7);
        Check(logger.DecisionCount == 1 && logger.SnapshotCount == 1 && providerCalls == 1,
            "repeated identical decision does no snapshot work");
        Check(File.ReadAllText(path) == first, "identical decision emits nothing");
        logger.Report("Unreviewed executable module", own, own.ManifestModule, 4, 8);
        Check(logger.DecisionCount == 1 && logger.SnapshotCount == 2 && providerCalls == 2,
            "generation change refreshes snapshot without duplicate decision");
        for (var i = 9; i < 20; i++) logger.Report("Unreviewed executable module", own, own.ManifestModule, 4, i);
        Check(logger.DecisionCount == 1 && logger.SnapshotCount == 2 && providerCalls == 2,
            "snapshot refresh limited to two");
        Check(File.ReadAllText(path).Contains("snapshot-limit"), "snapshot cap explicitly marked");
        logger.Report("Unreviewed executable module", memory, memory.ManifestModule, 5, 20);
        Check(logger.DecisionCount == 2, "same reason different identity emits decision");
        logger.Report("Dynamic assembly", dynamic, dynamic.ManifestModule, 6, 20);
        Check(logger.DecisionCount == 3, "dynamic refusal recorded");
        logger.Report("Unreviewed executable module", new BrokenAssembly(), null, 7, 21);
        Check(!logger.Disabled, "unavailable metadata is an explicit record not fatal");
        logger.Dispose(); var before = File.ReadAllText(path); var decisions = logger.DecisionCount;
        logger.Report("after dispose", own, own.ManifestModule, 8, 22);
        Check(logger.DecisionCount == decisions && File.ReadAllText(path) == before, "disposed sink emits nothing");
    }

    private static void ReentrantSnapshot()
    {
        var path = Log("reentrant");
        var own = typeof(Program).Assembly;
        var calls = 0;
        ScopeDiagnostics logger = null;
        logger = new ScopeDiagnostics(path, () =>
        {
            calls++;
            if (calls > 2) throw new Exception("unexpected recursive provider");
            logger.Report("nested provider", own, own.ManifestModule, 7, 3);
            return Array.Empty<Assembly>();
        });
        using (logger)
        {
            logger.Report("outer report", own, own.ManifestModule, 0, 3);
            Check(calls == 1, "reentrant provider is not recursively invoked");
            Check(logger.DecisionCount == 1 && logger.SnapshotCount == 1,
                "reentrant report creates no extra decision or snapshot");
            Check(!logger.Disabled, "reentrant report does not disable diagnostics");
            Check(!File.ReadAllText(path).Contains("nested provider"), "nested report is suppressed");
            logger.Report("later report", own, own.ManifestModule, 1, 3);
            Check(logger.DecisionCount == 2 && logger.SnapshotCount == 1 && calls == 1,
                "reporting guard clears after outer report");
        }
    }

    private static void Caps()
    {
        var own = typeof(Program).Assembly;
        var path = Log("assembly-cap");
        using (var logger = new ScopeDiagnostics(path, () => Enumerable.Repeat(own, 520).ToArray()))
        {
            logger.Report("Unreviewed executable module", own, own.ManifestModule, 0, 0);
            var text = File.ReadAllText(path);
            Check(text.Contains("trunc", StringComparison.OrdinalIgnoreCase) || text.Contains("limit", StringComparison.OrdinalIgnoreCase),
                "assembly cap explicitly marked");
            Check(CountLines(text, "assembly ordinal=") <= ScopeDiagnostics.MaxAssemblies, "assembly rows stay within cap");
            Check(new FileInfo(path).Length <= FileLimit, "assembly-cap file bounded");
        }

        foreach (var kind in new[] { "types", "methods", "fields", "details" })
        {
            path = Log("cap-" + kind);
            var assemblies = kind == "details"
                ? Enumerable.Range(0, 6).Select(i => Generated("ScopeDetail" + i, 1, 0, 0)).ToArray()
                : new[] { Generated("ScopeCap" + kind, kind == "types" ? 70 : 1,
                    kind == "methods" ? 300 : 0, kind == "fields" ? 300 : 0) };
            using var logger = new ScopeDiagnostics(path, () => assemblies);
            logger.Report("Dynamic assembly", assemblies[0], assemblies[0].ManifestModule, 0, 0);
            var text = File.ReadAllText(path);
            Check(text.Contains("trunc", StringComparison.OrdinalIgnoreCase) || text.Contains("limit", StringComparison.OrdinalIgnoreCase),
                kind + " cap explicitly marked");
            Check(CountLines(text, "type name=") <= ScopeDiagnostics.MaxTypes, kind + " type rows bounded");
            Check(CountLines(text, "method name=") <= ScopeDiagnostics.MaxMethods, kind + " method rows bounded");
            Check(CountLines(text, "field name=") <= ScopeDiagnostics.MaxFields, kind + " field rows bounded");
            Check(CountLines(text, "detail assembly=") <= ScopeDiagnostics.MaxDetailedAssemblies, kind + " detailed assembly rows bounded");
            Check(new FileInfo(path).Length <= FileLimit, kind + " output bounded");
        }

        path = Log("text-cap");
        using (var logger = new ScopeDiagnostics(path, () => Enumerable.Repeat<Assembly>(new LongAssembly(), 512).ToArray()))
        {
            logger.Report("large metadata", own, own.ManifestModule, 0, 0);
            var text = File.ReadAllText(path);
            Check(text.Contains("text-limit"), "snapshot text cap explicitly marked");
            Check(new FileInfo(path).Length <= 256 * 1024, "snapshot text bounded below byte budget");
        }

        path = Log("late-generated");
        var lateDynamic = Generated("LateVisibleDynamic", 1, 1, 1);
        var pressured = Enumerable.Repeat<Assembly>(new LongAssembly(), 500)
            .Concat(new[] { memory, lateDynamic }).ToArray();
        using (var logger = new ScopeDiagnostics(path, () => pressured))
        {
            logger.Report("Unreviewed executable module", own, own.ManifestModule, 0, 0);
            var text = File.ReadAllText(path);
            Check(text.Contains(lateDynamic.GetName().Name), "late dynamic identity survives ordinary-row text pressure");
            Check(text.Contains("HarmonySharedState") && text.Contains("originals"),
                "late in-memory holder metadata survives ordinary-row text pressure");
            Check(text.Contains("text-limit"), "ordinary-row text pressure marked incomplete");
            Check(CountLines(text, "method name=") <= ScopeDiagnostics.MaxMethods, "late generated detail remains bounded");
        }

        path = Log("decision-cap");
        using (var logger = new ScopeDiagnostics(path, () => Array.Empty<Assembly>()))
        {
            for (var i = 0; i < 50; i++) logger.Report("refusal " + i, own, own.ManifestModule, i, i);
            Check(logger.DecisionCount <= 32, "decision limit enforced");
            var text = File.ReadAllText(path);
            Check(text.Contains("limit", StringComparison.OrdinalIgnoreCase) || text.Contains("trunc", StringComparison.OrdinalIgnoreCase),
                "decision limit explicitly marked");
            Check(new FileInfo(path).Length <= FileLimit, "decision output bounded");
        }

        path = Log("metadata-errors");
        using (var logger = new ScopeDiagnostics(path, () => new Assembly[] { new BrokenAssembly(), dynamic }))
        {
            logger.Report("unavailable", new BrokenAssembly(), null, 0, 0);
            Check(File.ReadAllText(path).Contains("error", StringComparison.OrdinalIgnoreCase)
                || File.ReadAllText(path).Contains("unavailable", StringComparison.OrdinalIgnoreCase), "metadata errors marked");
            Check(!logger.Disabled, "metadata failure does not disable valid subsequent output");
        }

        path = Log("partial-types");
        using (var logger = new ScopeDiagnostics(path, () => new Assembly[] { new IncompleteAssembly() }))
        {
            logger.Report("Unreviewed executable module", own, own.ManifestModule, 0, 0);
            var text = File.ReadAllText(path);
            Check(text.Contains("type-load-error"), "partial type load marked incomplete");
            Check(text.Contains("unavailable-type"), "null partial type marked unavailable");
            Check(!logger.Disabled, "partial metadata does not disable diagnostics");
        }
    }

    private static void FailuresAndRotation()
    {
        var own = typeof(Program).Assembly;
        var path = Log("locked");
        using (var locked = new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None))
        using (var logger = new ScopeDiagnostics(path, () => Array.Empty<Assembly>()))
        {
            logger.Report("locked", own, own.ManifestModule, 0, 0);
            Check(logger.Disabled, "locked log disables only diagnostics");
        }
        path = Log("directory-as-file"); Directory.CreateDirectory(path);
        using (var logger = new ScopeDiagnostics(path, () => Array.Empty<Assembly>()))
        {
            logger.Report("bad target", own, own.ManifestModule, 0, 0);
            Check(logger.Disabled, "unwritable destination is quiet");
        }
        path = Log("provider-failure");
        using (var logger = new ScopeDiagnostics(path, () => throw new IOException("fixture")))
        {
            logger.Report("provider failed", own, own.ManifestModule, 0, 0);
            Check(logger.SnapshotCount <= 2, "throwing snapshot provider bounded");
        }
        path = Log("rotation"); File.WriteAllText(path, new string('x', FileLimit - 64), new UTF8Encoding(false));
        using (var logger = new ScopeDiagnostics(path, () => new[] { memory, dynamic }))
        {
            logger.Report("rotation", own, own.ManifestModule, 0, 0);
            Check(!logger.Disabled, "rotation succeeded");
            var files = Directory.GetFiles(Path.GetDirectoryName(path));
            Check(files.Length == 2, "exactly one rotated predecessor");
            Check(files.All(f => new FileInfo(f).Length <= FileLimit), "current and predecessor bounded");
        }
        path = Log("rotation-failure");
        File.WriteAllText(path, new string('x', FileLimit - 64), new UTF8Encoding(false));
        Directory.CreateDirectory(Path.Combine(Path.GetDirectoryName(path), "ObjectIndexScope.previous.log"));
        using (var logger = new ScopeDiagnostics(path, () => Array.Empty<Assembly>()))
        {
            logger.Report("rotation failure", own, own.ManifestModule, 0, 0);
            Check(logger.Disabled, "rotation error disables only diagnostics");
        }
    }

    private sealed class Product { }
    private sealed class Record<T> { public T Def = default; }
    private sealed class PropertyRecord { public Product Def => throw new Exception("Unexpected getter"); }
    private sealed class ReadOnlyRecord { public readonly Product Def = null; }
    private sealed class StaticRecord { public static Product Def = null; }
    private class BaseRecord { public Product Def = null; }
    private sealed class DerivedRecord : BaseRecord { }
    private class OpenProduct { }
    private sealed class DerivedProduct : OpenProduct { }
    private sealed class EquatableProduct : IEquatable<EquatableProduct>
    {
        public bool Equals(EquatableProduct other) => throw new Exception("Unexpected typed equality");
    }

    // Each fixture deliberately changes just one part of the equality contract.
#pragma warning disable CS0659, CS0660, CS0661
    private sealed class EqualityProduct
    {
        public override bool Equals(object other) => throw new Exception("Unexpected equality");
    }
    private sealed class OperatorProduct
    {
        public static bool operator ==(OperatorProduct a, OperatorProduct b) => throw new Exception("Unexpected ==");
        public static bool operator !=(OperatorProduct a, OperatorProduct b) => throw new Exception("Unexpected !=");
    }
#pragma warning restore CS0659, CS0660, CS0661
    private sealed class HashProduct
    {
        public override int GetHashCode() => throw new Exception("Unexpected hash");
    }
    private sealed class CustomComparer : IEqualityComparer<Product>
    {
        public bool Equals(Product x, Product y) => throw new Exception("Unexpected comparer equality");
        public int GetHashCode(Product x) => throw new Exception("Unexpected comparer hash");
    }

    private static Module RebuiltFixture(ObjectIndexScope scope, bool extraType)
    {
        var assembly = AssemblyBuilder.DefineDynamicAssembly(new AssemblyName("MembershipFixture"), AssemblyBuilderAccess.Run);
        var module = assembly.DefineDynamicModule("MembershipFixture");
        const TypeAttributes flags = TypeAttributes.Public | TypeAttributes.Sealed;
        if (extraType) module.DefineType("Unrelated", flags).CreateType();
        var product = module.DefineType("Product", flags).CreateType();
        var record = module.DefineType("Record", flags);
        record.DefineField("Def", product, FieldAttributes.Public);
        var test = typeof(Program).GetMethod(nameof(CheckRebuild), BindingFlags.NonPublic | BindingFlags.Static);
        test.MakeGenericMethod(product).Invoke(null, new object[] { scope, record.CreateType() });
        return module;
    }

    private static void CheckRebuild<T>(ObjectIndexScope scope, Type record) where T : class
        => Check(scope.CanReuse(record, new HashSet<T>()), "benign rebuilt membership types remain eligible");

    private static void ScopeIntegration()
    {
        var path = Log("scope-contract");
        using var scope = new ObjectIndexScope(path);
        var products = new HashSet<Product> { new Product() };
        var record = typeof(Record<Product>);
        Check(scope.CanReuse(record, products) && scope.Reason.Contains("Eligible"), "default reference membership");
        var first = RebuiltFixture(scope, false);
        var second = RebuiltFixture(scope, true);
        Check(first.ModuleVersionId != second.ModuleVersionId, "rebuilt fixtures have distinct MVIDs");
        Check(scope.CanReuse(record, products), "original types still eligible after rebuilds");
        var generation = scope.Generation;
        var before = File.ReadAllText(path);
        Generated("ScopeLate", 1, 0, 0);
        Check(scope.Generation > generation && !scope.IsCurrentGeneration(generation), "late load invalidates in-flight work");
        Check(File.ReadAllText(path) == before, "assembly-load callback does not write");
        Check(scope.CanReuse(record, products), "unrelated dynamic assembly does not block next count");

        void Reject<T>() where T : class
            => Check(!scope.CanReuse(typeof(Record<T>), new HashSet<T>()), "reject " + typeof(T).Name);
        Reject<EqualityProduct>();
        Reject<HashProduct>();
        Reject<OperatorProduct>();
        Reject<EquatableProduct>();
        Reject<OpenProduct>();
        Reject<DerivedProduct>();
        foreach (var invalid in new[] { typeof(PropertyRecord), typeof(ReadOnlyRecord), typeof(StaticRecord),
            typeof(BaseRecord), typeof(DerivedRecord), typeof(Record<object>) })
            Check(!scope.CanReuse(invalid, products), "reject record " + invalid);
        Check(scope.CanReuse(record, products), "valid contract recovers after unrelated refusals");
        Check(!scope.CanReuse(record, new HashSet<Product>(new CustomComparer())), "cached type cannot authorize custom comparer");
        Check(scope.CanReuse(record, products), "custom comparer refusal is local to its set");

        bool patched = false;
        using (var hooks = new ObjectIndexScope(Log("scope-hooks"),
            method => method.Name == "Unrelated" || (patched && method.Name == "Contains")))
        {
            Check(hooks.CanReuse(record, products), "unrelated patches allowed");
            patched = true;
            Check(!hooks.CanReuse(record, products), "late Contains patch invalidates eligibility");
            patched = false;
            Check(hooks.CanReuse(record, products), "removed patch restores eligibility");
        }
        foreach (var name in new[] { "GetHashCode", "Equals", "FindItemIndex" })
        {
            using var altered = new ObjectIndexScope(Log("scope-change-" + name), method => method.Name == name);
            Check(!altered.CanReuse(record, products), "reject changed dependency " + name);
        }
        using (var missing = new ObjectIndexScope(Log("scope-missing"), null))
            Check(!missing.CanReuse(record, products), "missing patch provider fails closed");
        using (var unavailable = new ObjectIndexScope(Log("scope-hooks-error"),
            method => throw new InvalidOperationException("fixture")))
            Check(!unavailable.CanReuse(record, products), "unavailable patch metadata fails closed");

        scope.Dispose();
        var disposedGeneration = scope.Generation;
        before = File.ReadAllText(path);
        Generated("AfterDispose", 1, 0, 0);
        Check(scope.Generation == disposedGeneration && !scope.IsCurrentGeneration(disposedGeneration), "disposed observer detached");
        Check(!scope.CanReuse(record, products) && File.ReadAllText(path) == before, "disposed scope stays quiet/refused");

        path = Log("scope-io-failure");
        Directory.CreateDirectory(path);
        using var failed = new ObjectIndexScope(path);
        Check(!failed.CanReuse(typeof(PropertyRecord), products), "IO failure preserves refusal");
        Check(failed.CanReuse(record, products), "IO failure preserves eligibility");
    }

    private static int CountLines(string text, string prefix)
        => text.Split('\n').Count(line => line.StartsWith(prefix, StringComparison.Ordinal));

    private static Assembly Generated(string name, int types, int methods, int fields)
    {
        var assembly = AssemblyBuilder.DefineDynamicAssembly(new AssemblyName(name + "_" + Guid.NewGuid().ToString("N")),
            AssemblyBuilderAccess.Run);
        var module = assembly.DefineDynamicModule(name);
        for (var i = 0; i < types; i++)
        {
            var type = module.DefineType("GeneratedType" + i, TypeAttributes.Public | TypeAttributes.Sealed);
            if (i == 0)
            {
                for (var j = 0; j < fields; j++) type.DefineField("Field" + j, typeof(int), FieldAttributes.Public | FieldAttributes.Static);
                for (var j = 0; j < methods; j++)
                {
                    var method = type.DefineMethod("Method" + j, MethodAttributes.Public | MethodAttributes.Static,
                        typeof(void), Type.EmptyTypes);
                    method.GetILGenerator().Emit(OpCodes.Ret);
                }
            }
            type.CreateTypeInfo();
        }
        return assembly;
    }

    private sealed class BrokenAssembly : Assembly
    {
        public override string FullName => "ScopeUnreadableFixture";
        public override bool IsDynamic => false;
        public override string Location => throw new NotSupportedException("fixture");
        public override AssemblyName GetName(bool copiedName) => new AssemblyName(FullName);
        public override Module ManifestModule => throw new NotSupportedException("fixture");
        public override Module[] GetModules(bool getResourceModules) => throw new NotSupportedException("fixture");
        public override Type[] GetTypes() => throw new ReflectionTypeLoadException(new Type[] { null }, new Exception[] { new TypeLoadException("fixture") });
    }

    private sealed class LongAssembly : Assembly
    {
        public override string FullName => new string('N', 1024);
        public override bool IsDynamic => false;
        public override string Location => "fixture.dll";
        public override Module ManifestModule => typeof(Program).Module;
        public override Module[] GetModules(bool getResourceModules) => new[] { typeof(Program).Module };
    }

    private sealed class IncompleteAssembly : Assembly
    {
        public override string FullName => "ScopePartialTypeFixture";
        public override bool IsDynamic => false;
        public override string Location => "";
        public override Module ManifestModule => typeof(Program).Module;
        public override Module[] GetModules(bool getResourceModules) => new[] { typeof(Program).Module };
        public override Type[] GetTypes() => throw new ReflectionTypeLoadException(
            new[] { memory.GetTypes()[0], null }, new Exception[] { new TypeLoadException("fixture") });
    }
}
