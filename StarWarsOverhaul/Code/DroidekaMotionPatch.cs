using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using Game.Systems.Motion;
using HarmonyLib;
using UnityEngine;

namespace Game.Systems.StarWarsOverhaul
{
  internal static class DroidekaMotionPatch
  {
    internal static bool InstalledPattern { get; private set; }
    private static readonly MethodInfo move = AccessTools.DeclaredMethod(typeof(Vector2),"MoveTowards",new[]{typeof(Vector2),typeof(Vector2),typeof(float)});
    private static readonly MethodInfo distance = AccessTools.DeclaredMethod(typeof(Vector2),"Distance",new[]{typeof(Vector2),typeof(Vector2)});
    private static readonly MethodInfo teleport = AccessTools.DeclaredMethod(typeof(MotionControl),"TeleportTo",new[]{typeof(Vector2)});
    private static readonly MethodInfo animate = AccessTools.DeclaredMethod(typeof(MotionControl),"Animate",new[]{typeof(float)});
    private static readonly MethodInfo reached = AccessTools.DeclaredMethod(typeof(MotionSys),"HasReachedNextNode",new[]{typeof(MotionControl)});
    private static readonly FieldInfo exact = AccessTools.DeclaredField(typeof(Position),"Exact");
    private static readonly FieldInfo next = AccessTools.DeclaredField(typeof(Position),"Next");
    private static readonly FieldInfo position = AccessTools.DeclaredField(typeof(MotionControl),"Position");
    private static readonly FieldInfo animated = AccessTools.DeclaredField(typeof(MotionControl),"IsAnimated");

