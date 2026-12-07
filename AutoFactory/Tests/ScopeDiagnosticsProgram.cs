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
    private const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic
        | BindingFlags.Instance | BindingFlags.Static;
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

    private static void Main()
    {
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

    private static void ScopeIntegration()
    {
        var path = Log("scope-unknown");
        using var scope = new ObjectIndexScope(path);
        Set(scope, "reviewedModules", new HashSet<Guid>());
        Check(!scope.IsSupported && scope.Reason == "Unreviewed executable module", "unknown module still refused");
        Check(File.Exists(path), "actual guard writes diagnostic");
        var own = typeof(ObjectIndexScope).Assembly;
        var first = AppDomain.CurrentDomain.GetAssemblies().First(a => !ReferenceEquals(a, own));
        Check(File.ReadAllText(path).Contains(first.FullName), "actual first guard refusal attributed");
        // Diagnostic metadata may load dependencies on the first check; settle the
        // finite generation changes before asserting the stable cached path.
        for (var i = 0; i < 20; i++) Check(!scope.IsSupported, "unknown remains refused while settling");
        var before = File.ReadAllText(path);
        for (var i = 0; i < 1000; i++) if (scope.IsSupported) throw new Exception("unknown unexpectedly approved");
        Check(File.ReadAllText(path) == before, "cached scope checks emit no extra work/output");
        var generation = scope.Generation;
        var late = Generated("ScopeLate", 1, 0, 0);
        Check(scope.Generation > generation, "assembly-load generation still advances");
        Check(File.ReadAllText(path) == before, "assembly-load callback does not write");
        Check(!scope.IsSupported, "late unknown code remains refused");

        path = Log("scope-dynamic");
        using var dynamicScope = new ObjectIndexScope(path);
        var reviewed = new HashSet<Guid>();
        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies().Where(a => !a.IsDynamic))
            foreach (var module in assembly.GetModules()) reviewed.Add(module.ModuleVersionId);
        Set(dynamicScope, "reviewedModules", reviewed);
        Check(!dynamicScope.IsSupported && dynamicScope.Reason == "Dynamic assembly", "dynamic assembly still refused");
        Check(File.ReadAllText(path).Contains("Dynamic assembly"), "actual dynamic refusal logged");
        var disposedGeneration = dynamicScope.Generation; dynamicScope.Dispose();
        before = File.ReadAllText(path); Generated("AfterDispose", 1, 0, 0);
        Check(dynamicScope.Generation == disposedGeneration, "dispose unsubscribed assembly-load observer");
        Check(!dynamicScope.IsSupported && File.ReadAllText(path) == before, "disposed scope stays quiet/refused");

        path = Log("scope-io-failure"); Directory.CreateDirectory(path);
        using var failed = new ObjectIndexScope(path); Set(failed, "reviewedModules", new HashSet<Guid>());
        Check(!failed.IsSupported && failed.Reason == "Unreviewed executable module", "IO failure does not change guard refusal");
    }

    private static void Set(object target, string name, object value)
    {
        var field = target.GetType().GetField(name, All);
        if (field == null) throw new Exception("Missing fixture field " + name);
        field.SetValue(target, value);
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
