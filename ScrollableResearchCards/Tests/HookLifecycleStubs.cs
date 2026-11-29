// Test substitutes for game/framework boundaries. The lifecycle itself is linked
// from production source. These fixtures do not run Unity or Harmony detours.
using System;
using System.Collections.Generic;
using System.Reflection;

namespace Game
{
    public static class A { public static Data.GameState S; }
}

namespace Game.Data
{
    public sealed class GameState
    {
        public bool IsLoaded;
        public Systems.GameSystems Sys = new Systems.GameSystems();
    }
}

namespace Game.Research
{
    public sealed class ResearchProgress { public Data.GameState S; }
}

namespace Game.Utils
{
    public sealed class SelfInitAttribute : Attribute { }
}

namespace Game.Systems
{
    public abstract class GameSystem
    {
        public Data.GameState S;
        public bool IsDeactivated;
        public abstract string Id { get; }
        public abstract bool SkipInSandbox { get; }
        protected abstract void OnInitialize();
        public virtual void OnDeactivate() { }
        public abstract void Unload();
    }

    public sealed class GameSystems
    {
        public Dictionary<string, GameSystem> Known = new Dictionary<string, GameSystem>();
        public static void Register(string id, Func<GameSystem> factory) { }
    }
}

namespace Game.Systems.UIUX
{
    public sealed class WResearchNode
    {
        public Research.ResearchProgress Progress;
        public int OriginalCalls;
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        public void CreateUnlocks() { OriginalCalls++; }
    }
}

namespace Game.Systems.ScrollableResearchCards
{
    public sealed partial class ScrollableResearchCardsSys : GameSystem
    {
        internal static bool RejectCore = false;
        internal static int Validations;
        internal static int PostfixCalls;
        internal void InitializeForTest() => OnInitialize();

        private static MethodInfo ValidateCoreContracts()
        {
            Validations++;
            if (RejectCore) throw new InvalidOperationException("unrecognized Core renderer");
            return typeof(UIUX.WResearchNode).GetMethod("CreateUnlocks");
        }

        private static void AfterCreateUnlocks(UIUX.WResearchNode __instance)
        {
            if (IsCardReady(__instance.Progress)) PostfixCalls++;
        }
    }
}

#if !REAL_HARMONY
namespace HarmonyLib
{
    public static class Priority { public const int Last = 0; }
}
#endif

namespace KL.Utils
{
    public static class D
    {
        public static readonly List<string> Messages = new List<string>();
        public static void Warn(string format, params object[] values) => Messages.Add(string.Format(format, values));
    }
}

namespace AutoUtilitiesModFramework
{
#if !REAL_HARMONY
    public enum FrameworkHookKind { Postfix }
    public enum ProcessHookStatus
    {
        Installed, Retained, RejectedBeforeMutation,
        DriftedRestartRequired, FailedRestartRequiredCleanupUnconfirmed
    }

    public sealed class ProcessHookPatch
    {
        public readonly MethodBase Original;
        public readonly MethodInfo PatchMethod;
        public readonly FrameworkHookKind Kind;
        public readonly int Priority;
        public ProcessHookPatch(MethodBase original, MethodInfo patch, FrameworkHookKind kind, int priority)
        {
            Original = original; PatchMethod = patch; Kind = kind; Priority = priority;
        }
    }

    public sealed class ProcessHookGroup
    {
        public readonly string ConsumerId;
        public readonly string GroupId;
        public readonly string HarmonyOwnerId;
        public readonly ProcessHookPatch[] Patches;
        public ProcessHookGroup(string consumer, string group, string owner, ProcessHookPatch[] patches)
        {
            ConsumerId = consumer; GroupId = group; HarmonyOwnerId = owner; Patches = patches;
        }
    }

    public sealed class ProcessHookResult
    {
        public ProcessHookStatus Status;
        public bool Success => Status == ProcessHookStatus.Installed || Status == ProcessHookStatus.Retained;
        public bool RestartRequired => Status == ProcessHookStatus.DriftedRestartRequired ||
            Status == ProcessHookStatus.FailedRestartRequiredCleanupUnconfirmed;
        public string Message => "fixture result";
    }
#endif

    public static class AutoUtilitiesApi
    {
#if REAL_HARMONY
        private static readonly ProcessHookRegistry Registry = new ProcessHookRegistry(new HarmonyProcessHookBackend());
#endif
        public static bool Registered = true;
        public static bool FeatureAvailable = true;
        public static int Handshakes;
        public static int Ensures;
        public static int Installations;
        public static ProcessHookStatus Next = ProcessHookStatus.Installed;
        public static ProcessHookGroup LastGroup;
        public static string[] Handshake;
        public static Action DuringEnsure;

        public static bool TryRegisterConsumer(string consumer, string name, string version, string tested)
        {
            Handshakes++;
            Handshake = new[] { consumer, name, version, tested };
            return Registered;
        }

        public static bool IsFeatureAvailable(string consumer, string version) => FeatureAvailable;

        public static ProcessHookResult EnsureProcessHooks(ProcessHookGroup group)
        {
            Ensures++;
            LastGroup = group;
            DuringEnsure?.Invoke();
#if REAL_HARMONY
            var result = Registry.Ensure(group);
            if (result.Status == ProcessHookStatus.Installed) Installations++;
            return result;
#else
            if (Next == ProcessHookStatus.Installed) Installations++;
            return new ProcessHookResult { Status = Next };
#endif
        }
    }
}
