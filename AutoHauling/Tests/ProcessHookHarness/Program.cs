// Runs production AH installation/transpiler code and production AUMF hook
// models/registry/backend source. Only the backend and public API/registration
// boundary are controlled. No Harmony detour or native game tick is executed.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using AutoUtilitiesModFramework;
using Game.Systems.AutoHauling;
using Game.Systems.Nanobots;
using HarmonyLib;

internal static class Program {
    private static int Main(string[] args) {
        if (args.Length != 2) {
            Console.Error.WriteLine("Usage: ProcessHookHarness <case> <installed Managed directory>");
            return 2;
        }
        string managed = Path.GetFullPath(args[1]);
        string[] supplements = (Environment.GetEnvironmentVariable("AH_REFERENCE_SUPPLEMENT") ?? "")
            .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries);
        if (supplements.Any(p => !Path.IsPathFullyQualified(p))) {
            Console.Error.WriteLine("AH_REFERENCE_SUPPLEMENT directories must be absolute matching-target references.");
            return 2;
        }
        AssemblyLoadContext.Default.Resolving += (_, name) => {
            foreach (string directory in new[] { managed }.Concat(supplements)) {
                string candidate = Path.Combine(directory, name.Name + ".dll");
                if (File.Exists(candidate)) return AssemblyLoadContext.Default.LoadFromAssemblyPath(candidate);
            }
            return null;
        };
        try { return Cases.Run(args[0]); }
        catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
    }
}

internal static class Cases {
    private static int checks;
    private const BindingFlags PrivateStatic = BindingFlags.Static | BindingFlags.NonPublic;
    private static void Check(bool condition, string message) {
        checks++;
        if (!condition) throw new InvalidOperationException(message);
    }
    private static FakeBackend Backend => AutoUtilitiesApi.Backend;
    private static bool Available => HiveRefillRankingPatch.IsAvailable;
    private static bool Install() => HiveRefillRankingPatch.Install();
    private static void NoExtraMutations(int patches, int removals) =>
        Check(Backend.PatchCalls == patches && Backend.UnpatchCalls == removals,
            "Repeated/refused setup mutated hooks.");

