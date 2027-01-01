using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using Game.Data;
using HarmonyLib;

// Runs Core's copied path-selection body in an isolated desktop process. Only
// the load-order field access is substituted, to avoid Unity's Consts initializer.
// This is path/packaging validation, not a game-session loader or UI test.
internal static class LoaderSelectionProgram
{
    private static string[] order;
    private static FieldInfo orderField;
    private static int replacements;
    private static int checks;

    private static void Main(string[] args)
    {
        string managed = args[0];
        AppDomain.CurrentDomain.AssemblyResolve += (sender, request) =>
        {
            string file = Path.Combine(managed, new AssemblyName(request.Name).Name + ".dll");
            return File.Exists(file) ? Assembly.LoadFrom(file) : null;
        };
        Run(Path.GetFullPath(args[1]), args[2], Path.GetFullPath(args[3]));
    }

    private static void Run(string package, string target, string fixture)
    {
        Check(target == "0.15" || target == "1.0", "supported fixture target");
        var original = typeof(ModInfo).GetMethod("ModFilePath", new[] {
            typeof(string), typeof(string), typeof(bool), typeof(bool) });
        Check(original != null && original.DeclaringType == typeof(ModInfo) && original.ReturnType == typeof(string),
            "exact native selector signature");
        var body = PatchProcessor.GetOriginalInstructions(original);
        orderField = body.Select(i => i.operand).OfType<FieldInfo>().Single(f =>
            f.Name == "ModDirLoadOrder" && f.DeclaringType.FullName == "Game.Constants.Consts" &&
            f.IsStatic && f.FieldType == typeof(string[]));
        Check(body.Count(i => i.opcode == OpCodes.Ldsfld && Equals(i.operand, orderField)) == 1,
            "one native load-order access");
        Check(body.Count(i => i.Calls(typeof(File).GetMethod("Exists", new[] { typeof(string) }))) == 1 &&
            body.Count(i => i.Calls(typeof(Directory).GetMethod("Exists", new[] { typeof(string) }))) == 1,
            "native selector checks file and directory existence");
        order = ReadNativeOrder(orderField);
        string[] expected = target == "1.0"
            ? new[] { "CommonPre", "1.0", "0.15", "0.14", "0.13", "0.12", "0.11", "CommonPost", "" }
            : new[] { "CommonPre", "0.15", "0.14", "0.13", "0.12", "0.11", "CommonPost", "" };
        Check(order.SequenceEqual(expected), "exact native version-folder precedence");
        var standin = typeof(LoaderSelectionProgram).GetMethod(nameof(NativePath), BindingFlags.NonPublic | BindingFlags.Static);
        new Harmony("ScrollableResearchCards.LoaderSelectionFixture").CreateReversePatcher(original,
            new HarmonyMethod(standin)).Patch(HarmonyReversePatchType.Original);
        Check(replacements == 1, "copied native body substitutes only its load-order field access");

        const string dll = "ScrollableResearchCards.dll";
        string manifest = File.ReadAllText(Path.Combine(package, "ModInfo.json"));
        var dllFiles = Regex.Match(manifest, "\"DLLFiles\"\\s*:\\s*\\[\\s*\"([^\"]+)\"\\s*\\]");
        Check(dllFiles.Success && dllFiles.Groups[1].Value == dll, "manifest retains one bare DLLFiles name");
        var mod = new ModInfo { FullPath = package };
        string selected = NativePath(mod, "Libraries", dll, false, true);
        Check(SamePath(selected, Path.Combine(package, target, "Libraries", dll)), "native file lookup selects intended target DLL");
        Check(SamePath(NativePath(mod, "Libraries", "", true, true), Path.Combine(package, target, "Libraries")),
            "native directory lookup selects the complete target Libraries folder");
        Check(!File.Exists(Path.Combine(package, "Libraries", dll)), "package has no stale root DLL");
        foreach (string branch in new[] { "0.15", "1.0" })
            Check(Directory.GetFiles(Path.Combine(package, branch, "Libraries"), "*.dll")
                .Select(Path.GetFileName).SequenceEqual(new[] { dll }), "complete own-DLL-only Libraries folder for " + branch);
        Check(SamePath(NativePath(mod, "ModCover.jpg", "", false, true), Path.Combine(package, "ModCover.jpg")),
            "cover stays shared at root");
        Check(SamePath(NativePath(mod, "SteamWorkshopItemId", "", false, false), Path.Combine(package, "SteamWorkshopItemId")) &&
            File.ReadAllText(Path.Combine(package, "SteamWorkshopItemId")).Trim() == "3847106222",
            "root Workshop identity is preserved");

        if (Directory.Exists(fixture)) throw new InvalidOperationException("Use a fresh private fixture path.");
        Directory.CreateDirectory(fixture);
        var probe = new ModInfo { FullPath = fixture };
        WriteFixture(fixture, "0.15/Libraries/" + dll);
        WriteFixture(fixture, "1.0/Libraries/empty.txt");
        Check(SamePath(NativePath(probe, "Libraries", dll, false, true), Path.Combine(fixture, "0.15", "Libraries", dll)),
            "empty 1.0 directory cannot suppress named-DLL fallback");
        WriteFixture(fixture, "1.0/Libraries/" + dll);
        Check(SamePath(NativePath(probe, "Libraries", dll, false, true), Path.Combine(fixture, target, "Libraries", dll)),
            "complete pair selects target; legacy ignores the 1.0 folder");
        WriteFixture(fixture, "CommonPre/Libraries/" + dll);
        Check(SamePath(NativePath(probe, "Libraries", dll, false, true), Path.Combine(fixture, "CommonPre", "Libraries", dll)),
            "fixture demonstrates why a CommonPre DLL would shadow both targets");
        Console.WriteLine("PASS " + target + " native selector body: " + checks + " packaging checks");
        Console.WriteLine("Selected DLL: " + selected);
        Console.WriteLine("LIMITATION: isolated copied path-selection body, supplied native initializer data; no game startup or UI execution.");
    }

