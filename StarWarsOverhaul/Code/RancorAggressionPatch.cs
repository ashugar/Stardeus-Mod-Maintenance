using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using Game.Components;
using Game.Systems.AI.Combat;
using HarmonyLib;

namespace Game.Systems.StarWarsOverhaul
{
  internal static class RancorAggressionPatch
  {
    internal static bool InstalledPattern { get; private set; }
    static readonly FieldInfo army=AccessTools.DeclaredField(typeof(CombatUnit),"Army");
    static readonly FieldInfo target=AccessTools.DeclaredField(typeof(CombatUnit),"AttackTarget");
    internal static void Validate(MethodBase original)=>Find(PatchProcessor.GetOriginalInstructions(original,new DynamicMethod("RancorTargetAudit",typeof(void),Type.EmptyTypes).GetILGenerator()),original);
    static int Find(IList<CodeInstruction> code,MethodBase original)
    {
      if(original.DeclaringType!=typeof(CombatUnit) || original.Name!="HandleAttackTarget" || !original.IsPrivate || original.IsStatic || original.GetParameters().Length!=0 || ((MethodInfo)original).ReturnType!=typeof(void)
        || original.GetMethodBody().ExceptionHandlingClauses.Count!=0 || code.Any(c=>c.blocks.Count!=0)) throw new InvalidOperationException("Rancor target retention contract changed");
      int found=-1,count=0;
      for(int i=0;i+5<code.Count;i++)
      {
        if(code[i].opcode!=OpCodes.Ldarg_0 || !code[i+1].LoadsField(target) || !code[i+2].LoadsField(army)
          || code[i+3].opcode!=OpCodes.Ldarg_0 || !code[i+4].LoadsField(army) || (code[i+5].opcode!=OpCodes.Beq && code[i+5].opcode!=OpCodes.Beq_S)) continue;
        if(Enumerable.Range(i+1,5).Any(j=>code[j].labels.Count!=0)) throw new InvalidOperationException("Rancor army comparison has an unexpected branch entry");
        // The nullable-army precondition immediately precedes the selected comparison.
        if(i<3 || code[i-3].opcode!=OpCodes.Ldarg_0 || !code[i-2].LoadsField(army) || (code[i-1].opcode!=OpCodes.Brfalse && code[i-1].opcode!=OpCodes.Brfalse_S)) continue;
        found=i+5; count++;
      }
      if(count!=1) throw new InvalidOperationException("Rancor same-army comparison matches="+count);
      return found;
    }
    internal static IEnumerable<CodeInstruction> Transpile(IEnumerable<CodeInstruction> instructions,MethodBase __originalMethod)
    {
      InstalledPattern=false; var code=instructions.ToList(); int seam=Find(code,__originalMethod);
      var result=new List<CodeInstruction>();
      for(int i=0;i<code.Count;i++)
      {
        if(i!=seam) { result.Add(code[i]); continue; }
        // Original [Army,Army] -> ceq [bool] -> load actor [bool,actor]
        // -> policy [bool] -> original true branch. No state or faction changes.
        result.Add(new CodeInstruction(OpCodes.Ceq));
        result.Add(new CodeInstruction(OpCodes.Ldarg_0));
        result.Add(new CodeInstruction(OpCodes.Call,AccessTools.DeclaredMethod(typeof(RancorAggressionPatch),nameof(SameArmy))));
        result.Add(new CodeInstruction(OpCodes.Brtrue,code[i].operand));
      }
      InstalledPattern=true; return result;
    }
    static bool SameArmy(bool native,CombatUnit actor)
    {
      if(!native) return false;
      if(!RancorHabitatSys.HasPair(actor,actor?.AttackTarget)) return native;
      try { return RancorHabitatSys.Encounters(actor?.Agent?.S)?.PairAllowed(actor,actor?.AttackTarget)!=true; }
      catch { return native; }
    }
  }
}