    [MethodImpl(MethodImplOptions.NoInlining)]
    internal static int Run(string name) {
        switch (name) {
            case "installed-retained": {
                Check(Install() && Available, "First actual installation/rewrite was not ready.");
                Check(AutoUtilitiesApi.LastResult.Status == ProcessHookStatus.Installed,
                    "First registry result was not Installed.");
                ProcessHookGroup first = AutoUtilitiesApi.LastGroup;
                Check(first.ConsumerId == "AutoHauling" && first.GroupId == "HiveRefillRanking"
                    && first.HarmonyOwnerId == "AutoHauling.HiveRefillRanking", "Group identity changed.");
                ProcessHookPatch declaration = first.Patches.Single();
                Check(declaration.Kind == FrameworkHookKind.Transpiler && declaration.Priority == 0
                    && declaration.Before.Count == 0 && declaration.After.Count == 0,
                    "Ranking priority/kind/order changed.");
                MethodInfo original = (MethodInfo)declaration.Original;
                Check(original.DeclaringType == typeof(NanobotSys) && !original.IsStatic
                    && original.Name == "OnTick" && original.ReturnType == typeof(void)
                    && original.GetParameters().Select(p => p.ParameterType).SequenceEqual(new[] { typeof(long) }),
                    "Descriptor does not name the exact native overload.");
                Check(declaration.PatchMethod.Name == "Transpiler"
                    && declaration.PatchMethod.IsStatic, "Wrong patch method.");
                for (int i = 0; i < 12; i++) {
                    Check(Install() && Available, "Retained verification reset the successful rewrite.");
                    Check(AutoUtilitiesApi.LastResult.Status == ProcessHookStatus.Retained
                        && ReferenceEquals(first, AutoUtilitiesApi.LastGroup), "Descriptor was replaced or not retained.");
                }
                NoExtraMutations(1, 0);
                Check(Backend.Rows[original].Count == 1, "Repeated setup duplicated metadata.");
                Check(KL.Utils.D.Messages.Any(x => x.Contains("Installed"))
                    && KL.Utils.D.Messages.Any(x => x.Contains("Retained")), "Setup confirmations were not emitted.");
                break;
            }
            case "shape-refusal": {
                Backend.UnmatchedShape = true;
                Check(Install(), "Metadata installation should be separate from rewrite compatibility.");
                Check(!Available && !HiveRefillRankingPatch.RestartRequired,
                    "An unmatched shape armed ranking or required a mutation-failure restart.");
                Check(HiveRefillRankingPatch.StatusText.Contains("did not match"), "Shape refusal lacks a reason.");
                Check(Install() && !Available, "Retained metadata should preserve the mismatch refusal.");
                NoExtraMutations(1, 0);
                break;
            }
            case "feature-rejection": {
                AutoUtilitiesApi.RegisteredForFeature = false;
                Check(!Install() && !Available && !HiveRefillRankingPatch.RestartRequired,
                    "Feature rejection armed ranking or invented a mutation failure.");
                Check(AutoUtilitiesApi.LastResult.Status == ProcessHookStatus.RejectedBeforeMutation,
                    "Feature gate did not reject before mutation.");
                NoExtraMutations(0, 0);
                break;
            }
            case "preexisting-collision": {
                AutoUtilitiesApi.BeforeEnsure = group => {
                    ProcessHookPatch own = group.Patches.Single();
                    Backend.Seed(own.Original, own.PatchMethod, "foreign.owner", FrameworkHookKind.Postfix, 400);
                };
                Check(!Install() && !Available, "A preexisting foreign copy was adopted.");
                Check(AutoUtilitiesApi.LastResult.Status == ProcessHookStatus.RejectedBeforeMutation,
                    "Collision was not rejected before mutation.");
                NoExtraMutations(0, 0);
                Check(Backend.Rows.Values.Single().Single().OwnerId == "foreign.owner", "Foreign metadata was removed.");
                break;
            }
            case "drift": {
                Check(Install() && Available, "Drift test initial setup failed.");
                Backend.Rows[AutoUtilitiesApi.LastGroup.Patches.Single().Original].Clear();
                Check(!Install() && !Available && HiveRefillRankingPatch.RestartRequired,
                    "Drift did not disarm the process gate.");
                Check(RewriteApplied(), "Drift fixture must retain old successful rewrite state.");
                Check(AutoUtilitiesApi.LastResult.Status == ProcessHookStatus.DriftedRestartRequired,
                    "Wrong drift result.");
                int calls = AutoUtilitiesApi.EnsureCalls;
                Check(!Install() && !Available && AutoUtilitiesApi.EnsureCalls == calls,
                    "Sticky restart attempted a setup retry.");
                NoExtraMutations(1, 0);
                break;
            }
            case "unpublished-failure": {
                Backend.ThrowBeforePublication = true;
                FailedInstall(expectedRemovals: 0);
                Check(Backend.ExecutableMutationWindowEntered && Backend.Rows.Values.All(x => x.Count == 0),
                    "Unpublished-failure window was not modeled.");
                break;
            }
            case "published-failure": {
                Backend.ThrowAfterPublication = true;
                FailedInstall(expectedRemovals: 1);
                Check(Backend.Rows.Values.All(x => x.Count == 0), "Exact cleanup did not remove own published row.");
                break;
            }
            case "cleanup-failure": {
                Backend.ThrowAfterPublication = true;
                Backend.ThrowDuringCleanup = true;
                FailedInstall(expectedRemovals: 1);
                Check(Backend.Rows.Values.Single().Count == 1, "Cleanup-failure row unexpectedly vanished.");
                break;
            }
            case "verification-failure": {
                Backend.AfterPatch = groupPatch => Backend.Seed(groupPatch.Original,
                    typeof(Cases).GetMethod(nameof(ForeignPostfix), PrivateStatic), "foreign.owner",
                    FrameworkHookKind.Postfix, 0);
                FailedInstall(expectedRemovals: 1);
                Check(Backend.Rows.Values.Single().Single().OwnerId == "foreign.owner",
                    "Verification cleanup removed a foreign declaration.");
                break;
            }
            case "foreign-rebuild-refusal": {
                Check(Install() && Available, "Foreign-rebuild test initial setup failed.");
                ProcessHookPatch own = AutoUtilitiesApi.LastGroup.Patches.Single();
                Backend.Seed(own.Original, typeof(Cases).GetMethod(nameof(ForeignPostfix), PrivateStatic),
                    "foreign.owner", FrameworkHookKind.Postfix, 0);
                Backend.Rewrite(own, unmatched: true);
                Check(!RewriteApplied() && !Available, "Foreign unmatched rewrite remained armed.");
                Check(Install() && !Available
                    && AutoUtilitiesApi.LastResult.Status == ProcessHookStatus.Retained,
                    "Retained membership incorrectly certified the incompatible rewrite.");
                NoExtraMutations(1, 0);
                break;
            }
            case "unexpected-setup-exception": {
                AutoUtilitiesApi.ThrowOnEnsure = true;
                Check(!Install() && !Available && HiveRefillRankingPatch.RestartRequired,
                    "Unexpected setup exception did not conservatively disarm ranking.");
                int calls = AutoUtilitiesApi.EnsureCalls;
                Check(!Install() && AutoUtilitiesApi.EnsureCalls == calls, "Unexpected failure was automatically retried.");
                NoExtraMutations(0, 0);
                break;
            }
            case "logging-failure": {
                KL.Utils.D.ThrowOnWarn = true;
                Check(Install() && Available, "Logging exception changed installed readiness.");
                Check(Install() && Available && !HiveRefillRankingPatch.RestartRequired,
                    "Logging exception changed retained readiness or triggered restart.");
                NoExtraMutations(1, 0);
                break;
            }
            case "no-world": {
                Check(Install() && Available, "No-world test initial setup failed.");
                MethodInfo enabled = typeof(HiveRefillRankingPatch).GetMethod("IsEnabled", PrivateStatic);
                Check(!(bool)enabled.Invoke(null, new object[] { null }), "Null native system armed ranking.");
                object system = RuntimeHelpers.GetUninitializedObject(typeof(NanobotSys));
                Check(!(bool)enabled.Invoke(null, new[] { system }), "Native system without state armed ranking.");
                break;
            }
            default: throw new ArgumentException("Unknown case: " + name);
        }
        Console.WriteLine("PASS " + name + ": " + checks + " checks; fake backend, no game detours/ticks.");
        return 0;
    }