    private static string[] ReadNativeOrder(FieldInfo field)
    {
        var code = PatchProcessor.GetOriginalInstructions(field.DeclaringType.TypeInitializer);
        int store = code.FindIndex(i => i.opcode == OpCodes.Stsfld && Equals(i.operand, field));
        Check(store >= 0 && code.Count(i => i.opcode == OpCodes.Stsfld && Equals(i.operand, field)) == 1,
            "one symbolic load-order assignment");
        int start = code.FindLastIndex(store, i => i.opcode == OpCodes.Newarr && Equals(i.operand, typeof(string)));
        Check(start > 0, "load order is a string-array initializer");
        int count = Integer(code[start - 1]);
        var result = new string[count];
        int cursor = start + 1;
        for (int index = 0; index < count; index++)
        {
            Check(cursor + 3 < store && code[cursor].opcode == OpCodes.Dup && Integer(code[cursor + 1]) == index &&
                code[cursor + 2].opcode == OpCodes.Ldstr && code[cursor + 3].opcode == OpCodes.Stelem_Ref,
                "native initializer assigns index " + index);
            result[index] = (string)code[cursor + 2].operand;
            cursor += 4;
        }
        Check(cursor == store, "native array has no unrecognized initialization flow");
        return result;
    }

    private static int Integer(CodeInstruction instruction)
    {
        for (int value = 0; value <= 32; value++)
            if (instruction.LoadsConstant(value)) return value;
        throw new InvalidOperationException("Unsupported native array literal.");
    }

    private static string[] NativeOrder() => order;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static string NativePath(ModInfo mod, string folder, string file, bool isDirectory, bool resolvePaths)
    {
        IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            replacements = 0;
            foreach (var instruction in instructions)
            {
                if (instruction.opcode == OpCodes.Ldsfld && Equals(instruction.operand, orderField))
                {
                    replacements++;
                    instruction.opcode = OpCodes.Call;
                    instruction.operand = typeof(LoaderSelectionProgram).GetMethod(nameof(NativeOrder), BindingFlags.NonPublic | BindingFlags.Static);
                }
                yield return instruction;
            }
            if (replacements != 1) throw new InvalidOperationException("Unexpected native load-order access count.");
        }
        _ = Transpiler(null);
        throw new InvalidOperationException("Native selector copy was not installed.");
    }

    private static void WriteFixture(string root, string relative)
    {
        string path = Path.Combine(root, relative.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        File.WriteAllText(path, "fixture");
    }

    private static bool SamePath(string actual, string expected) =>
        string.Equals(Path.GetFullPath(actual).TrimEnd(Path.DirectorySeparatorChar),
            Path.GetFullPath(expected).TrimEnd(Path.DirectorySeparatorChar), StringComparison.OrdinalIgnoreCase);

    private static void Check(bool condition, string test)
    {
        if (!condition) throw new InvalidOperationException("FAIL " + test);
        checks++;
    }
}
