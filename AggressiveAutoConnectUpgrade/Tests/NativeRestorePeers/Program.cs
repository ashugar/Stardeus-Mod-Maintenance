using System;
using System.IO;
using System.Reflection;
using System.Runtime.Loader;

if (args.Length != 3)
    throw new ArgumentException("Pass the AACU DLL, Managed directory and AUMF DLL.");

AssemblyLoadContext.Default.Resolving += (context, identity) =>
{
    string path = identity.Name == "AutoUtilitiesModFramework"
        ? args[2] : Path.Combine(args[1], identity.Name + ".dll");
    return File.Exists(path) ? context.LoadFromAssemblyPath(path) : null;
};

Assembly harmony = AssemblyLoadContext.Default.LoadFromAssemblyPath(
    Path.Combine(args[1], "0Harmony.dll"));
Assembly aacu = AssemblyLoadContext.Default.LoadFromAssemblyPath(args[0]);
Type cleanup = aacu.GetType("AggressiveAutoConnectUpgrade.NativeRestoreCleanup", true);
Type patch = harmony.GetType("HarmonyLib.Patch", true);
Type patches = harmony.GetType("HarmonyLib.Patches", true);
const BindingFlags Members = BindingFlags.Static | BindingFlags.NonPublic;
MethodInfo before = cleanup.GetMethod("BeforeRestore", Members);
MethodInfo after = cleanup.GetMethod("AfterRestore", Members);
MethodInfo predicate = cleanup.GetMethod("HasOnlyOwnHooks", Members);
MethodInfo peer = typeof(Fixture).GetMethod(nameof(Fixture.Peer));
const string Owner = "AggressiveAutoConnectUpgrade.NativeRestoreCleanup";

object Entry(MethodInfo method, string owner, int priority = 400, string[] beforeOwners = null)
    => Activator.CreateInstance(patch, method, 0, owner, priority,
        beforeOwners ?? Array.Empty<string>(), Array.Empty<string>(), false);

Array Entries(params object[] values)
{
    Array entries = Array.CreateInstance(patch, values.Length);
    for (int i = 0; i < values.Length; i++)
        entries.SetValue(values[i], i);
    return entries;
}

void Check(string label, bool accepted, Array prefixes, Array postfixes,
    Array transpilers = null, Array finalizers = null)
{
    object info = Activator.CreateInstance(patches, prefixes, postfixes,
        transpilers ?? Entries(), finalizers ?? Entries());
    if ((bool)predicate.Invoke(null, new[] { info }) != accepted)
        throw new InvalidOperationException(label);
    Console.WriteLine("PASS " + label);
}

object ownBefore = Entry(before, Owner);
object ownAfter = Entry(after, Owner);
object foreign = Entry(peer, "fixture.foreign");
Check("verified pair", true, Entries(ownBefore), Entries(ownAfter));
Check("late prefix", false, Entries(ownBefore, foreign), Entries(ownAfter));
Check("late postfix", false, Entries(ownBefore), Entries(ownAfter, foreign));
Check("late transpiler", false, Entries(ownBefore), Entries(ownAfter), Entries(foreign));
Check("late finalizer", false, Entries(ownBefore), Entries(ownAfter),
    finalizers: Entries(foreign));
Check("missing postfix", false, Entries(ownBefore), Entries());
Check("foreign identity", false, Entries(Entry(before, "fixture.foreign")), Entries(ownAfter));
Check("altered priority", false, Entries(Entry(before, Owner, 600)), Entries(ownAfter));
Check("altered ordering", false, Entries(Entry(before, Owner, 400, new[] { "fixture.foreign" })),
    Entries(ownAfter));

static class Fixture
{
    public static void Peer() { }
}
