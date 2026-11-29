using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Loader;
using AutoUtilitiesModFramework;
using Game.Components;
using Game.Data;
using Game.Systems.Nanobots;
using Game.Systems.PartRestoration;
internal static class Program {
 static int checks;
 static void Check(bool v,string m){checks++;if(!v)throw new Exception(m);}
 static int Main(string[] args){
  string managed=Path.GetFullPath(args[1]);
  AssemblyLoadContext.Default.Resolving+=(_,n)=>{string p=Path.Combine(managed,n.Name+".dll");return File.Exists(p)?AssemblyLoadContext.Default.LoadFromAssemblyPath(p):null;};
  try{return Run(args[0]);}catch(Exception e){Console.Error.WriteLine(e);return 1;}
 }
 [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
 static int Run(string scenario){
  var b=AutoUtilitiesApi.Backend;
  if(scenario=="rejected")AutoUtilitiesApi.Reject=true;
  if(scenario=="partial-failure")b.FailOnCall=3;
  if(scenario=="cleanup-failure"){b.FailOnCall=3;b.FailCleanup=true;}
  if(scenario=="collision")AutoUtilitiesApi.BeforeEnsure=g=>b.Add(g.Patches[0],"foreign");
  bool ok=PartRestorationProcessHooks.Install();
  if(scenario=="installed-retained"||scenario=="drift"){
   Check(ok,"Initial install failed.");var g=AutoUtilitiesApi.LastGroup;
   Check(g.HarmonyOwnerId=="jleas.partrestorationunit"&&g.GroupId=="NanobotDelivery","Identity changed.");
   Check(g.Patches.Count==7&&g.Patches.Select(p=>p.Original).Distinct().Count()==6,"Shape changed.");
   foreach(var p in g.Patches){int priority=p.Original.Name=="PerformWorkOn"?800:p.Original.Name=="OnTick"||p.Original.Name=="OnTickProgress"?0:400;Check(p.Priority==priority&&p.Before.Count==0&&p.After.Count==0,"Ordering changed.");Check(p.Original.DeclaringType==typeof(NanobotSys),"Wrong original.");}
   for(int i=0;i<12;i++)Check(PartRestorationProcessHooks.Install(),"Retained failed.");
   Check(b.PatchCalls==6&&b.UnpatchCalls==0,"Retained caused churn.");
   if(scenario=="drift"){b.Rows.Values.First().Clear();Check(!PartRestorationProcessHooks.Install()&&PartRestorationProcessHooks.RestartRequired,"Drift accepted.");int calls=b.PatchCalls;Check(!PartRestorationProcessHooks.Install()&&calls==b.PatchCalls,"Drift retried.");}
  }else{
   Check(!ok&&!PartRestorationProcessHooks.Healthy,"Failure armed hooks.");
   int calls=b.PatchCalls;Check(!PartRestorationProcessHooks.Install()&&b.PatchCalls==calls,"Failure retried mutation.");
   if(scenario=="partial-failure"||scenario=="cleanup-failure")Check(PartRestorationProcessHooks.RestartRequired,"Mutation failure was not sticky.");
   if(scenario=="collision"||scenario=="rejected")Check(b.PatchCalls==0,"Preflight refusal mutated hooks.");
  }
  Console.WriteLine("PASS "+scenario+": "+checks+" checks; controlled backend, no detours.");return 0;
 }
}
internal sealed class Backend:IProcessHookBackend{
 internal readonly Dictionary<MethodBase,List<ProcessHookMembership>> Rows=new();
 internal int PatchCalls,UnpatchCalls,FailOnCall,index;internal bool FailCleanup;
 public IReadOnlyList<ProcessHookMembership> Read(MethodBase m){if(!Rows.TryGetValue(m,out var r))Rows.Add(m,r=new());return r.ToArray();}
 internal void Add(ProcessHookPatch p,string owner){Read(p.Original);Rows[p.Original].Add(new ProcessHookMembership(p.PatchMethod,p.Kind,owner,p.Priority,p.Before,p.After,index++));}
 public void Patch(string owner,MethodBase m,IReadOnlyList<ProcessHookPatch> ps){PatchCalls++;foreach(var p in ps)Add(p,owner);if(PatchCalls==FailOnCall)throw new Exception("Injected mutation failure.");}
 public void Unpatch(MethodBase m,MethodInfo p){UnpatchCalls++;if(FailCleanup)throw new Exception("Injected cleanup failure.");Rows[m].RemoveAll(r=>r.PatchMethod==p);}
}
namespace AutoUtilitiesModFramework{
 public static class AutoUtilitiesApi{
  internal static readonly Backend Backend=new();internal static readonly ProcessHookRegistry Registry=new(Backend);
  internal static ProcessHookGroup LastGroup;internal static bool Reject;internal static Action<ProcessHookGroup> BeforeEnsure;
  public static ProcessHookResult EnsureProcessHooks(ProcessHookGroup g){LastGroup=g;BeforeEnsure?.Invoke(g);BeforeEnsure=null;return Reject?new ProcessHookResult(ProcessHookStatus.RejectedBeforeMutation,"Fixture refusal"):Registry.Ensure(g);}
 }
}
namespace Game.Systems.PartRestoration{
 internal static class PartRestorationUnitSys{
  internal const string ConsumerId="PartRestorationUnit",HarmonyId="jleas.partrestorationunit";
  internal static bool OwnsNanobotSystem(NanobotSys s,bool ready)=>false;
  internal static bool AcceptsNanobotLoad(NanobotSys s)=>false;
  internal static bool CanSaveNanobotState(NanobotSys s)=>false;
 }
 internal static class PartRestorationNanobotHauling{
  internal static bool BindingsAvailable=>true;
  internal static void BeginCoreTick(GameState s){}
  internal static bool BeforeCoreWork(NanobotHiveComp h)=>true;
  internal static void OnNanobotTick(NanobotSys s,long t){}
  internal static void OnTickProgress(GameState s,float f,long t){}
  internal static void Save(GameState s,ref ComponentData d){}
  internal static void Load(GameState s,ComponentData d){}
  internal static void Reset(GameState s){}
  internal static void DisableForSession(GameState s,Exception e,string op){}
 }
}
namespace KL.Utils{internal static class D{public static void Warn(string s){} public static void LogEx(Exception e,string s,params object[] a){}}}
