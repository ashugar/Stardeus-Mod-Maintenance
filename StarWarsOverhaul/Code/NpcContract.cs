using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using Game.CodeGen;
using Game.Data;
using Game.Data.Factions;
using Game.Procgen;
using Game.Systems.AI.Combat;
using Game.Systems.Creatures;
using Game.Systems.Diplomacy;
using Game.Systems.Items;
using Game.Systems.Ships;
using Game.Systems.Story;
using HarmonyLib;
using KL.Randomness;
using UnityEngine;
using Pool = System.Collections.Generic.Dictionary<Game.Systems.Creatures.Species,float>;

namespace Game.Systems.StarWarsOverhaul
{
  // The shared selector also serves gifts and scripted events. Only these three
  // call sites may redirect their organic portion, never the friendly branch.
  internal static class NpcContract
  {
    static MethodInfo Method(Type type,string name,Type result,bool shared,params Type[] args)
    {
      var m=AccessTools.DeclaredMethod(type,name,args);
      if(m==null || m.DeclaringType!=type || m.IsStatic!=shared || m.IsGenericMethod ||
         m.ReturnType!=result || !m.GetParameters().Select(p=>p.ParameterType).SequenceEqual(args))
        throw new MissingMethodException(type.FullName,name);
      return m;
    }

    internal static MethodInfo Selector() => Method(typeof(RaiderSpecies),"WeightedFor",typeof(void),true,
      typeof(FactionDef),typeof(int),typeof(bool),typeof(Pool),typeof(HashSet<Species>));

    internal static MethodInfo[] Targets() => new[]{
      Method(typeof(RaiderPicker),"FillPools",typeof(void),false),
      Method(typeof(BaseDerelictShipStoryEvent),"AddCombatCrewRemnantsStage",typeof(void),false,
        typeof(ShipFactory),typeof(Rng)),
      Method(typeof(DerelictShipWithSurvivorsStoryEvent),"AddPostLootStages",typeof(void),false,
        typeof(ShipFactory),typeof(Rng))
    };

    static bool Field(CodeInstruction op,Type type,string name,Type fieldType,bool shared=false)
    {
      var f=AccessTools.DeclaredField(type,name);
      return f!=null && f.FieldType==fieldType && f.IsStatic==shared &&
        op.opcode==(shared?OpCodes.Ldsfld:OpCodes.Ldfld) && Equals(op.operand,f);
    }
    static bool State(CodeInstruction op) => Field(op,typeof(A),"S",typeof(GameState),true);

    static int Slot(CodeInstruction op)
    {
      var c=op.opcode;
      if(c==OpCodes.Ldloc_0 || c==OpCodes.Stloc_0)return 0;
      if(c==OpCodes.Ldloc_1 || c==OpCodes.Stloc_1)return 1;
      if(c==OpCodes.Ldloc_2 || c==OpCodes.Stloc_2)return 2;
      if(c==OpCodes.Ldloc_3 || c==OpCodes.Stloc_3)return 3;
      if(op.operand is LocalVariableInfo v)return v.LocalIndex;
      if(op.operand is byte b)return b;
      if(op.operand is int i)return i;
      return -1;
    }
    static bool Load(CodeInstruction op,int n) => n>=0 && op.IsLdloc() && Slot(op)==n;
    static bool Store(CodeInstruction op,int n) => n>=0 && op.IsStloc() && Slot(op)==n;
    static bool Jump(CodeInstruction op,OpCode small,OpCode wide,CodeInstruction to) =>
      (op.opcode==small || op.opcode==wide) && op.operand is Label l && to.labels.Contains(l);
    static bool False(CodeInstruction op,CodeInstruction to) => Jump(op,OpCodes.Brfalse_S,OpCodes.Brfalse,to);
    static bool True(CodeInstruction op,CodeInstruction to) => Jump(op,OpCodes.Brtrue_S,OpCodes.Brtrue,to);
    static bool Go(CodeInstruction op,CodeInstruction to) => Jump(op,OpCodes.Br_S,OpCodes.Br,to);
    static bool Scalar(CodeInstruction op,float value) =>
      op.opcode==OpCodes.Ldc_R4 && op.operand is float f && f==value;
    static int Only(CodeInstruction[] c,MethodInfo method)
    {
      int found=Array.FindIndex(c,x=>x.Calls(method));
      return found>=0 && !c.Skip(found+1).Any(x=>x.Calls(method)) ? found : -1;
    }

    internal static bool Matches(MethodBase target,CodeInstruction[] code)
    {
      if(target==null || code==null || code.Any(x=>x==null || x.blocks.Count!=0 ||
         (x.opcode==OpCodes.Nop && x.labels.Count!=0)))return false;
      var c=code.Where(x=>x.opcode!=OpCodes.Nop).ToArray();
      var selector=Selector();
      if(Equals(target,selector))return PoolContract(c);
      var targets=Targets();
      int at=Only(c,selector);
      if(at<10 || c[at].opcode!=OpCodes.Call)return false;
      if(Equals(target,targets[0]))return Raid(c,at);
      if(!Equals(target,targets[1]) && !Equals(target,targets[2]))return false;
      return Derelict(c,at,Equals(target,targets[1]));
    }