    private static void ForeignPostfix() { }
    private static bool RewriteApplied() => (bool)typeof(HiveRefillRankingPatch)
        .GetField("rankingSitesApplied", PrivateStatic).GetValue(null);
    private static void FailedInstall(int expectedRemovals) {
        Check(!Install() && !Available && HiveRefillRankingPatch.RestartRequired,
            "Failed mutation did not disarm ranking and require restart.");
        Check(AutoUtilitiesApi.LastResult.Status == ProcessHookStatus.FailedRestartRequiredCleanupUnconfirmed
            && AutoUtilitiesApi.LastResult.CleanupUnconfirmed, "Failed mutation claimed confirmed restoration.");
        Check(HiveRefillRankingPatch.StatusText.Contains("Restart"), "Restart requirement is not visible.");
        int calls = AutoUtilitiesApi.EnsureCalls;
        Check(!Install() && AutoUtilitiesApi.EnsureCalls == calls, "Failed mutation retried setup.");
        NoExtraMutations(1, expectedRemovals);
    }
}

internal sealed class FakeBackend : IProcessHookBackend {
    internal readonly Dictionary<MethodBase, List<ProcessHookMembership>> Rows = new();
    internal int PatchCalls, UnpatchCalls, NextIndex;
    internal bool UnmatchedShape, ThrowBeforePublication, ThrowAfterPublication, ThrowDuringCleanup;
    internal bool ExecutableMutationWindowEntered;
    internal Action<ProcessHookPatch> AfterPatch;
    internal void Seed(MethodBase original, MethodInfo patch, string owner,
            FrameworkHookKind kind, int priority, IEnumerable<string> before = null,
            IEnumerable<string> after = null) {
        if (!Rows.TryGetValue(original, out var list)) Rows.Add(original, list = new());
        list.Add(new ProcessHookMembership(patch, kind, owner, priority,
            before ?? Array.Empty<string>(), after ?? Array.Empty<string>(), NextIndex++));
    }
    public IReadOnlyList<ProcessHookMembership> Read(MethodBase original) {
        if (!Rows.TryGetValue(original, out var list)) Rows.Add(original, list = new());
        return list.ToArray();
    }
    public void Patch(string ownerId, MethodBase original, IReadOnlyList<ProcessHookPatch> patches) {
        PatchCalls++;
        ExecutableMutationWindowEntered = true; // Fault-window model, no executable patch occurs.
        foreach (ProcessHookPatch patch in patches) Rewrite(patch, UnmatchedShape);
        if (ThrowBeforePublication) throw new InvalidOperationException("Injected unpublished mutation failure.");
        foreach (ProcessHookPatch patch in patches) {
            Seed(original, patch.PatchMethod, ownerId, patch.Kind, patch.Priority, patch.Before, patch.After);
            AfterPatch?.Invoke(patch);
        }
        if (ThrowAfterPublication) throw new InvalidOperationException("Injected published mutation failure.");
    }
    internal void Rewrite(ProcessHookPatch patch, bool unmatched) {
        ILGenerator il = new DynamicMethod("ReadActualNativeHiveSelector", typeof(void), Type.EmptyTypes).GetILGenerator();
        List<CodeInstruction> instructions;
        if (unmatched) instructions = new List<CodeInstruction> { new CodeInstruction(OpCodes.Ret) };
        else {
            Type copier = typeof(PatchProcessor).Assembly.GetType("HarmonyLib.MethodCopier", true);
            ConstructorInfo ctor = copier.GetConstructor(BindingFlags.NonPublic | BindingFlags.Instance,
                null, new[] { typeof(MethodBase), typeof(ILGenerator), typeof(LocalBuilder[]) }, null);
            object reader = ctor.Invoke(new object[] { patch.Original, il, null });
            MethodInfo finalize = copier.GetMethod("Finalize",
                BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly);
            instructions = (List<CodeInstruction>)finalize.Invoke(reader, new object[] { null, null, false });
        }
        // Execute the actual source-linked transpiler over real original IL,
        // not Harmony's Mono detour machinery or the native tick method.
        _ = ((IEnumerable<CodeInstruction>)patch.PatchMethod.Invoke(null,
            new object[] { instructions, il })).ToList();
    }
    public void Unpatch(MethodBase original, MethodInfo patchMethod) {
        UnpatchCalls++;
        if (ThrowDuringCleanup) throw new InvalidOperationException("Injected cleanup failure.");
        Rows[original].RemoveAll(row => row.PatchMethod.Equals(patchMethod));
    }
}

