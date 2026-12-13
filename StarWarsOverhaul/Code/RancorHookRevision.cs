using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;

namespace Game.Systems.StarWarsOverhaul
{
  // Code metadata only. Never cache world, actor, room or foreign policy results.
  // Validated Harmony publishes new serialized arrays for normal patch changes.
  internal sealed class RancorHookRevision<T>
  {
    readonly object gate = new object();
    Dictionary<MethodBase, byte[]> registry;
    MethodBase[] targets;
    byte[][] snapshot;
    T cached;
    bool hasSnapshot;
    long epoch;
    internal bool FastAvailable { get { lock(gate) return registry != null; } }

    internal void Reset()
    {
      lock(gate) { ++epoch; registry=null; targets=null; snapshot=null; cached=default(T); hasSnapshot=false; }
    }
    internal void Initialize(IEnumerable<MethodBase> methods)
    {
      Reset();
      long revision; lock(gate) revision=epoch;
      var selected=methods?.Where(m=>m!=null).Distinct().ToArray();
      var table=selected!=null && selected.Length!=0 ? ReviewedRegistry() : null;
      lock(gate) if(epoch==revision) { targets=selected; registry=table; }
    }
    static Dictionary<MethodBase,byte[]> ReviewedRegistry() => HarmonyRegistryContract.Get();
    static bool Same(Dictionary<MethodBase,byte[]> table,MethodBase[] methods,byte[][] values)
    {
      lock(table) for(int i=0;i<methods.Length;i++)
      { table.TryGetValue(methods[i],out var current); if(!ReferenceEquals(current,values[i])) return false; }
      return true;
    }
    static byte[][] Capture(Dictionary<MethodBase,byte[]> table,MethodBase[] methods)
    {
      var values=new byte[methods.Length][];
      lock(table) for(int i=0;i<methods.Length;i++) table.TryGetValue(methods[i],out values[i]);
      return values;
    }
    // false is an observation failure; a successfully observed null is distinct.
    internal bool TryRead(Func<T> strict,out T result)
    {
      result=default(T);
      Dictionary<MethodBase,byte[]> table; MethodBase[] methods; byte[][] before=null; long revision;
      lock(gate)
      {
        table=registry; methods=targets; revision=epoch;
        if(table!=null && methods!=null)
        {
          try
          {
            if(hasSnapshot && Same(table,methods,snapshot)) { result=cached; return true; }
            before=Capture(table,methods);
          }
          catch { registry=null; snapshot=null; cached=default(T); hasSnapshot=false; ++epoch; return false; }
        }
      }
      T observed;
      // Native Harmony may take its own locks; no cache/registry lock is held here.
      try { observed=strict(); } catch { return false; }
      lock(gate)
      {
        if(epoch!=revision || !ReferenceEquals(registry,table) || !ReferenceEquals(targets,methods)) return false;
        if(table==null || methods==null) { result=observed; return true; }
        try
        {
          if(!Same(table,methods,before)) { snapshot=null; cached=default(T); hasSnapshot=false; return false; }
          snapshot=before; cached=observed; hasSnapshot=true; result=observed; return true;
        }
        catch { registry=null; snapshot=null; cached=default(T); hasSnapshot=false; ++epoch; return false; }
      }
    }
  }
}
