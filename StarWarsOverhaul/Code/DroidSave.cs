using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using Game.Components;
using Game.Data;
using Game.Research;
using HarmonyLib;

namespace Game.Systems.StarWarsOverhaul
{
  internal sealed class DroidSave
  {
    const string Key="StarWarsOverhaulStartingFaction";
    const string Revision="DroidResearchRevision", Access="LegacyDroidManufacturing";
    const int Missing=int.MinValue;
    int decision=-1;
    int? unknownRevision, unknownAccess;
    internal bool Eligible => decision==1;
    internal void Clear() { decision=-1; unknownRevision=null; unknownAccess=null; }
    internal void NewWorld() { Clear(); decision=0; }

    internal static int Decide(bool validRecord,int revision,int saved,bool robotComplete,bool rolePresent)
    {
      if (!validRecord) return -1;
      if (revision==1) return saved==0 || saved==1 ? saved : -1;
      if (revision!=Missing || saved!=Missing || rolePresent) return -1;
      return robotComplete ? 1 : 0;
    }

    // SetData can run on a worker before system initialization. Keep only value
    // evidence keyed by the original component record until systems deserialize.
    sealed class Snapshot { internal bool Robot, Roles; internal WeakReference<GameState> World; }
    static readonly ConditionalWeakTable<ComponentData,Snapshot> pending=new ConditionalWeakTable<ComponentData,Snapshot>();
    static object hooks;
    static bool ready;
    internal static void Register()
    {
      ready=false;
      try {
        var method=AccessTools.DeclaredMethod(typeof(GameState),"SetData",new[]{typeof(GameStateData)});
        if(method==null || !Contract(method, PatchProcessor.GetOriginalInstructions(method))) {
          ProcessHookLifecycle.SafeWarn("[StarWarsOverhaul] SetData research flow changed. Legacy research detection unavailable.");
          return;
        }
        ready=ProcessHookLifecycle.Ensure(ref hooks,"DroidSave","StarWarsOverhaul.DroidSave",
          new MethodBase[]{method},new[]{AccessTools.DeclaredMethod(typeof(DroidSave),nameof(Capture))},new[]{true});
      } catch(Exception ex) {
        ProcessHookLifecycle.SafeWarn("[StarWarsOverhaul] Legacy research detection unavailable: "+ex.Message);
      }
    }

    internal static bool Contract(MethodInfo method, System.Collections.Generic.IEnumerable<CodeInstruction> instructions)
    {
      if(method==null || method.IsStatic || method.ReturnType!=typeof(void) ||
        method.DeclaringType!=typeof(GameState) || method.Name!="SetData" ||
        !method.GetParameters().Select(p=>p.ParameterType).SequenceEqual(new[]{typeof(GameStateData)})) return false;
      var load=AccessTools.DeclaredMethod(typeof(ResearchTree),"LoadProgress",new[]{typeof(List<ResearchProgress>)});
      var research=AccessTools.DeclaredField(typeof(GameState),"Research");
      var rows=AccessTools.DeclaredField(typeof(GameStateData),"Tree");
      if(load==null || load.IsStatic || load.ReturnType!=typeof(void) || research?.FieldType!=typeof(ResearchTree) ||
         rows?.FieldType!=typeof(List<ResearchProgress>)) return false;
      var ops=instructions.Where(op=>op.opcode!=OpCodes.Nop).ToArray();
      int i=Array.FindIndex(ops,op=>op.Calls(load));
      return i>=4 && ops.Count(op=>op.Calls(load))==1 && ops.Count(op=>op.LoadsField(rows))==1 &&
        ops[i-4].opcode==OpCodes.Ldarg_0 && ops[i-3].LoadsField(research) &&
        ops[i-2].opcode==OpCodes.Ldarg_1 && ops[i-1].LoadsField(rows);
    }

    static void Capture(GameState __instance,GameStateData __0)
    {
      try {
        if(!ready || ProcessHookLifecycle.RestartRequired || __0?.Systems?.Data==null ||
          !__0.Systems.Data.TryGetValue(Key,out var record) || record==null) return;
        pending.Remove(record);
        if(__0.Tree==null || __0.Tree.Count==0) return;
        var snapshot=new Snapshot { World=new WeakReference<GameState>(__instance) };
        bool seen=false;
        foreach(var row in __0.Tree) {
          if(string.IsNullOrEmpty(row?.Id)) return;
          if(row.Id=="Research/Robotics/Robot") {
            if(seen) return;
            seen=true;
            snapshot.Robot=row.InternalUnlocked;
          }
          if(DroidLegacy.IsRole(row.Id)) snapshot.Roles=true;
        }
        pending.Add(record,snapshot);
      } catch(Exception) { /* Restore handles missing evidence conservatively. */ }
    }

    internal void Restore(GameState state, ComponentData data)
    {
      Clear();
      if(data==null) return;
      var id=data.GetString("FactionId",null);
      bool valid=data.Component==Key && data.GetInt("Schema",0)==1 && id!=null && StartingFactionCatalog.ValidId(id)==id;
      if(data.TryGetInt(Revision,out int r)) unknownRevision=r;
      if(data.TryGetInt(Access,out int a)) unknownAccess=a;
      // Saving repairs an invalid faction record. Never let that repair activate a rejected grant.
      if(!valid && unknownRevision==1 && unknownAccess==1) unknownAccess=-1;
      bool captured=pending.TryGetValue(data,out var evidence);
      pending.Remove(data);
      bool raw=captured && evidence.World.TryGetTarget(out var world) && ReferenceEquals(world,state);
      if(unknownRevision.HasValue || unknownAccess.HasValue) {
        if(unknownRevision==1 && unknownAccess.HasValue)
          decision=Decide(valid,1,unknownAccess.Value,false,false);
      } else if(raw) decision=Decide(valid,Missing,Missing,evidence.Robot,evidence.Roles);
      if(decision<0) ProcessHookLifecycle.SafeWarn("[StarWarsOverhaul] Uncertain droid research history. Native research requirements retained.");
      else ProcessHookLifecycle.SafeInfo("[StarWarsOverhaul] Legacy droid manufacturing entitlement: "+Eligible);
    }

    internal void Save(ComponentData record)
    {
      // Do not silently downgrade future or malformed markers.
      if(decision<0 && (unknownRevision.HasValue || unknownAccess.HasValue)) {
        if(unknownRevision.HasValue) record.SetInt(Revision,unknownRevision.Value);
        if(unknownAccess.HasValue) record.SetInt(Access,unknownAccess.Value);
        return;
      }
      record.SetInt(Revision,1);
      record.SetInt(Access,decision);
    }
  }
}
