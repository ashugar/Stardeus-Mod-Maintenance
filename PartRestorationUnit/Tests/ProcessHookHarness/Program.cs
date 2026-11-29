using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;

if (args.Length != 3) throw new ArgumentException("Supply candidate DLL, installed Managed directory, and installed AUMF Libraries directory.");
string managed = Path.GetFullPath(args[1]);
string modRoot = Path.GetDirectoryName(Path.GetFullPath(args[0]))!;
AssemblyLoadContext.Default.Resolving += (_, name) => {
    foreach (string root in new[] { managed, modRoot, Path.GetFullPath(args[2]) }) {
        string file = Path.Combine(root, name.Name + ".dll");
        if (File.Exists(file)) return AssemblyLoadContext.Default.LoadFromAssemblyPath(file);
    }
    return null;
};
var mod = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.GetFullPath(args[0]));
var game = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.Combine(managed, "Game.dll"));
const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
int checks = 0;
void Check(bool condition, string message) { checks++; if (!condition) throw new Exception(message); }
Type Required(string name) => mod.GetType("Game.Systems.PartRestoration." + name, true)!;
var sys = Required("PartRestorationUnitSys");
var nativeType = game.GetType("Game.Systems.Nanobots.NanobotSys", true)!;
object native = RuntimeHelpers.GetUninitializedObject(nativeType);
var expected = new Dictionary<string, string[]> {
    ["NanobotSysOnTickPartRestorationPatch"] = new[] { "Prefix", "Postfix" },
    ["NanobotSysPerformWorkOnPartRestorationPatch"] = new[] { "Prefix" },
    ["NanobotSysOnTickProgressPartRestorationPatch"] = new[] { "Postfix" },
    ["NanobotSysSavePartRestorationPatch"] = new[] { "Postfix" },
    ["NanobotSysLoadPartRestorationPatch"] = new[] { "Postfix" },
    ["NanobotSysUnloadPartRestorationPatch"] = new[] { "Prefix" }
};
foreach (var row in expected) {
    foreach (string name in row.Value) {
        MethodInfo method = Required(row.Key).GetMethod(name, flags)!;
        Check(method != null, "Missing production wrapper.");
        Check(method!.GetParameters().Any(p => p.Name == "__instance" && p.ParameterType == nativeType),
            "Every wrapper must carry its actual NanobotSys instance.");
        object?[] values = method.GetParameters().Select(p => p.Name == "__instance" ? native :
            p.ParameterType.IsByRef ? null : p.ParameterType.IsValueType ? Activator.CreateInstance(p.ParameterType) : null).ToArray();
        object? result = method.Invoke(null, values);
        if (row.Key.Contains("PerformWorkOn")) Check(result is true, "Unowned work did not fall through.");
        // Repeat with null to exercise the no-world path through actual wrappers.
        for (int i=0;i<values.Length;i++) if (method.GetParameters()[i].Name == "__instance") values[i]=null;
        result = method.Invoke(null, values);
        if (row.Key.Contains("PerformWorkOn")) Check(result is true, "Null work did not fall through.");
    }
}
var owns = sys.GetMethod("OwnsNanobotSystem", flags)!;
Check(!(bool)owns.Invoke(null, new object?[] { native, false })!, "Uninitialized native instance was owned.");
Check(!(bool)owns.Invoke(null, new object?[] { null, true })!, "Null native instance was ready.");
// Bind the real production owner fields without running initialization or
// mutating Harmony. Distinct worlds intentionally share the same native ID map.
var stateType = game.GetType("Game.Data.GameState", true)!;
var systemsType = game.GetType("Game.Systems.GameSystems", true)!;
object a = RuntimeHelpers.GetUninitializedObject(stateType);
object b = RuntimeHelpers.GetUninitializedObject(stateType);
object nativeA = RuntimeHelpers.GetUninitializedObject(nativeType);
object nativeB = RuntimeHelpers.GetUninitializedObject(nativeType);
nativeType.GetField("S")!.SetValue(nativeA,a);
nativeType.GetField("S")!.SetValue(nativeB,b);
void Attach(object world,object hive) {
    object systems = RuntimeHelpers.GetUninitializedObject(systemsType);
    var field = systemsType.GetField("systems",BindingFlags.Instance|BindingFlags.NonPublic)!;
    var known = (System.Collections.IDictionary)Activator.CreateInstance(field.FieldType)!;
    known.Add("NanobotSys",hive);field.SetValue(systems,known);
    stateType.GetField("Sys")!.SetValue(world,systems);
}
Attach(a,nativeA);Attach(b,nativeB);
object ownerA = Activator.CreateInstance(sys)!;
object ownerB = Activator.CreateInstance(sys)!;
void SetOwner(object owner,object world) {
    sys.GetField("S")!.SetValue(owner,world);
    sys.GetField("ownedState",BindingFlags.Instance|BindingFlags.NonPublic)!.SetValue(owner,world);
    sys.GetField("nanobotHooksReady",BindingFlags.Instance|BindingFlags.NonPublic)!.SetValue(owner,true);
    sys.GetField("nanobotWorldReady",BindingFlags.Instance|BindingFlags.NonPublic)!.SetValue(owner,true);
    sys.GetField("nanobotRecoveryComplete",BindingFlags.Instance|BindingFlags.NonPublic)!.SetValue(owner,true);
}
SetOwner(ownerA,a);SetOwner(ownerB,b);
sys.GetField("instance",flags)!.SetValue(null,ownerB);
var hauling = Required("PartRestorationNanobotHauling");
hauling.GetField("state",flags)!.SetValue(null,b);
var tracked = (System.Collections.IDictionary)hauling.GetField("TrackedGoals",flags)!.GetValue(null)!;
tracked.Add((uint)99,null);
Check((bool)owns.Invoke(null,new object?[]{nativeB,true})!,"Current actual world not ready.");
Check(!(bool)owns.Invoke(null,new object?[]{nativeA,false})!,"Old world accepted.");
var recovery = sys.GetField("nanobotRecoveryComplete",BindingFlags.Instance|BindingFlags.NonPublic)!;
var delivery = sys.GetField("nanobotWorldReady",BindingFlags.Instance|BindingFlags.NonPublic)!;
delivery.SetValue(ownerB,false);recovery.SetValue(ownerB,false);
Check((bool)sys.GetMethod("AcceptsNanobotLoad",flags)!.Invoke(null,new[]{nativeB})!,"Loading phase refused own load.");
Check(!(bool)sys.GetMethod("CanSaveNanobotState",flags)!.Invoke(null,new[]{nativeB})!,"Loading phase allowed save.");
Check(!(bool)owns.Invoke(null,new object?[]{nativeB,true})!,"Loading phase armed delivery.");
hauling.GetField("disabledForSession",flags)!.SetValue(null,true);
Check(!(bool)hauling.GetMethod("AfterLoad",flags)!.Invoke(null,new[]{b})!,"Disabled recovery reported complete.");
Check(!(bool)hauling.GetMethod("CanActivateWorld",flags)!.Invoke(null,new[]{b})!,"Disabled recovery rearmed delivery.");
hauling.GetField("disabledForSession",flags)!.SetValue(null,false);
recovery.SetValue(ownerB,true);
Check((bool)sys.GetMethod("CanSaveNanobotState",flags)!.Invoke(null,new[]{nativeB})!,"Recovered but inactive delivery could not save.");
Check(!(bool)sys.GetMethod("AcceptsNanobotLoad",flags)!.Invoke(null,new[]{nativeB})!,"Recovered world allowed duplicate load.");
var dataType=game.GetType("Game.Components.ComponentData",true)!;
object data=Activator.CreateInstance(dataType,new object[]{0,"NanobotSys"})!;
dataType.GetMethod("SetInt",new[]{typeof(string),typeof(int)})!.Invoke(data,new object[]{"PartRestorationObjectHaul.Count",77});
object?[] saveArgs={nativeB,data};
Required("NanobotSysSavePartRestorationPatch").GetMethod("Postfix",flags)!.Invoke(null,saveArgs);
Check((int)dataType.GetMethod("GetInt",new[]{typeof(string),typeof(int)})!.Invoke(data,new object[]{"PartRestorationObjectHaul.Count",-1})! == 0,"Actual save did not retain the existing count key.");
delivery.SetValue(ownerB,true);
foreach(var row in expected) foreach(string name in row.Value) {
    var method=Required(row.Key).GetMethod(name,flags)!;
    object?[] values=method.GetParameters().Select(p=>p.Name=="__instance"?nativeA:
        p.ParameterType.IsByRef?null:p.ParameterType.IsValueType?Activator.CreateInstance(p.ParameterType):null).ToArray();
    object? result=method.Invoke(null,values);
    if(row.Key.Contains("PerformWorkOn")) Check(result is true,"Old work did not fall through.");
    Check(ReferenceEquals(hauling.GetField("state",flags)!.GetValue(null),b)&&tracked.Contains((uint)99),"Old callback changed current records.");
}
sys.GetMethod("OnAfterLoadSaveState",BindingFlags.Instance|BindingFlags.NonPublic)!.Invoke(ownerA,new[]{a});
Check(ReferenceEquals(sys.GetField("instance",flags)!.GetValue(null),ownerB),"Old Ready replaced owner.");
sys.GetMethod("Unload")!.Invoke(ownerA,null);
Check(ReferenceEquals(sys.GetField("instance",flags)!.GetValue(null),ownerB)&&tracked.Contains((uint)99),"Old unload cleared current owner.");
hauling.GetMethod("Reset",flags)!.Invoke(null,new[]{a});
Check(tracked.Contains((uint)99),"Old Reset cleared current records.");
hauling.GetMethod("Reset",flags)!.Invoke(null,new[]{b});
Check(tracked.Count==0&&hauling.GetField("state",flags)!.GetValue(null)==null,"Matching empty-world Reset did not clear references.");
Console.WriteLine($"PASS {checks} compiled production wrapper/world-identity checks; no native ticks or detours.");
