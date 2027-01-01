using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using System.Text;
using Mono.Cecil;
using Mono.Cecil.Cil;

// Metadata, hook instruction replay and isolated real persistence. Never
// patches or initializes the game, runs an order, or reads player saves.
if (args.Length is < 4 or > 6 || args.Length == 5
        || args.Take(args.Length == 6 ? 5 : 4).Any(p => !Path.IsPathFullyQualified(p)))
    throw new ArgumentException("Expected absolute candidate DLL, baseline 1.2.1 DLL, Managed directory, and AUMF directory; optionally a companion DLL and its transpiler type.");
string candidatePath = args[0], baselinePath = args[1], managed = args[2], aumf = args[3];
string gameTarget = Environment.GetEnvironmentVariable("AH_GAME_TARGET") ?? "";
if (gameTarget is not ("0.15" or "1.0"))
    throw new ArgumentException("Set AH_GAME_TARGET to 0.15 or 1.0 for the intended candidate/reference set.");
string[] supplements = (Environment.GetEnvironmentVariable("AH_REFERENCE_SUPPLEMENT") ?? "")
    .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries);
if (supplements.Any(p => !Path.IsPathFullyQualified(p)))
    throw new ArgumentException("AH_REFERENCE_SUPPLEMENT directories must be absolute matching-target references.");
int checks = 0;
void Check(bool ok, string message) {
    if (!ok) throw new Exception("FAIL: " + message);
    checks++;
    Console.WriteLine("PASS: " + message);
}
var resolver = new DefaultAssemblyResolver();
resolver.AddSearchDirectory(managed);
resolver.AddSearchDirectory(aumf);
foreach (string directory in supplements) resolver.AddSearchDirectory(directory);
using var current = ModuleDefinition.ReadModule(candidatePath, new ReaderParameters { AssemblyResolver = resolver });
using var baseline = ModuleDefinition.ReadModule(baselinePath);
Check(current.Assembly.Name.Version == new Version(1, 2, 2, 0), "candidate assembly is 1.2.2.0");
Check(baseline.Assembly.Name.Version == new Version(1, 2, 1, 0), "comparison baseline is published 1.2.1.0");
var targetMetadata = current.Assembly.CustomAttributes.Where(a =>
    a.AttributeType.FullName == "System.Reflection.AssemblyMetadataAttribute"
        && a.ConstructorArguments.Count == 2
        && Equals(a.ConstructorArguments[0].Value, "StardeusGameTarget")).ToArray();
Check(targetMetadata.Length == 1 && Equals(targetMetadata[0].ConstructorArguments[1].Value, gameTarget),
    "candidate declares the explicitly requested Stardeus game target");
using var constantsModule = ModuleDefinition.ReadModule(Path.Combine(managed, "Game.Constants.dll"));
using var nativeModule = ModuleDefinition.ReadModule(Path.Combine(managed, "Game.dll"));
var versionFields = new[] { constantsModule, nativeModule }.SelectMany(m => m.GetTypes())
    .Where(t => t.FullName == "Game.Constants.Consts")
    .SelectMany(t => t.Fields.Where(f => f.Name == "ModsVersionTag")).ToArray();
Check(versionFields.Length == 1 && Equals(versionFields[0].Constant, "v" + gameTarget),
    "selected native reference set belongs to the requested game branch");
