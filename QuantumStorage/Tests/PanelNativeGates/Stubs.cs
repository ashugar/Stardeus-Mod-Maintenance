using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
namespace HarmonyLib { [AttributeUsage(AttributeTargets.Class)]class HarmonyPatch:Attribute{public HarmonyPatch(Type t,string n,Type[] p){}} [AttributeUsage(AttributeTargets.Method)]class HarmonyPrepare:Attribute{} static class AccessTools{public static MethodInfo DeclaredMethod(Type t,string n,Type[] a)=>t.GetMethod(n);}}
namespace Game.Constants{class MatType{public string NameT,IconId;public bool CarriesLots;}}
namespace Game.Data{}
namespace Game.Components{class MatStorageComp{public List<KeyValuePair<Game.Constants.MatType,int>> Items=new();public IEnumerable<KeyValuePair<Game.Constants.MatType,int>> SortedContents=>Items;}}
namespace Game.Utils{class Lifetime{public bool IsDisposed;public void OnDispose(Action a){}}static class Units{public static string Num(int n)=>n.ToString();}}
namespace KL.Utils{static class D{public static void Warn(string s){}public static void LogEx(Exception e,string s){}}}
namespace Game.Systems.UIUX{
class MatStorageTab{}
class Transform{public Transform parent;public int Index;public int GetSiblingIndex()=>Index;}
class Container:Transform{public WButtonIconText2[] Rows=Array.Empty<WButtonIconText2>();public bool TouchForbidden;public T[] GetComponentsInChildren<T>(bool active){if(TouchForbidden)throw new Exception("widget access forbidden");return Rows.Cast<T>().ToArray();}}
class WGroup{public Container Container=new();}
class WIconText{protected string lastText,lastIcon;}
class WButtonIconText2:WIconText{protected string lastText2;public bool IsDisposed;public int Writes;public Transform Parent{set=>transform.parent=value;}public Transform transform=new();public void Seed(string n,string i,string q){lastText=n;lastIcon=i;lastText2=q;}public void SetText2(string s){Writes++;lastText2=s;}public void SetSiblingIdx(int n){Writes++;transform.Index=n;}}
}
namespace Game.Systems.QuantumStorage.Relays{static class StorageRelaySys{public static bool IsRelay(Game.Components.MatStorageComp s)=>false;}}
namespace Game.Systems.QuantumStorage{
static class QuantumStorageNetworkSys{public static bool TryGetNode(Game.Components.MatStorageComp s,out object node){node=null;return true;}}
static class QuantumPanelDiagnostics{public static bool Enabled=>false;public static void Guard(string s){}public static void GuardException(string s,Exception e){}public static void Outcome(object t,string s){}public static void GuardRefusal(string s){}}
static class QuantumLifecycleStatus{public static void Report(string s){}}
class Result{public bool Accepted=true;public string Method="test",Predicate="test";}
static class MaterialPanelBehaviorContract{public static Result Validate(MethodInfo m)=>new();}
}
