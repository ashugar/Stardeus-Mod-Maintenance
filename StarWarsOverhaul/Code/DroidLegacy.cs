using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using Game.Data;
using Game.Research;
using Game.Utils;
using HarmonyLib;
using KL.Utils;
using Kind=AutoUtilitiesModFramework.FrameworkHookKind;

namespace Game.Systems.StarWarsOverhaul
{
  internal static class DroidLegacy
  {
    const string OriginalRobot="Research/Robotics/Robot", Root="Research/Robotics/SWO";
#if STARDEUS_1_0_OR_NEWER
    // Core folds several nodes into this one on load. The separate SWO save
    // entitlement must still come from the original Robot row or a saved grant.
    const string Robot="Research/Robotics/PartsImproved";
#else
    const string Robot=OriginalRobot;
#endif
    const string Medical=Root+"MedicalDroids", Transport=Root+"TransportDroids",
      Support=Root+"SupportDroids", Battle=Root+"BattleDroids", Advanced=Root+"AdvancedBattleDroids";
    static object hooks;
    static volatile bool ready, applied;
    static bool warned;
    static int robotHash;

    internal static bool IsRole(string id) =>
      id==Medical || id==Transport || id==Support || id==Battle || id==Advanced;

    // Never infer eligibility from a shared role alone. Protocol and 2-1B are new products.
    internal static string OriginalRole(string product)
    {
      switch(product)
      {
        case "Beings/AnalysisDroidGH701": case "Beings/MedicalAssistantFX701": return Medical;
        case "Beings/InventoryDroidAP501": case "Beings/KXSecurityDroid01":
        case "Beings/GNKPowerDroid01": return Transport;
        case "Beings/BDSeriesDroid01": case "Beings/WDDAdminmech01": return Support;
        case "Beings/B1BattleDroid01": case "Beings/B2SuperBattleDroid01": case "Beings/Droideka01": return Battle;
        case "Beings/IGSeriesDroid01": case "Beings/BXCommandoDroid01":
        case "Beings/ImperialDarkTrooper01": return Advanced;
        default: return null;
      }
    }

    static ResearchProgress CompletedRobot(GameState state)
    {
      if (!ready || !applied || ProcessHookLifecycle.RestartRequired || state?.Research==null ||
          !GameState.IsCurrent(state) || !StartingFactionSys.Legacy(state)) return null;
#if STARDEUS_1_0_OR_NEWER
      if (Game.Migrations.LegacyResearch.ResearchId(OriginalRobot)!=Robot) {
        Warn("Robot research migration changed");
        return null;
      }
#endif
      return state.Research.Progress.TryGetValue(robotHash,out var existing) &&
        existing?.Id==Robot && existing.InternalUnlocked && ReferenceEquals(existing.S,state) ? existing : null;
    }
    internal static bool Active(GameState state) => CompletedRobot(state)!=null;

    // Only the local prerequisite read feeding Core's InternalUnlocked check is redirected.
    // No progress record or shared definition is changed; every other prerequisite still runs.
    static ResearchProgress Resolve(ResearchProgress actual, ResearchTree tree, Def product)
    {
      if (actual==null || actual.InternalUnlocked || product==null || !IsRole(actual.Id) ||
          OriginalRole(product.Id)!=actual.Id || !ReferenceEquals(tree.S?.Research,tree) ||
          !ReferenceEquals(actual.S,tree.S)) return actual;
      try { return CompletedRobot(tree.S) ?? actual; }
      catch(Exception ex) { Warn(ex.Message); return actual; }
    }

    static void Warn(string reason)
    {
      if(warned) return;
      warned=true;
      ProcessHookLifecycle.SafeWarn("[StarWarsOverhaul] Legacy frame access unavailable; native requirements retained: "+reason);
    }

    internal static void Register()
    {
      ready=false;
      try {
        robotHash=Hashes.S(Robot);
        var method=AccessTools.DeclaredMethod(typeof(ResearchTree),"IsDefUnlocked",new[]{typeof(Def),typeof(bool)});
        if(method==null || method.IsStatic || method.ReturnType!=typeof(bool) ||
           Match(PatchProcessor.GetOriginalInstructions(method))<0) { Warn("IsDefUnlocked prerequisite flow changed"); return; }
        ready=ProcessHookLifecycle.Ensure(ref hooks,"DroidLegacy","StarWarsOverhaul.DroidLegacy",
          new MethodBase[]{method},new[]{AccessTools.DeclaredMethod(typeof(DroidLegacy),nameof(Insert))},new[]{Kind.Transpiler});
        if(ready) DroidTips.Register();
      } catch(Exception ex) { Warn(ex.GetBaseException().Message); }
    }