var refs = current.GetMemberReferences().ToArray();
Check(!refs.Any(r => r.Name.Contains("IsHaulingForbidden")), "removed Forbidden members absent");
int resolved = 0;
foreach (var member in refs) {
    string scope = member.DeclaringType.Scope?.Name ?? "";
    if (!(scope == "Game" || scope.StartsWith("Game.") || scope.StartsWith("KL")
            || scope == "AutoUtilitiesModFramework" || scope == "0Harmony" || scope.StartsWith("Unity"))) continue;
    object? result = member switch { MethodReference m => m.Resolve(), FieldReference f => f.Resolve(), _ => member };
    if (result == null) throw new Exception("Unresolved: " + member.FullName);
    resolved++;
}
Check(resolved > 0, $"all {resolved} direct Core/framework references resolve");
var sys = current.GetType("Game.Systems.AutoHauling.AutoHaulingSys");
var oldSys = baseline.GetType(sys.FullName);
Check((int)sys.Fields.Single(f => f.Name == "SaveSchemaVersion").Constant == 3, "save schema remains 3");
Check((string)sys.Fields.Single(f => f.Name == "RequiredUtilitiesVersion").Constant == "1.5.0",
    "tested framework feature level is 1.5.0");
Check(!refs.OfType<MethodReference>().Any(m => m.DeclaringType.FullName == "HarmonyLib.Harmony"
        && (m.Name == "Patch" || m.Name.StartsWith("Unpatch"))),
    "consumer has no direct Harmony patch/unpatch fallback");
var hookType = current.GetType("Game.Systems.AutoHauling.HiveRefillRankingPatch");
Check(hookType.Methods.Single(m => m.Name == "Install").Body.Instructions.Any(i =>
        i.Operand is MethodReference m && m.Name == "EnsureProcessHooks"),
    "compiled consumer uses the framework process-hook entry point");
Check(hookType.Methods.Single(m => m.Name == "ReportStatus").Body.Instructions.Any(i =>
        i.Operand is MethodReference m && m.Name == "Warn")
    && sys.Methods.Single(m => m.Name == "OnAfterLoadState").Body.Instructions.Count(i =>
        i.Operand is MethodReference m && m.Name == "Warn") == 2,
    "release DLL retains bounded hook-status and world-readiness logging calls");
var calls = sys.Methods.Where(m => m.HasBody).SelectMany(m => m.Body.Instructions)
    .Select(i => i.Operand).OfType<MethodReference>().ToArray();
Check(calls.Count(m => m.Name == "get_IsForbidden") == 8 && calls.Count(m => m.Name == "set_IsForbidden") == 3,
    "eight Forbidden reads and three native writes migrated");
Check(calls.Count(m => m.Name.Contains("Unreachable")) == 2
    && calls.Where(m => m.Name.Contains("Unreachable")).All(m => m.Name == "get_IsMarkedUnreachable"),
    "only two unreachable reads; no marker-clearing calls");
var manual = sys.Methods.Single(m => m.Name == "ProcessForbiddenLooseCargo");
Check(Body(manual) == Body(oldSys.Methods.Single(m => m.Name == manual.Name)),
    "manual preview/clear IL unchanged");
Check(!manual.Body.Instructions.Any(i => i.Operand is MethodReference m &&
    (m.Name.Contains("Unreachable") || m.Name.Contains("OrderStor") || m.Name == "Cancel")),
    "manual pass cannot clear unreachable state or create/cancel tasks");
var scan = sys.Methods.Single(m => m.Name == "ScanLooseCargo");
var stale = sys.Methods.Single(m => m.Name == "TryResolveStaleStoreTask");
Guard(scan, "TryOrderStore");
Guard(stale, "HasCompatibleStorage");
foreach (var type in current.Types.Where(t => t.Namespace == sys.Namespace).SelectMany(WithNested)) {
    var oldType = baseline.GetType(type.FullName);
    Check(oldType != null, "baseline type exists: " + type.Name);
    Check(type.Fields.Count == oldType!.Fields.Count && type.Fields.All(field => {
        var previous = oldType.Fields.SingleOrDefault(f => f.FullName == field.FullName);
        if (previous == null || field.Attributes != previous.Attributes
                || field.HasConstant != previous.HasConstant) return false;
        if (type == sys && field.Name == "ModVersion")
            return Equals(previous.Constant, "1.2.1") && Equals(field.Constant, "1.2.2");
        return !field.HasConstant || Equals(field.Constant, previous.Constant);
    }), "unchanged field layout/constants except explicit release version: " + type.Name);
    foreach (var method in type.Methods.Where(m => m.HasBody)) {
        // Dual packaging does not change gameplay/lifecycle methods. Compare
        // them all, including nested callbacks and the retained hook installer.
        var old = oldType!.Methods.SingleOrDefault(m => m.FullName == method.FullName);
        Check(old != null && Body(old) == Body(method), "unchanged IL: " + type.Name + "." + method.Name);
    }
}

