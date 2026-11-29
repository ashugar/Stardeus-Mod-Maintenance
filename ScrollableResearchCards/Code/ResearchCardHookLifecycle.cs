using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using AutoUtilitiesModFramework;
using Game.Data;
using Game.Research;
using Game.Utils;
using Game.Systems.UIUX;
using HarmonyLib;
using KL.Utils;

namespace Game.Systems.ScrollableResearchCards
{
    public sealed partial class ScrollableResearchCardsSys
    {
        private const string SystemId = "ScrollableResearchCardsSys";
        private const string ConsumerId = "ScrollableResearchCards";
        private const string TestedFrameworkVersion = "1.5.0";
        private const string HarmonyId = "jleas.stardeus.scrollableresearchcards";
        private static readonly HashSet<string> Reported = new HashSet<string>();
        private static bool restartRequired;
        private bool hooksReady;

        public override string Id => SystemId;
        public override bool SkipInSandbox => false;

        [SelfInit]
        private static void Register() => GameSystems.Register(SystemId, () => new ScrollableResearchCardsSys());

        protected override void OnInitialize()
        {
            hooksReady = false;
            try
            {
                if (S == null || !ReferenceEquals(S, A.S) || IsDeactivated || restartRequired)
                    return;

                string version = typeof(ScrollableResearchCardsSys).Assembly.GetName().Version.ToString(3);
                if (!AutoUtilitiesApi.TryRegisterConsumer(ConsumerId, "Scrollable Research Cards",
                    version, TestedFrameworkVersion) ||
                    !AutoUtilitiesApi.IsFeatureAvailable(ConsumerId, TestedFrameworkVersion))
                {
                    ReportOnce("AUMF compatibility", "Requires Auto Utilities Mod Framework 1.5.0. Scrolling is inactive.");
                    return;
                }

                var original = ValidateCoreContracts();
                hooksReady = EnsureResearchHook(original);
            }
            catch (Exception error)
            {
                ReportOnce("initialization", error.GetBaseException().Message);
            }
        }

        // Keep the stable registration handshake reachable on older frameworks.
        // The new hook API is reached only after its feature-level check succeeds.
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static bool EnsureResearchHook(MethodInfo original)
        {
            var postfix = typeof(ScrollableResearchCardsSys).GetMethod(nameof(AfterCreateUnlocks),
                BindingFlags.NonPublic | BindingFlags.Static, null, new[] { typeof(WResearchNode) }, null);
            if (postfix == null || postfix.ReturnType != typeof(void))
                throw new MissingMethodException("The research-card postfix signature is unavailable.");

            var group = new ProcessHookGroup(ConsumerId, "ResearchCards", HarmonyId,
                new[] { new ProcessHookPatch(original, postfix, FrameworkHookKind.Postfix, Priority.Last) });
            var result = AutoUtilitiesApi.EnsureProcessHooks(group);
            if (!result.Success)
            {
                restartRequired = result.RestartRequired;
                ReportOnce("AUMF hooks", result.Status + ": " + result.Message +
                    (result.RestartRequired ? " Restart Stardeus before testing research cards." : " Scrolling is inactive."));
            }
            return result.Success;
        }

        internal static bool IsCardReady(ResearchProgress progress)
        {
            var world = progress?.S;
            if (restartRequired || world == null || !ReferenceEquals(world, A.S) || !world.IsLoaded || world.Sys == null ||
                !world.Sys.Known.TryGetValue(SystemId, out var system) ||
                !(system is ScrollableResearchCardsSys owner))
                return false;

            return owner.hooksReady && !owner.IsDeactivated && ReferenceEquals(owner.S, world);
        }

        public override void OnDeactivate() => hooksReady = false;

        public override void Unload() => hooksReady = false;

        internal static bool FirstWarning(string category, string reason) =>
            Reported.Add(category + ": " + reason);

        private static void ReportOnce(string category, string reason)
        {
            if (FirstWarning(category, reason))
                D.Warn("Scrollable Research Cards ({0}): {1}", category, reason);
        }

        private static void WarnOnce(string category, string reason) =>
            ReportOnce(category, "Kept Core's unlock display. " + reason);
    }
}