    // Core must still clear the output, pass through tier, flight and exclusion
    // arguments, and put exactly the AI complement into the Human entry.
    static bool PoolContract(CodeInstruction[] c)
    {
      var clear=Method(typeof(Pool),"Clear",typeof(void),false);
      var clamp=Method(typeof(Mathf),"Clamp01",typeof(float),true,typeof(float));
      var bots=Method(typeof(RaiderSpecies),"AddBots",typeof(void),true,
        typeof(int),typeof(bool),typeof(float),typeof(Pool),typeof(HashSet<Species>));
      var get=Method(typeof(Species),"Get",typeof(Species),true,typeof(int));
      var put=Method(typeof(Pool),"set_Item",typeof(void),false,typeof(Species),typeof(float));
      int a=Only(c,clamp), b=Only(c,bots), w=Only(c,put);
      if(a<8 || b-a!=10 || w-b!=10 || w+1>=c.Length || Only(c,clear)!=a-7 ||
         Only(c,get)!=w-4 || c.Count(x=>x.opcode==OpCodes.Ret)!=1 ||
         c.Count(x=>x.opcode.FlowControl==FlowControl.Branch ||
                    x.opcode.FlowControl==FlowControl.Cond_Branch)!=4)return false;
      int ai=Slot(c[a+1]);
      return c[a-8].IsLdarg(3) && c[a-6].IsLdarg(0) && True(c[a-5],c[a-2]) &&
        Scalar(c[a-4],0) && Go(c[a-3],c[a]) && c[a-2].IsLdarg(0) &&
        Field(c[a-1],typeof(FactionDef),"AI",typeof(float)) && Store(c[a+1],ai) &&
        Load(c[a+2],ai) && Scalar(c[a+3],0) &&
        Jump(c[a+4],OpCodes.Ble_Un_S,OpCodes.Ble_Un,c[b+1]) &&
        c[b-5].IsLdarg(1) && c[b-4].IsLdarg(2) && Load(c[b-3],ai) &&
        c[b-2].IsLdarg(3) && c[b-1].IsLdarg(4) && Load(c[b+1],ai) &&
        Scalar(c[b+2],1) && Jump(c[b+3],OpCodes.Bge_Un_S,OpCodes.Bge_Un,c[w+1]) &&
        c[w-6].IsLdarg(3) && c[w-5].LoadsConstant(SpeciesIdH.Human) &&
        Scalar(c[w-3],1) && Load(c[w-2],ai) && c[w-1].opcode==OpCodes.Sub &&
        c[w+1].opcode==OpCodes.Ret;
    }

    static bool Raid(CodeInstruction[] c,int at)
    {
      bool Input(int distance,string name,Type type) =>
        c[at-distance-1].IsLdarg(0) && Field(c[at-distance],typeof(RaiderPicker),name,type);
#if STARDEUS_1_0_OR_NEWER
      // The fractional gearTier feeds Core's per-draw tier roll. Follow the
      // current integer on every pool refill without re-rolling or rounding it.
      return Input(9,"faction",typeof(FactionDef)) && Input(7,"raiderTier",typeof(int)) &&
#else
      return Input(9,"faction",typeof(FactionDef)) && Input(7,"gearTier",typeof(int)) &&
#endif
        Input(5,"forceFlyingOnly",typeof(bool)) && Input(3,"speciesPool",typeof(Pool)) &&
        Input(1,"leftPool",typeof(HashSet<Species>)) &&
        !c.Skip(at-9).Take(10).Any(x=>x.labels.Count!=0);
    }