void Guard(MethodDefinition method, string nativeName) {
    var code = method.Body.Instructions;
    int at = code.ToList().FindIndex(i => i.Operand is MethodReference m && m.Name == "get_IsMarkedUnreachable");
    Check(at >= 0, method.Name + " checks native unreachable marker");
    var branch = code[at + 1];
    Check(branch.OpCode.Code is Code.Brfalse or Code.Brfalse_S or Code.Brtrue or Code.Brtrue_S,
        method.Name + " branches on marker");
    bool onTrue = branch.OpCode.Code is Code.Brtrue or Code.Brtrue_S;
    var whenTrue = onTrue ? (Instruction)branch.Operand : branch.Next;
    var whenFalse = onTrue ? branch.Next : (Instruction)branch.Operand;
    // Stop backwards branches at the next scan iteration; do not confuse an
    // order for a later pile with permission to order this suppressed pile.
    bool Reaches(Instruction start) {
        var pending = new Stack<Instruction>();
        var seen = new HashSet<Instruction>();
        pending.Push(start);
        while (pending.Count > 0) {
            var i = pending.Pop();
            if (i == null || code.IndexOf(i) <= at || !seen.Add(i)) continue;
            if (i.Operand is MethodReference m && m.Name == nativeName) return true;
            if (i.OpCode.FlowControl is FlowControl.Return or FlowControl.Throw) continue;
            if (i.Operand is Instruction target) pending.Push(target);
            if (i.OpCode.FlowControl != FlowControl.Branch && i.Next != null) pending.Push(i.Next);
        }
        return false;
    }
    Check(!Reaches(whenTrue) && Reaches(whenFalse),
        method.Name + ": unreachable path cannot reach native order/storage check; allowed path can");
    if (method == scan) {
        var i = whenTrue;
        bool unavailable = false;
        while (i != null && i.OpCode.FlowControl != FlowControl.Branch) {
            unavailable |= i.Operand is MethodReference m && m.Name == "set_LastUnavailable";
            i = i.Next;
        }
        Check(unavailable, "scan counts unreachable as unavailable");
    }
}

AssemblyLoadContext.Default.Resolving += (_, name) => {
    foreach (string dir in new[] { managed, aumf, Path.GetDirectoryName(candidatePath)! }.Concat(supplements)) {
        string path = Path.Combine(dir, name.Name + ".dll");
        if (File.Exists(path)) return AssemblyLoadContext.Default.LoadFromAssemblyPath(path);
    }
    return null;
};
var core = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.Combine(managed, "Game.dll"));
var mod = AssemblyLoadContext.Default.LoadFromAssemblyPath(candidatePath);
var systemType = mod.GetType(sys.FullName)!;
var dataType = core.GetType("Game.Components.ComponentData")!;
var stateType = core.GetType("Game.Data.GameState")!;
object SystemInstance() {
    var instance = Activator.CreateInstance(systemType)!;
    systemType.GetField("S")!.SetValue(instance, RuntimeHelpers.GetUninitializedObject(stateType));
    return instance;
}
object Data() => Activator.CreateInstance(dataType, new object[] { 0, "AutoHaulingSys" })!;
void Set(object data, string method, string key, object value) => dataType.GetMethod(method, new[] { typeof(string), value.GetType() })!.Invoke(data, new[] { key, value });
T Get<T>(object data, string method, string key, T fallback) => (T)dataType.GetMethod(method, new[] { typeof(string), typeof(T) })!.Invoke(data, new object?[] { key, fallback })!;
object Save(object instance) => systemType.GetMethod("Save")!.Invoke(instance, null)!;
void Load(object instance, object? data) => systemType.GetMethod("Load")!.Invoke(instance, new[] { data });
var fresh = Save(SystemInstance());
Check(Get(fresh, "GetInt", "SaveSchemaVersion", -1) == 3 && !Get(fresh, "GetBool", "Enabled", true)
    && Get(fresh, "GetBool", "StaleStoreRefreshEnabled", false) && !Get(fresh, "GetBool", "IdleHaulingBidAssistEnabled", true),
    "real defaults: schema3, master off, stale refresh on, retired assist off");