namespace AutoUtilitiesModFramework {
    // Registration/UI are not under test here. The actual production registry
    // remains responsible for collision, retained membership and failure state.
    public static class AutoUtilitiesApi {
        internal static readonly FakeBackend Backend = new();
        internal static readonly ProcessHookRegistry Registry = new(Backend);
        internal static ProcessHookGroup LastGroup;
        internal static ProcessHookResult LastResult;
        internal static int EnsureCalls;
        internal static bool RegisteredForFeature = true, ThrowOnEnsure;
        internal static Action<ProcessHookGroup> BeforeEnsure;
        public static ProcessHookResult EnsureProcessHooks(ProcessHookGroup group) {
            EnsureCalls++;
            LastGroup = group;
            BeforeEnsure?.Invoke(group);
            BeforeEnsure = null;
            if (ThrowOnEnsure) throw new InvalidOperationException("Injected API boundary failure.");
            LastResult = RegisteredForFeature ? Registry.Ensure(group)
                : new ProcessHookResult(ProcessHookStatus.RejectedBeforeMutation, "Register and declare AUMF1.5.0 first.");
            return LastResult;
        }
    }
}

namespace Game.Systems.AutoHauling {
    // Built-DLL saved preferences and field-based world gates are checked by
    // CompatibilityHarness. Neither fixture runs complete world initialization.
    // This fixture never arms this stub.
    internal sealed class AutoHaulingSys : GameSystem {
        internal const string ConsumerId = "AutoHauling", SysId = "AutoHaulingSys";
        public override string Id => SysId;
        protected override void OnInitialize() { }
        public override void Unload() { }
        internal bool UsesHiveRefillRanking(Game.Data.GameState state) => false;
    }
}

namespace KL.Utils {
    // Native Unity logging is not invoked in a desktop CLR fixture.
    internal static class D {
        internal static readonly List<string> Messages = new();
        internal static bool ThrowOnWarn;
        public static void Warn(string text) {
            if (ThrowOnWarn) throw new InvalidOperationException("Injected logging failure.");
            Messages.Add(text);
        }
    }
}