    static int Local(CodeInstruction op)
    {
      if(op.operand is LocalBuilder local) return local.LocalIndex;
      if(op.opcode==OpCodes.Stloc_0 || op.opcode==OpCodes.Ldloc_0) return 0;
      if(op.opcode==OpCodes.Stloc_1 || op.opcode==OpCodes.Ldloc_1) return 1;
      if(op.opcode==OpCodes.Stloc_2 || op.opcode==OpCodes.Ldloc_2) return 2;
      if(op.opcode==OpCodes.Stloc_3 || op.opcode==OpCodes.Ldloc_3) return 3;
      return op.operand is byte n ? n : -1;
    }

    internal static int Match(IEnumerable<CodeInstruction> source)
    {
      var code=source.ToList();
      var lookup=AccessTools.DeclaredMethod(typeof(ResearchTree),"GetAutoHash",new[]{typeof(string)});
      var research=AccessTools.DeclaredField(typeof(Def),"Researchable");
      var prerequisites=AccessTools.DeclaredField(typeof(Researchable),"Prerequisites");
      var completed=AccessTools.DeclaredField(typeof(ResearchProgress),"InternalUnlocked");
      if(lookup==null || lookup.IsStatic || lookup.ReturnType!=typeof(ResearchProgress) ||
          research?.FieldType!=typeof(Researchable) || prerequisites?.FieldType!=typeof(string[]) ||
          completed?.FieldType!=typeof(bool) || code.Count(x=>x.Calls(lookup))!=1 ||
          code.Count(x=>x.LoadsField(prerequisites))!=1 || code.Count(x=>x.LoadsField(completed))!=1) return -1;
      var ops=code.Where(x=>x.opcode!=OpCodes.Nop).ToList();
      int i=ops.FindIndex(x=>x.Calls(lookup)), p=ops.FindIndex(x=>x.LoadsField(prerequisites));
      bool pair(int store,int load) => ops[store].IsStloc() && ops[load].IsLdloc() &&
          Local(ops[store])>=0 && Local(ops[store])==Local(ops[load]);
      bool jump(int j,OpCode a,OpCode b) => (ops[j].opcode==a || ops[j].opcode==b) &&
          ops[j].operand is Label lab && ops[i+9].labels.Contains(lab);
      if(p<2 || i-6<=p+1 || i+9>=ops.Count || ops[p-2].opcode!=OpCodes.Ldarg_1 ||
          !ops[p-1].LoadsField(research) || !pair(p+1,i-6) || !ops[i-5].IsLdloc() ||
          ops[i-4].opcode!=OpCodes.Ldelem_Ref || !pair(i-3,i-1) || ops[i-2].opcode!=OpCodes.Ldarg_0 ||
          !pair(i+1,i+2) || !jump(i+3,OpCodes.Brfalse,OpCodes.Brfalse_S) ||
          !pair(i+1,i+4) || !ops[i+5].LoadsField(completed) || !jump(i+6,OpCodes.Brtrue,OpCodes.Brtrue_S) ||
          !ops[i+7].LoadsConstant(0) || ops[i+8].opcode!=OpCodes.Ret ||
          ops.Skip(i-5).Take(14).Any(x=>x.labels.Count!=0 || x.blocks.Count!=0)) return -1;
      return code.FindIndex(x=>x.Calls(lookup));
    }

    static IEnumerable<CodeInstruction> Insert(IEnumerable<CodeInstruction> instructions)
    {
      applied=false;
      var code=instructions.ToList();
      int i=Match(code);
      if(i<0) { Warn("expected exactly one prerequisite lookup in composed code"); return code; }
      code.InsertRange(i+1,new[]{new CodeInstruction(OpCodes.Ldarg_0),new CodeInstruction(OpCodes.Ldarg_1),
        new CodeInstruction(OpCodes.Call,AccessTools.DeclaredMethod(typeof(DroidLegacy),nameof(Resolve)))});
      applied=true;
      return code;
    }
  }
}