Check(!Get(fresh, "GetBool", "PrioritizeHiveRefills", true), "new save Hive preference defaults off");
for (int schema = 0; schema <= 3; schema++) {
    foreach (bool legacyEnabled in new[] { false, true }) {
        var instance = SystemInstance();
        var data = Data();
        Set(data, "SetInt", "SaveSchemaVersion", schema);
        Set(data, "SetBool", "Enabled", true);
        Set(data, "SetBool", "IdleHaulingBidAssistEnabled", legacyEnabled);
        Set(data, "SetBool", "StaleStoreRefreshEnabled", true);
        Set(data, "SetLong", "LastIdleHaulingBidAssistTick", 9876543210L);
        Set(data, "SetInt", "LastIdleHaulingAssignments", 19);
        Set(data, "SetStringSet", "DisabledCategoryIds", new[] { "material:Ore" });
        Set(data, "SetStringSet", "EnabledItemOverrides", new[] { "object:Example" });
        Set(data, "SetStringSet", "DisabledItemOverrides", new[] { "material:Carbon" });
        Set(data, "SetIntSet", "TrackedGoalIds", new[] { -1 });
        Set(data, "SetIntSet", "TrackedObjectIds", new[] { -2 });
        Set(data, "SetIntSet", "TrackedFailureTotals", new[] { 7 });
        Set(data, "SetStringSet", "TrackedItemNames", new[] { "Example" });
        Set(data, "SetStringSet", "TrackedItemIds", new[] { "Obj/Example" });
        Set(data, "SetStringSet", "TrackedPositions", new[] { "(1.0, 2.0)" });
        string B64(string value) => Convert.ToBase64String(Encoding.UTF8.GetBytes(value));
        string record = $"123|4294967295|{B64("Example")}|{B64("Obj/Example")}|{B64("(1.0, 2.0)")}|{B64("No Storage Unit")}|{B64("Failed")}|7|1|1";
        Set(data, "SetStringSet", "FailureHistory", new[] { record });
        Load(instance, data);
        var saved = Save(instance);
        string label = $"schema{schema}/legacy{legacyEnabled}";
        Check(!Get(saved, "GetBool", "PrioritizeHiveRefills", true), label + ": missing Hive preference defaults off");
        Check(ReferenceEquals(saved, data), label + ": original container retained");
        Check(Get(saved, "GetBool", "IdleHaulingBidAssistEnabled", false) == (schema >= 3 && legacyEnabled), label + ": retired preference migration");
        // Stale refresh was introduced in schema 2; older saves opt out.
        Check(Get(saved, "GetBool", "Enabled", false) && Get(saved, "GetBool", "StaleStoreRefreshEnabled", false) == (schema >= 2)
            && Get(saved, "GetLong", "LastIdleHaulingBidAssistTick", 0L) == 9876543210L && Get(saved, "GetInt", "LastIdleHaulingAssignments", 0) == 19,
            label + ": controls and historical counters");
        Check(Get(saved, "GetStringSet", "DisabledCategoryIds", Array.Empty<string>()).SequenceEqual(new[] { "material:Ore" })
            && Get(saved, "GetStringSet", "EnabledItemOverrides", Array.Empty<string>()).SequenceEqual(new[] { "object:Example" })
            && Get(saved, "GetStringSet", "DisabledItemOverrides", Array.Empty<string>()).SequenceEqual(new[] { "material:Carbon" }),
            label + ": category/item choices");
        Check(Get(saved, "GetIntSet", "TrackedGoalIds", Array.Empty<int>()).SequenceEqual(new[] { -1 })
            && Get(saved, "GetIntSet", "TrackedObjectIds", Array.Empty<int>()).SequenceEqual(new[] { -2 })
            && Get(saved, "GetIntSet", "TrackedFailureTotals", Array.Empty<int>()).SequenceEqual(new[] { 7 })
            && Get(saved, "GetStringSet", "FailureHistory", Array.Empty<string>()).SequenceEqual(new[] { record }),
            label + ": tracked identities, attempts and failures");
        Load(instance, null);
        var reset = Save(instance);
        Check(!Get(reset, "GetBool", "Enabled", true) && Get(reset, "GetBool", "StaleStoreRefreshEnabled", false)
            && Get(reset, "GetLong", "LastIdleHaulingBidAssistTick", 0L) == 0L
            && Get(reset, "GetStringSet", "FailureHistory", Array.Empty<string>()).Length == 0,
            label + ": reset clears previous save");
    }
}
var hiveSys = SystemInstance();
var hiveData = Data();
Set(hiveData, "SetInt", "SaveSchemaVersion", 3);
Set(hiveData, "SetBool", "PrioritizeHiveRefills", true);
Load(hiveSys, hiveData);
Check(Get(Save(hiveSys), "GetBool", "PrioritizeHiveRefills", false)
    && !Get(Save(hiveSys), "GetBool", "Enabled", true), "Hive preference persists independently of cargo switch");