    internal static void ValidateOriginal(MethodBase original)
    {
      FindSeam(PatchProcessor.GetOriginalInstructions(original),original);
    }
    internal static IEnumerable<CodeInstruction> Transpile(IEnumerable<CodeInstruction> instructions,MethodBase __originalMethod)
    {
      InstalledPattern=false;
      var output=Rewrite(instructions.ToList(),__originalMethod);
      InstalledPattern=true;
      return output;
    }
    internal static List<CodeInstruction> Rewrite(IList<CodeInstruction> instructions,MethodBase original)
    {
      var start=FindSeam(instructions,original);
      var result=new List<CodeInstruction>(instructions.Count+5);
      for(var i=0;i<instructions.Count;i++)
      {
        result.Add(instructions[i]);
        if(i==start+14)
        {
          // Keep every original label/block on its original instruction. Branches entering
          // the native successor deliberately bypass this ordinary-fall-through observer.
          result.Add(new CodeInstruction(OpCodes.Ldarg_2));
          result.Add(new CodeInstruction(instructions[start+19].opcode,instructions[start+19].operand));
          result.Add(new CodeInstruction(OpCodes.Call,AccessTools.DeclaredMethod(typeof(DroidekaHooks),nameof(DroidekaHooks.AfterOrdinaryMove),new[]{typeof(MotionControl),typeof(float)})));
        }
        if(i==start+20)
        {
          result.Add(new CodeInstruction(OpCodes.Ldarg_2));
          result.Add(new CodeInstruction(OpCodes.Call,AccessTools.DeclaredMethod(typeof(DroidekaHooks),nameof(DroidekaHooks.AfterNativeAnimation),new[]{typeof(MotionControl)})));
        }
      }
      return result;
    }
    private static int FindSeam(IList<CodeInstruction> code,MethodBase original)
    {
      var args=original?.GetParameters();
      if(original?.DeclaringType!=typeof(MotionSys) || original.Name!="UpdateMotion" || original.IsStatic || !original.IsPrivate
        || !(original is MethodInfo method) || method.ReturnType!=typeof(bool) || args.Length!=3
        || args[0].ParameterType!=typeof(float) || args[1].ParameterType!=typeof(MotionControl) || args[2].ParameterType!=typeof(int).MakeByRefType())
        throw new InvalidOperationException("Droideka ordinary motion target contract changed");
      var body=original.GetMethodBody();
      if(body==null || body.ExceptionHandlingClauses.Count!=0 || code.Any(i=>i.blocks.Count!=0))
        throw new InvalidOperationException("Droideka ordinary motion exception-region contract changed");
      var found=-1; var matches=0;
      for(var i=0;i+23<code.Count;i++)
      {
        var p=Local(code[i],false); var max=Local(code[i+4],false); var v=Local(code[i+6],true); var d=Local(code[i+11],true);
        if(p<0 || max<0 || v<0 || d<0 || max==d || v==p || !Type(body,p,typeof(Position)) || !Type(body,max,typeof(float))
          || !Type(body,v,typeof(Vector2)) || !Type(body,d,typeof(float))) continue;
        if(!Field(code[i+1],exact) || Local(code[i+2],false)!=p || !Field(code[i+3],next)
          || !Call(code[i+5],move,false) || Local(code[i+7],false)!=p || !Field(code[i+8],exact)
          || Local(code[i+9],false)!=v || !Call(code[i+10],distance,false)
          || code[i+12].opcode!=OpCodes.Ldarg_2 || Local(code[i+13],false)!=v || !Call(code[i+14],teleport,true)
          || code[i+15].opcode!=OpCodes.Ldarg_2 || !Field(code[i+16],animated)
          || (code[i+17].opcode!=OpCodes.Brfalse && code[i+17].opcode!=OpCodes.Brfalse_S)
          || code[i+18].opcode!=OpCodes.Ldarg_2 || Local(code[i+19],false)!=d || !Call(code[i+20],animate,true)
          || code[i+21].opcode!=OpCodes.Ldarg_0 || code[i+22].opcode!=OpCodes.Ldarg_2 || !Call(code[i+23],reached,false)) continue;
        if(!(code[i+17].operand is Label target) || !code[i+21].labels.Contains(target)) continue;
        // Prove that the position local comes from this same mov argument, with no later
        // reassignment before the matched native position/distance calculation.
        var assign=-1; var assignments=0;
        for(var j=0;j<i;j++) if(Local(code[j],true)==p)
        {
          assignments++; if(j>=2 && code[j-2].opcode==OpCodes.Ldarg_2 && Field(code[j-1],position)) assign=j;
        }
        if(assignments!=1 || assign<0) continue;
        bool interiorLabel=false;
        for(var j=1;j<=20;j++) if(j!=15 && code[i+j].labels.Count!=0) { interiorLabel=true; break; }
        if(interiorLabel) continue;
        found=i; matches++;
      }
      if(matches!=1) throw new InvalidOperationException("Droideka ordinary motion sequence count="+matches+"; expected exactly one verified distance/TeleportTo/IsAnimated/Animate sequence");
      return found;
    }
    private static bool Type(MethodBody body,int index,System.Type expected) => index>=0 && index<body.LocalVariables.Count && body.LocalVariables[index].LocalType==expected;
    private static bool Field(CodeInstruction instruction,FieldInfo field) => field!=null && instruction.opcode==OpCodes.Ldfld && Equals(instruction.operand,field);
    private static bool Call(CodeInstruction instruction,MethodInfo method,bool virt) => method!=null && instruction.opcode==(virt?OpCodes.Callvirt:OpCodes.Call) && Equals(instruction.operand,method);
    private static int Local(CodeInstruction instruction,bool store)
    {
      var op=instruction.opcode;
      if(op==(store?OpCodes.Stloc_0:OpCodes.Ldloc_0)) return 0;
      if(op==(store?OpCodes.Stloc_1:OpCodes.Ldloc_1)) return 1;
      if(op==(store?OpCodes.Stloc_2:OpCodes.Ldloc_2)) return 2;
      if(op==(store?OpCodes.Stloc_3:OpCodes.Ldloc_3)) return 3;
      if(op!=(store?OpCodes.Stloc:OpCodes.Ldloc) && op!=(store?OpCodes.Stloc_S:OpCodes.Ldloc_S)) return -1;
      if(instruction.operand is LocalBuilder local) return local.LocalIndex;
      if(instruction.operand is LocalVariableInfo info) return info.LocalIndex;
      if(instruction.operand is byte b) return b;
      if(instruction.operand is int i) return i;
      return -1;
    }
  }
}