    static bool Derelict(CodeInstruction[] c,int at,bool combat)
    {
      var hostile=Method(typeof(DiplomacySys),"IsHostileTowardsPlayer",typeof(bool),false,typeof(FactionDef));
      var tier=Method(typeof(RaiderSpecies),"CurrentGearTier",typeof(int),true,typeof(GameState),typeof(FactionDef));
      var friendly=Method(typeof(SurvivorSpecies),"WeightedFor",typeof(Pool),true,typeof(GameState),typeof(FactionDef));
      int h=Only(c,hostile);
      if(h<4 || h>=at-10 || at+6>=c.Length || Only(c,tier)!=at-4 || Only(c,friendly)!=at+4)return false;
      int fac=Slot(c[h-1]), pool=Slot(c[at-8]);
      if(!State(c[h-4]) || !Field(c[h-3],typeof(GameState),"Sys",typeof(GameSystems)) ||
         !Field(c[h-2],typeof(GameSystems),"Diplomacy",typeof(DiplomacySys)) ||
         !Load(c[h-1],fac) || !False(c[at-10],c[at+2]) ||
         c[at-9].opcode!=OpCodes.Newobj || !Equals(c[at-9].operand,typeof(Pool).GetConstructor(Type.EmptyTypes)) ||
         !Store(c[at-8],pool) || !Load(c[at-7],fac) || !State(c[at-6]) || !Load(c[at-5],fac) ||
         !c[at-3].LoadsConstant(0) || !Load(c[at-2],pool) || c[at-1].opcode!=OpCodes.Ldnull ||
         !Go(c[at+1],c[at+6]) || !State(c[at+2]) || !Load(c[at+3],fac) || !Store(c[at+5],pool) ||
         c.Skip(at-10).Take(12).Any(x=>x.labels.Count!=0) ||
         c.Skip(h+1).Take(at-h-1).Any(x=>Store(x,fac)))return false;
      if(!combat) {
        int flag=Slot(c[h+1]);
        var enabled=Method(typeof(A),"get_IsCombatOn",typeof(bool),true);
        if(at-h!=18 || !Store(c[h+1],flag) || !Load(c[h+2],flag) || !False(c[h+3],c[at-11]) ||
           !c[h+4].Calls(enabled) || !True(c[h+5],c[at-11]) || c[h+6].opcode!=OpCodes.Ret ||
           !Load(c[at-11],flag))return false;
      } else {
        // Defeated combat crews count as hostile even after diplomacy changes.
        if(h<8 || !Field(c[h-8],typeof(NPCShip),"State",typeof(ShipStateFlags)) ||
           !c[h-7].LoadsConstant((int)ShipStateFlags.DefeatedByPlayer) || c[h-6].opcode!=OpCodes.And ||
           !True(c[h-5],c[h+2]) || !Go(c[h+1],c[h+3]) || !c[h+2].LoadsConstant(1) ||
           c[at-11].opcode!=OpCodes.Dup || !KeepsFlag(c,h+3,at-11))return false;
      }

      var types=new List<Type>{typeof(int),typeof(Pool),typeof(Dictionary<GenItemFlags,float>),typeof(FactionDef)};
      if(combat)types.Add(typeof(bool));
      types.Add(typeof(ColonyRole));
      var ctor=(combat?typeof(CombatDerelictCrewGenStage):typeof(RandomBeingGenStage)).GetConstructor(types.ToArray());
      if(ctor==null)return false;
      int n=Array.FindIndex(c,x=>x.opcode==OpCodes.Newobj && Equals(x.operand,ctor));
      int read=n-(combat?5:8);
      return read>at+5 && Load(c[read],pool) && Load(c[read+2],fac) &&
        !c.Skip(at+6).Take(read-at-6).Any(x=>Store(x,pool) || Store(x,fac));
    }

    // The compiler leaves hostility on the stack while computing crew count.
    // Track both paths through the optional curve initialization, ignoring the
    // curve contents. No instruction may consume the pending condition.
    static bool KeepsFlag(CodeInstruction[] c,int first,int end)
    {
      var heights=new Dictionary<int,int>{{first,0}};
      for(int i=first;i<end;i++) {
        if(!heights.TryGetValue(i,out int height))return false;
        var op=c[i];
        if(op.operand is MethodInfo m && (op.opcode==OpCodes.Call || op.opcode==OpCodes.Callvirt)) {
          height-=m.GetParameters().Length+(m.IsStatic?0:1);
          if(height<0)return false;
          if(m.ReturnType!=typeof(void))height++;
        } else {
          switch(op.opcode.StackBehaviourPop) {
            case StackBehaviour.Pop0:break;
            case StackBehaviour.Pop1:case StackBehaviour.Popi:case StackBehaviour.Popref:height--;break;
            case StackBehaviour.Popref_pop1:case StackBehaviour.Popref_popi:height-=2;break;
            default:return false;
          }
          if(height<0)return false;
          switch(op.opcode.StackBehaviourPush) {
            case StackBehaviour.Push0:break;
            case StackBehaviour.Push1:case StackBehaviour.Pushi:case StackBehaviour.Pushref:
            case StackBehaviour.Pushr4:case StackBehaviour.Pushr8:height++;break;
            default:return false;
          }
        }
        if(op.opcode.FlowControl==FlowControl.Cond_Branch) {
          if(!(op.operand is Label label))return false;
          int destination=Array.FindIndex(c,x=>x.labels.Contains(label));
          if(destination<=i || destination>end || !Merge(destination,height))return false;
        } else if(op.opcode.FlowControl!=FlowControl.Next && op.opcode.FlowControl!=FlowControl.Call)return false;
        if(!Merge(i+1,height))return false;
      }
      return heights.TryGetValue(end,out int final) && final==0;

      bool Merge(int index,int count) {
        if(heights.TryGetValue(index,out int existing))return existing==count;
        heights[index]=count;
        return true;
      }
    }
  }
}