var systemFields = BindingFlags.NonPublic | BindingFlags.Instance;
var boundState = systemType.GetField("S")!.GetValue(hiveSys);
var useRanking = systemType.GetMethod("UsesHiveRefillRanking", systemFields)!;
bool Uses(object? state) => (bool)useRanking.Invoke(hiveSys, new[] { state })!;
HiveRankingChecks.SetInstanceField(systemType.GetField("loadedState", systemFields)!, hiveSys, boundState);
Check(!Uses(boundState), "no ranking before AUMF is ready");
HiveRankingChecks.SetInstanceField(systemType.GetField("frameworkReady", systemFields)!, hiveSys, true);
var hookReadyField = systemType.GetField("hiveRefillHooksReady", systemFields)!;
Check(!Uses(boundState), "world cannot reuse another world's hook success");
HiveRankingChecks.SetInstanceField(hookReadyField, hiveSys, true);
var rankingType = mod.GetType("Game.Systems.AutoHauling.HiveRefillRankingPatch", true)!;
var processHealthy = rankingType.GetField("processHooksHealthy", BindingFlags.NonPublic | BindingFlags.Static)!;
var rewriteMatches = rankingType.GetField("rankingSitesApplied", BindingFlags.NonPublic | BindingFlags.Static)!;
Check(!Uses(boundState), "verified world stays inactive before process/shape readiness");
processHealthy.SetValue(null, true);
rewriteMatches.SetValue(null, true);
Check(Uses(boundState) && !Uses(null) && !Uses(RuntimeHelpers.GetUninitializedObject(stateType)),
    "ranking honors the opt-in only for the bound world, with cargo off");
rewriteMatches.SetValue(null, false);
Check(!Uses(boundState), "later native-shape refusal disables an already verified world");
rewriteMatches.SetValue(null, true);
Check(Uses(boundState), "later compatible rewrite uses the existing instance membership verification");
processHealthy.SetValue(null, false);
Check(!Uses(boundState), "later process refusal disables an already verified world");
processHealthy.SetValue(null, true);
var afterLoad = systemType.GetMethod("OnAfterLoadState", systemFields)!;
object foreignState = RuntimeHelpers.GetUninitializedObject(stateType);
afterLoad.Invoke(hiveSys, new[] { foreignState });
Check(ReferenceEquals(HiveRankingChecks.GetInstanceField(systemType.GetField("loadedState", systemFields)!, hiveSys), boundState),
    "wrong-world load signal is rejected before detaching the current binding");
