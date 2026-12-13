using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;
using Game.Systems.Mental;
using OrbotronUpgrade;

var managed=Path.GetFullPath(args[2]);
AssemblyLoadContext.Default.Resolving+=(ctx,n)=>{
 var local=Path.Combine(AppContext.BaseDirectory,n.Name+".dll");var fallback=Path.Combine(managed,n.Name+".dll");
 return File.Exists(local)?ctx.LoadFromAssemblyPath(local):File.Exists(fallback)?ctx.LoadFromAssemblyPath(fallback):null;
};
var root=Path.GetFullPath(args[0]);var expected=bool.Parse(args[1]);var checks=new List<object>();var errors=new List<string>();
void Check(string name,bool pass,string detail=""){checks.Add(new{name,passed=pass,detail});if(!pass)errors.Add(name);}
var candidate=typeof(RecoveryService).Assembly;var native=typeof(Jobs).Assembly;
var gate=RecoveryContract.IsSupported;
Check("actual runtime aggregate verdict",gate==expected);
var type=candidate.GetType("OrbotronUpgrade.RecoveryNativeContracts");
object? result=null;
try{result=type?.GetMethod("Inspect",BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public)?.Invoke(null,new object[]{native});}
catch(Exception ex){Check("uncached inspect completes safely",false,ex.ToString());}
object? Value(object? obj,string name)=>obj==null?null:obj.GetType().GetProperty(name,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic)?.GetValue(obj)??obj.GetType().GetField(name,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic)?.GetValue(obj);
var reason=Value(result,"Reason")?.ToString()??"";
Check("uncached inspect verdict",Value(result,"Supported") is bool supported&&supported==expected);
if(!expected) {
 Check("bounded specific refusal reason",reason.Length>0&&reason.Length<=1024,reason);
 Check("target-readiness aggregate refuses safely",!RecoveryTarget.StateReady(null!));
 Check("target preview refuses safely",!RecoveryTarget.TryPreview(null!,null!,out _,out _));
 var mind=(Mind)RuntimeHelpers.GetUninitializedObject(typeof(Mind));
 var jobs=new Jobs{Owner=mind};mind.Jobs=jobs;
 var oldJob=new JobType{Id="ExistingFixture",IdHash=123};
 var missingJob=new JobType{Id="MissingFixture",IdHash=456};
 var old=(JobSlot)RuntimeHelpers.GetUninitializedObject(typeof(JobSlot));
 typeof(JobSlot).GetField("Job")!.SetValue(old,oldJob);old.Owner=mind;old.Priority=0;old.Flags=JobAffinityFlags.Loves;old.LevelProgress=.4375f;old.XpToday=19.25f;
 var levelField=typeof(JobSlot).GetFields(BindingFlags.Instance|BindingFlags.NonPublic).Single(f=>f.FieldType==typeof(byte));levelField.SetValue(old,(byte)23);
 jobs.JobSlots.Add(oldJob.IdHash,old);
 string Snapshot()=>string.Join("|",jobs.JobSlots.Count,ReferenceEquals(jobs.JobSlots[123],old),old.Level,old.Priority,old.Flags,old.LevelProgress,old.XpToday,ReferenceEquals(old.Owner,mind),ReferenceEquals(old.Job,oldJob));
 var before=Snapshot();
 bool planned=false;string? error=null;
 try{planned=RecoveryService.TryBuildPlan(mind,jobs,new[]{oldJob,missingJob},_=>true,out _,out error);}
 catch(Exception ex){Check("planning refuses without exception",false,ex.ToString());}
 Check("preview plan rejected",!planned,error??"");
 Check("preview old jobs unchanged",Snapshot()==before);
 var entries=new List<RecoveryEntry>{new(missingJob,JobAffinityFlags.None,false)};
 var plan=new RecoveryPlan(mind,jobs,new[]{oldJob,missingJob},_=>true,new Dictionary<int,JobSlot>{{123,old}},entries);
 int inserts=0;RecoveryResult? outcome=null;Exception? executionError=null;
 try{outcome=RecoveryService.Execute(plan,new RecoveryCallbacks{TargetStillValid=()=>true,AfterInsert=(_,_)=>inserts++});}
 catch(Exception ex){executionError=ex;}
 Check("execution refuses",outcome?.Status==RecoveryStatus.Rejected,executionError?.ToString()??outcome?.Message??"");
 Check("execution writes zero jobs",inserts==0&&Snapshot()==before);
}
var report=new{kind="independent real candidate/native contract probe; synthetic old slots only on refusal; no world/Harmony/UI/save",expected,gate,reason,passed=errors.Count==0,checks,
 candidateSHA256=Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(candidate.Location))),nativeSHA256=Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(native.Location))),nativeMVID=native.ManifestModule.ModuleVersionId};
File.WriteAllText(Path.Combine(root,"independent-contract-probe.json"),JsonSerializer.Serialize(report,new JsonSerializerOptions{WriteIndented=true}));
Console.WriteLine(JsonSerializer.Serialize(new{expected,gate,reason,passed=errors.Count==0,errors}));Environment.ExitCode=errors.Count==0?0:1;
