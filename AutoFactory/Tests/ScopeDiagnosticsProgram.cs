using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using AutoFactory;

internal static class Program
{
    private const int FileLimit = 1024 * 1024;
    private static int checks;
    private static string root;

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
        ScopeIntegration();
        Console.WriteLine($"PASS {checks} membership guard assertions.");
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
        Check(!File.Exists(path), "eligible checks create no log");
        Generated("ScopeLate", 1, 0, 0);
        Check(scope.Generation > generation && !scope.IsCurrentGeneration(generation), "late load invalidates in-flight work");
        Check(!File.Exists(path), "assembly-load callback does not write");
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
        var before = File.ReadAllText(path);
        Check(before.Contains("membership reuse disabled") && !before.Contains("snapshot"), "only refusal reasons logged");
        var limited = Log("bounded");
        using (var guard = new ObjectIndexScope(limited))
        {
            for (var i = 0; i < 20; i++)
            {
                guard.CanReuse(typeof(PropertyRecord), products);
                guard.CanReuse(typeof(PropertyRecord), products);
                if (i == 0) Check(File.ReadAllLines(limited).Length == 1, "repeat refusal suppressed");
                guard.CanReuse(record, new HashSet<Product>(new CustomComparer()));
            }
            Check(File.ReadAllLines(limited).Length == 8, "bounded refusal output");
        }
        File.WriteAllText(limited, new string('x', FileLimit));
        using (var guard = new ObjectIndexScope(limited))
        {
            Check(!guard.CanReuse(typeof(PropertyRecord), products), "full log preserves refusal");
            Check(new FileInfo(limited).Length == FileLimit, "no oversized log or rotation");
        }
        Generated("AfterDispose", 1, 0, 0);
        Check(scope.Generation == disposedGeneration && !scope.IsCurrentGeneration(disposedGeneration), "disposed guard detached");
        Check(!scope.CanReuse(record, products) && File.ReadAllText(path) == before, "disposed scope stays quiet/refused");

        path = Log("scope-io-failure");
        Directory.CreateDirectory(path);
        using var failed = new ObjectIndexScope(path);
        Check(!failed.CanReuse(typeof(PropertyRecord), products), "IO failure preserves refusal");
        Check(failed.CanReuse(record, products), "IO failure preserves eligibility");
    }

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

}