HiveRankingChecks.SetInstanceField(systemType.GetField("frameworkReady", systemFields)!, hiveSys, false);
afterLoad.Invoke(hiveSys, new[] { boundState });
Check(ReferenceEquals(HiveRankingChecks.GetInstanceField(systemType.GetField("loadedState", systemFields)!, hiveSys), boundState),
    "disarmed instance rejects late load callbacks without accessing world services");
HiveRankingChecks.SetInstanceField(systemType.GetField("loadedState", systemFields)!, hiveSys, null);
systemType.GetMethod("Unload")!.Invoke(hiveSys, null);
Check(!(bool)HiveRankingChecks.GetInstanceField(hookReadyField, hiveSys)! && !Uses(boundState)
        && (bool)processHealthy.GetValue(null)! && (bool)rewriteMatches.GetValue(null)!,
    "old instance unload clears its readiness without clearing process health or rewrite");
var nextSys = SystemInstance();
var nextState = systemType.GetField("S")!.GetValue(nextSys);
Load(nextSys, hiveData);
HiveRankingChecks.SetInstanceField(systemType.GetField("loadedState", systemFields)!, nextSys, nextState);
HiveRankingChecks.SetInstanceField(systemType.GetField("frameworkReady", systemFields)!, nextSys, true);
HiveRankingChecks.SetInstanceField(hookReadyField, nextSys, true);
systemType.GetMethod("Unload")!.Invoke(hiveSys, null);
Check((bool)useRanking.Invoke(nextSys, new[] { nextState })!,
    "late old-world unload cannot disarm a distinct verified world");
Set(hiveData, "SetBool", "PrioritizeHiveRefills", false);
Load(hiveSys, hiveData);
Check(!Get(Save(hiveSys), "GetBool", "PrioritizeHiveRefills", true) && !Uses(boundState), "explicit off survives reload");
Set(hiveData, "SetBool", "PrioritizeHiveRefills", true);
Load(hiveSys, hiveData);
Load(hiveSys, null);
Check(!Get(Save(hiveSys), "GetBool", "PrioritizeHiveRefills", true) && !Uses(boundState), "reset clears a previously enabled Hive preference");
HiveRankingChecks.Run(core, mod, args.Skip(4).ToArray(), Check);
Console.WriteLine($"PASS_COUNT={checks}; FAIL_COUNT=0");

static IEnumerable<TypeDefinition> WithNested(TypeDefinition type) {
    yield return type;
    foreach (var nested in type.NestedTypes.SelectMany(WithNested)) yield return nested;
}

static string Body(MethodDefinition method) {
    var code = method.Body.Instructions;
    string Operand(object? value) => value switch {
        null => "", Instruction i => "@" + code.IndexOf(i),
        Instruction[] targets => string.Join(",", targets.Select(i => code.IndexOf(i))),
        MemberReference member => member.FullName,
        _ => value.ToString() ?? ""
    };
    return method.Body.InitLocals + ";" + method.Body.MaxStackSize + ";"
        + string.Join(",", method.Body.Variables.Select(v => v.VariableType.FullName)) + ";"
        + string.Join("|", method.Body.ExceptionHandlers.Select(e => e.HandlerType + ":"
            + Operand(e.TryStart) + ":" + Operand(e.TryEnd) + ":" + Operand(e.HandlerStart)
            + ":" + Operand(e.HandlerEnd) + ":" + Operand(e.FilterStart) + ":" + Operand(e.CatchType)))
        + ";" + string.Join("|", code.Select(i => i.OpCode.Code + ":" + Operand(i.Operand)));
}
