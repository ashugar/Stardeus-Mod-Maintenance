using System;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Game.Data;
using HarmonyLib;
using UnityEngine;

namespace Game.Systems.StarWarsOverhaul
{
  // Process services never retain a GameState or a world callback.
  internal static class ProcessHookLifecycle
  {
    internal const string ConsumerId = "StarWarsOverhaul";
    internal const string ConsumerVersion = "0.6.10";
    internal static bool RestartRequired { get; private set; }
    private static bool restartReported;

    internal static bool Ensure(ref object declaration, string group, string owner,
      MethodBase[] originals, MethodInfo[] patches, bool[] prefixes)
    {
      if (RestartRequired) return false;
      try { return RegisterFramework() && EnsureFramework(ref declaration, group, owner, originals, patches,
        prefixes.Select(value => value ? AutoUtilitiesModFramework.FrameworkHookKind.Prefix : AutoUtilitiesModFramework.FrameworkHookKind.Postfix).ToArray(), 400); }
      catch (Exception error)
      {
        Stop("framework integration unavailable: " + error.GetBaseException().Message);
        return false;
      }
    }

    internal static bool Ensure(ref object declaration, string group, string owner,
      MethodBase[] originals, MethodInfo[] patches, AutoUtilitiesModFramework.FrameworkHookKind[] kinds) =>
      Ensure(ref declaration, group, owner, originals, patches, kinds, 400);

    internal static bool Ensure(ref object declaration, string group, string owner,
      MethodBase[] originals, MethodInfo[] patches, AutoUtilitiesModFramework.FrameworkHookKind[] kinds, int priority)
    {
      if (RestartRequired) return false;
      try { return RegisterFramework() && EnsureFramework(ref declaration, group, owner, originals, patches, kinds, priority); }
      catch (Exception error) { Stop("framework integration unavailable: " + error.GetBaseException().Message); return false; }
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool RegisterFramework() => AutoUtilitiesModFramework.AutoUtilitiesApi.TryRegisterConsumer(
      ConsumerId, "Star Wars Overhaul", ConsumerVersion, "1.5.0");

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
          Stop(result.Status + ": " + result.Message);
        else SafeWarn("[StarWarsOverhaul] " + group + " refused: " + result.Message);
        return false;
      }
      SafeInfo("[StarWarsOverhaul] " + group + " hooks " + result.Status + "; membership verified.");
      return true;
    }

    internal static void SafeInfo(string message) { try { UnityEngine.Debug.Log(message); } catch { } }
    internal static void SafeWarn(string message) { try { UnityEngine.Debug.LogWarning(message); } catch { } }

    private static void Stop(string reason)
    {
      RestartRequired = true;
      if (restartReported) return;
      restartReported = true;
      SafeWarn("[StarWarsOverhaul] AUMF-dependent build sections, headwear fitting, IG weapon behavior and Droideka cannon disarmed. " +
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


