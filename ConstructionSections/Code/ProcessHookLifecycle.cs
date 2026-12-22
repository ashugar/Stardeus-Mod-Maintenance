using System;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Game.Data;
using HarmonyLib;
using UnityEngine;

namespace Game.Systems.ConstructionSections
{
  // Process services never retain a GameState or a world callback.
  internal static class ProcessHookLifecycle
  {
    internal const string ConsumerId = "ConstructionSections";
    // The framework uses the numeric mod version. The informational version
    // and diagnostics header distinguish release candidates.
    internal const string ConsumerVersion = "1.2.1";
    internal static bool RestartRequired
    {
      get; private set;
    }
    private const int DefaultHookPriority = 400;
    private static bool restartReported;

    internal static bool Ensure(ref object declaration, string group, string owner,
      MethodBase[] originals, MethodInfo[] patches, bool[] prefixes)
    {
      if (RestartRequired)
        return false;
      try
      {
        return RegisterFramework() && EnsureFramework(ref declaration, group, owner, originals, patches,
        prefixes.Select(value => value ? AutoUtilitiesModFramework.FrameworkHookKind.Prefix : AutoUtilitiesModFramework.FrameworkHookKind.Postfix).ToArray(), DefaultHookPriority);
      }
      catch (Exception error)
      {
        Failure("Framework binding", error);
        Stop("framework integration unavailable");
        return false;
      }
    }

    internal static bool Ensure(ref object declaration, string group, string owner,
      MethodBase[] originals, MethodInfo[] patches, AutoUtilitiesModFramework.FrameworkHookKind[] kinds) =>
      Ensure(ref declaration, group, owner, originals, patches, kinds, DefaultHookPriority);

    internal static bool Ensure(ref object declaration, string group, string owner,
      MethodBase[] originals, MethodInfo[] patches, AutoUtilitiesModFramework.FrameworkHookKind[] kinds, int priority)
    {
      if (RestartRequired)
        return false;
      try
      {
        return RegisterFramework() && EnsureFramework(ref declaration, group, owner, originals, patches, kinds, priority);
      }
      catch (Exception error) { Failure("Framework binding", error); Stop("framework integration unavailable"); return false; }
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool RegisterFramework() => AutoUtilitiesModFramework.AutoUtilitiesApi.TryRegisterConsumer(
      ConsumerId, "Construction Sections", ConsumerVersion, "1.5.0");

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool EnsureFramework(ref object declaration, string group, string owner,
      MethodBase[] originals, MethodInfo[] patches, AutoUtilitiesModFramework.FrameworkHookKind[] kinds, int priority)
    {
      if (declaration == null)
      {
        var descriptors = new AutoUtilitiesModFramework.ProcessHookPatch[originals.Length];
        for (var index = 0; index < originals.Length; index++)
          descriptors[index] = new AutoUtilitiesModFramework.ProcessHookPatch(originals[index], patches[index],
            kinds[index],
            priority, null, null);
        declaration = new AutoUtilitiesModFramework.ProcessHookGroup(ConsumerId, group, owner, descriptors);
      }
      var result = AutoUtilitiesModFramework.AutoUtilitiesApi.EnsureProcessHooks(
        (AutoUtilitiesModFramework.ProcessHookGroup)declaration);
      if (!result.Success)
      {
        if (result.Status != AutoUtilitiesModFramework.ProcessHookStatus.RejectedBeforeMutation)
          Stop(group + " " + result.Status);
        else
          SafeWarn("[ConstructionSections] " + group + " refused: " + result.Status);
        return false;
      }
      SafeInfo("[ConstructionSections] " + group + " hooks " + result.Status + "; membership verified.");
      return true;
    }

    private static readonly LaunchLog log = new LaunchLog();
    internal static void StartLog()
    {
      log.Start(() => KL.Utils.Persist.PersistentPath("Mods"), message => UnityEngine.Debug.Log(message));
      Event("Diagnostics", "Status=" + DiagnosticStatus + ", detailed=" + Detailed, false);
    }
    internal static void SafeInfo(string message) => log.Write(message, false);
    internal static void SafeWarn(string message, [CallerMemberName] string area = "General") =>
      log.Event(area, message.Replace("[ConstructionSections] ", ""), true);
    internal static void Event(string area, string message, bool warning) => log.Event(area, message, warning);
    internal static void Failure(string area, Exception error) => log.Failure(area, error);
    internal static void FinishWorld() => log.FinishWorld();
    internal static string DiagnosticStatus => log.Status;
    internal static bool Detailed => log.Detailed;

    private static void Stop(string reason)
    {
      RestartRequired = true;
      if (restartReported)
        return;
      restartReported = true;
      SafeWarn("[ConstructionSections] AUMF-dependent construction sections disarmed. " +
        "Stop testing and restart Stardeus; executable cleanup is unconfirmed. " + reason);
    }

    internal static bool Compatible(MethodBase target, string owner)
    {
      var info = Harmony.GetPatchInfo(target);
      return info == null || info.Owners.All(id => id == owner);
    }
  }

  internal sealed class WorldHookBinding
  {
    private static long nextEpoch;
    private readonly WeakReference<GameState> state;
    internal readonly int GameId;
    internal readonly long Epoch;
    internal bool Active;
    internal WorldHookBinding(GameState value)
    {
      state = new WeakReference<GameState>(value);
      GameId = value.GameId;
      Epoch = ++nextEpoch;
      Active = true;
    }
    internal bool Matches(GameState value) => Active && !ProcessHookLifecycle.RestartRequired &&
      value != null && value.GameId == GameId &&
      state.TryGetTarget(out var own) && ReferenceEquals(own, value);
    internal bool IsEligible => state.TryGetTarget(out var value) && Matches(value);
    internal void Disarm() => Active = false;
  }
}




