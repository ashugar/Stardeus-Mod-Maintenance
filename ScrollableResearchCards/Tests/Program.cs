using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;

internal static class Program
{
    private static void Main(string[] args)
    {
        string managed = args[0];
        AppDomain.CurrentDomain.AssemblyResolve += (sender, request) =>
        {
            string name = new AssemblyName(request.Name).Name + ".dll";
            foreach (string root in args.Length > 2 ? new[] { managed, args[2] } : new[] { managed })
            {
                string candidate = Path.Combine(root, name);
                if (File.Exists(candidate))
                    return name == "AutoUtilitiesModFramework.dll"
                        ? Assembly.Load(File.ReadAllBytes(candidate))
                        : Assembly.LoadFrom(candidate);
            }
            return null;
        };
        Run(args[1], args.Length > 3 ? args[3] : null);
    }

    private static void Run(string file, string expectedTarget)
    {
        const BindingFlags internalStatic = BindingFlags.Static | BindingFlags.NonPublic;
        const string modNamespace = "Game.Systems.ScrollableResearchCards.";
        var mod = Assembly.LoadFrom(file);
        if (expectedTarget != null)
        {
            var target = mod.GetCustomAttributesData().Single(a =>
                a.AttributeType.FullName == "System.Reflection.AssemblyMetadataAttribute" &&
                Equals(a.ConstructorArguments[0].Value, "StardeusTargetVersion"));
            Check(Equals(target.ConstructorArguments[1].Value, expectedTarget), "packaged DLL carries the expected build-target metadata");
        }
        var guard = mod.GetType(modNamespace + "LegacyUnlocks", true);
        var create = (MethodInfo)guard.GetMethod("RequireLegacyMethod", internalStatic).Invoke(null, null);
        Check(create.Name == "CreateUnlocks", "installed Core's legacy renderer was recognized");

        var original = PatchProcessor.GetOriginalInstructions(create);
        var getUnlocks = original.Select(i => i.operand).OfType<MethodInfo>()
            .Single(m => m.Name == "GetUnlockableIconsFor");
        var matches = guard.GetMethod("MatchesLegacyOverflow", internalStatic);
        bool Recognizes(List<CodeInstruction> code) => (bool)matches.Invoke(null, new object[] { code, getUnlocks });
        List<CodeInstruction> Clone() => original.Select(i => new CodeInstruction(i)).ToList();

        Check(Recognizes(original), "actual IL matches");
        var changed = Clone();
        changed.First(i => i.LoadsConstant(12)).operand = (sbyte)13;
        Check(!Recognizes(changed), "unknown threshold falls back");

        changed = Clone();
        changed.First(i => Equals(i.operand, "+{0}")).operand = "{0}";
        Check(!Recognizes(changed), "unknown tile falls back");

        changed = Clone();
        changed.First(i => i.opcode == OpCodes.Leave).opcode = OpCodes.Br;
        Check(!Recognizes(changed), "unknown loop exit falls back");

        var scrolling = guard.GetMethod("ReferencesScrolling", internalStatic);
        var scrollRect = Assembly.Load("UnityEngine.UI").GetType("UnityEngine.UI.ScrollRect", true);
        Check((bool)scrolling.Invoke(null, new object[] { new CodeInstruction(OpCodes.Ldtoken, scrollRect) }),
            "native scroll evidence is detected separately");
        Check(!(bool)scrolling.Invoke(null, new object[] { new CodeInstruction(OpCodes.Ldtoken, typeof(string)) }),
            "unrelated evidence is ignored");

        var system = mod.GetType(modNamespace + "ScrollableResearchCardsSys", true);
        var validate = system.GetMethod("ValidateCoreContracts", internalStatic);
        Check(Equals(validate.Invoke(null, null), create), "current Core signatures and fields validate");
        var ready = system.GetMethod("IsCardReady", internalStatic);
        var postfix = system.GetMethod("AfterCreateUnlocks", internalStatic);
        Check(PatchProcessor.GetOriginalInstructions(postfix).Any(i => i.Calls(ready)),
            "compiled rendering path checks actual card readiness");
        var paneType = mod.GetType(modNamespace + "ResearchUnlockPane", true);
        var canScroll = paneType.GetProperty("CanScroll", BindingFlags.Instance | BindingFlags.NonPublic).GetGetMethod(true);
        Check(PatchProcessor.GetOriginalInstructions(canScroll).Any(i => i.Calls(ready)),
            "compiled scrolling path checks the same card readiness");
        var initialize = system.GetMethod("OnInitialize", BindingFlags.Instance | BindingFlags.NonPublic);
        var registration = PatchProcessor.GetOriginalInstructions(initialize).Select(i => i.operand).OfType<MethodInfo>()
            .Single(m => m.Name == "TryRegisterConsumer");
        Check(registration.GetParameters().Select(p => p.ParameterType).SequenceEqual(Enumerable.Repeat(typeof(string), 4)),
            "compiled handshake uses the installed four-string API");
        Check(mod.GetReferencedAssemblies().Any(a => a.Name == "AutoUtilitiesModFramework"),
            "compiled mod references external AUMF");
        Check(system.GetMethods(BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static |
            BindingFlags.Instance | BindingFlags.DeclaredOnly).Where(m => !m.ContainsGenericParameters && m.GetMethodBody() != null)
            .SelectMany(m => PatchProcessor.GetOriginalInstructions(m))
            .Select(i => i.operand).OfType<MethodInfo>()
            .All(m => m.DeclaringType != typeof(Harmony) ||
                !(m.Name.StartsWith("Unpatch") || m.Name == "Patch" || m.Name == "PatchAll")),
            "consumer never directly installs or removes retained hooks");
        var firstWarning = system.GetMethod("FirstWarning", internalStatic);
        foreach (string reason in new[] { "Core research card code already references unlock scrolling",
            "Core unlock code is unrecognized" })
        {
            object[] warning = { "Core compatibility", reason };
            Check((bool)firstWarning.Invoke(null, warning), "first diagnostic is reported for " + reason);
            Check(!(bool)firstWarning.Invoke(null, warning), "repeated diagnostic is suppressed for " + reason);
        }

        var pane = mod.GetType(modNamespace + "ResearchUnlockPane", true);
        int columns = (int)pane.GetField("Columns", internalStatic).GetRawConstantValue();
        int capacity = (int)pane.GetField("Capacity", internalStatic).GetRawConstantValue();
        var lastRow = pane.GetMethod("LastRow", internalStatic);
        foreach (var sample in new[] { (1, 0), (12, 0), (13, 1), (16, 1), (17, 2), (91, 20) })
        {
            int row = (int)lastRow.Invoke(null, new object[] { sample.Item1 });
            Check(row == sample.Item2, sample.Item1 + " unlocks have expected last row offset");
            Check(row * columns <= sample.Item1 - 1 && row * columns + capacity >= sample.Item1,
                sample.Item1 + " unlocks can reach the last icon");
        }
    }

    private static void Check(bool result, string test)
    {
        if (!result) throw new Exception("FAIL " + test);
        Console.WriteLine("PASS " + test);
    }
}

