using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using Game.Data;
using Game.Systems.Creatures;
using Game.Systems.Items;
using Game.Systems.Mental;
using Game.Systems.Traits;
using HarmonyLib;

namespace Game.Systems.StarWarsOverhaul
{
  // Verify the two optional BetterItem selectors without executing foreign code.
  // Scores are opaque. Only the peer owns the calculation and its settings.
  internal static class EquipmentPeer
  {
    const string Traits = "ExpandedTraitsMod.Runtime.Bootstrap";
    const string Mood = "TraitAndClothingCompatibility.Notifications";
    static readonly Dictionary<MethodInfo,string> accepted = new Dictionary<MethodInfo,string>();
    internal static bool Matches(Patch patch, bool mood)
    {
      if (patch.owner != (mood ? Mood : Traits) || patch.priority != 400 ||
          patch.after?.Length != 0 || patch.before?.Length != (mood ? 1 : 0) ||
          (mood && patch.before[0] != Traits)) return false;
      lock (accepted) return accepted.TryGetValue(patch.PatchMethod, out var owner) && owner == patch.owner;
    }
    internal static void Prepare(MethodInfo m)
    {
      var assembly = m.Module.Assembly.GetName().Name;
      bool mood = assembly == "TraitAndClothingCompatibility";
      if (!mood && assembly != "ExpandedTraitsMod") return;
      lock (accepted)
      {
        if (accepted.ContainsKey(m)) return;
        accepted.Add(m,null);
        try
        {
          Require(m.DeclaringType?.FullName == assembly + (mood ? ".MoodFirstEquipmentPatch" : ".MinimalistEquipmentPatch") &&
            m.Name == "Prefix" && m.IsStatic && !m.IsGenericMethod && m.ReturnType == typeof(bool) &&
            m.GetParameters().Select(p=>p.Name).SequenceEqual(new[]{"__instance","a","b","__result"}) &&
            Args(m,typeof(InventoryItemSlot),typeof(ObjData),typeof(ObjData),typeof(ObjData).MakeByRefType()),"prefix signature");
          new Analysis(m,mood).Verify();
          accepted[m] = mood ? Mood : Traits;
          ProcessHookLifecycle.SafeInfo("[StarWarsOverhaul] BetterItem selector verified: "+m.DeclaringType.FullName);
        }
        catch(Exception e)
        {
          ProcessHookLifecycle.SafeWarn("[StarWarsOverhaul] BetterItem rejected "+assembly+": "+e.Message);
        }
      }
    }
    static bool Args(MethodBase m, params Type[] types) =>
      m.GetParameters().All(p=>!p.IsOut && !p.IsIn) && m.GetParameters().Select(p=>p.ParameterType).SequenceEqual(types);
    static void Require(bool ok,string reason)
    {
      if(!ok)throw new InvalidOperationException(reason);
    }
    sealed class Instruction
    {
      internal string Op;
      internal int Value;
      internal MemberInfo Member;
    }
    static readonly Dictionary<short,OpCode> ops = typeof(OpCodes).GetFields(BindingFlags.Public|BindingFlags.Static)
      .Where(f=>f.FieldType==typeof(OpCode)).Select(f=>(OpCode)f.GetValue(null)).GroupBy(x=>x.Value).ToDictionary(g=>g.Key,g=>g.First());

    static List<Instruction> Read(MethodInfo m,MethodBody body)
    {
      var code=new List<Instruction>();
      var labels=new Dictionary<int,int>();
      var jumps=new List<Instruction>();
      using(var r=new BinaryReader(new MemoryStream(body.GetILAsByteArray())))
      {
        var stream=r.BaseStream;
        while(stream.Position<stream.Length)
        {
          Require(code.Count<1024,"excessive selector complexity");
          labels.Add((int)stream.Position,code.Count);
          int value=r.ReadByte();
          if(value==254)value=0xfe00|r.ReadByte();
          var op=ops[unchecked((short)value)];
          var line=new Instruction{Op=op.Name};
          switch(op.OperandType)
          {
            case OperandType.InlineNone:break;
            case OperandType.ShortInlineVar:line.Value=r.ReadByte();break;
            case OperandType.InlineVar:line.Value=r.ReadUInt16();break;
            case OperandType.ShortInlineI:line.Value=r.ReadSByte();break;
            case OperandType.InlineI:line.Value=r.ReadInt32();break;
            case OperandType.InlineString:r.ReadInt32();break;
            case OperandType.InlineField:case OperandType.InlineType:case OperandType.InlineMethod:
              line.Member=m.Module.ResolveMember(r.ReadInt32());break;
            case OperandType.InlineBrTarget:case OperandType.ShortInlineBrTarget:
              int delta=op.OperandType==OperandType.InlineBrTarget?r.ReadInt32():r.ReadSByte();
              Require(delta>=0,"unsupported backward edge");
              line.Value=checked((int)stream.Position+delta); jumps.Add(line);break;
            default:throw new InvalidOperationException("unsupported operand "+op.Name);
          }
          if(line.Op.EndsWith(".s",StringComparison.Ordinal))line.Op=line.Op.Substring(0,line.Op.Length-2);
          foreach(var prefix in new[]{"ldarg","ldloc","stloc","ldc.i4"})
            if(line.Op.StartsWith(prefix+".",StringComparison.Ordinal))
            {
              line.Value=int.Parse(line.Op.Substring(prefix.Length+1));
              line.Op=prefix;
            }
          code.Add(line);
        }
      }
      foreach(var jump in jumps)jump.Value=labels[jump.Value];
      return code;
    }

    enum V { Null, Slot, A, B, Result, Inventory, Owner, Mind, Traits, TraitId, SlotType, Being,
      State, System, ScoreA, ScoreB, False, True, Definition, Detail, Array, Local }
    sealed class Analysis
    {
      readonly List<Instruction> code;
      readonly MethodInfo prefix;
      readonly bool mood;
      readonly V[] locals;
      readonly Stack<V> stack=new Stack<V>();
      int address, order, mask, scores;
      V written;
      internal Analysis(MethodInfo m,bool isMood)
      {
        prefix=m; mood=isMood;
        var body=m.GetMethodBody();
        Require(body!=null && body.ExceptionHandlingClauses.Count==0 && body.LocalVariables.Count<128,"selector body");
        locals=new V[body.LocalVariables.Count];
        code=Read(m,body);
      }
      // Enumerate every relevant guard and signed score ordering. No real inventory,
      // actor, ranking routine, mood evaluator or diagnostic callback is invoked.
      // Input bits: slot, inventory, owner, Mind/Worn, Traits/active system,
      // Minimalist/managed, candidate A, candidate B, slot type, Def/Being.
      bool Has(int bit)=>(mask & bit)!=0;
      V Slot=>Has(1)?V.Slot:V.Null;
      V Owner=>Has(1) && Has(2) && Has(4)?V.Owner:V.Null;
      bool Managed=>(!mood || (Has(256) && Has(512))) && Owner!=V.Null && Has(8) && Has(16) && Has(32);
      bool Eligible=>Managed && Has(64) && Has(128);
      internal void Verify()
      {
        for(mask=0;mask<1024;mask++)
          for(order=-1;order<=1;order++)Run();
      }
      void Expect(V value)=>Require(stack.Pop()==value,"operand provenance: "+value);
      void Test(bool condition)=>stack.Push(condition?V.True:V.False);
      bool Truth()
      {
        var v=stack.Pop();
        Require(v!=V.ScoreA && v!=V.ScoreB && v!=V.Detail && v!=V.Local && v!=V.Result,"unsupported guard");
        return v!=V.False && v!=V.Null;
      }
      int Compare()
      {
        V right=stack.Pop(),left=stack.Pop();
        if(left==V.ScoreA && right==V.ScoreB)return order;
        if(left==V.ScoreB && right==V.ScoreA)return -order;
        Require((left==V.False||left==V.True) && (right==V.False||right==V.True),"unsupported comparison");
        return (int)left-(int)right;
      }
      void Run()
      {
        Array.Clear(locals,0,locals.Length);stack.Clear();written=V.Null;scores=0;address=-1;
        int pc=0;
        while(pc<code.Count)
        {
          var i=code[pc++];int k=i.Value;
          switch(i.Op)
          {
            case "nop":break;
            case "ldarg":
              Require(k>=0 && k<4,"argument");
              stack.Push(k==0?Slot:k==1?(Has(64)?V.A:V.Null):k==2?(Has(128)?V.B:V.Null):V.Result);break;
            case "ldloc":stack.Push(locals[k]);break;
            case "stloc":locals[k]=stack.Pop();Require(locals[k]!=V.Local,"address escape");break;
            case "ldloca":Require(!stack.Contains(V.Local),"ambiguous address");address=k;stack.Push(V.Local);break;
            case "initobj":Expect(V.Local);Require(i.Member==typeof(bool?) || i.Member==typeof(int?),"initialization");locals[address]=V.False;break;
            case "dup":stack.Push(stack.Peek());break;
            case "pop":stack.Pop();break;
            case "ldnull":stack.Push(V.Null);break;
            case "ldc.i4":stack.Push(k==0?V.False:k==1?V.True:V.Detail);break;
            case "ldfld":case "ldsfld":Field((FieldInfo)i.Member,i.Op=="ldsfld");break;
            case "call":case "callvirt":case "newobj":Call((MethodBase)i.Member,i.Op=="newobj");break;
            case "br":pc=k;break;
            case "brtrue":if(Truth())pc=k;break;
            case "brfalse":if(!Truth())pc=k;break;
            case "ceq":Test(Compare()==0);break;
            case "cgt":Test(Compare()>0);break;
            case "clt":Test(Compare()<0);break;
            case "beq":if(Compare()==0)pc=k;break;
            case "bne.un":if(Compare()!=0)pc=k;break;
            case "bgt":if(Compare()>0)pc=k;break;
            case "blt":if(Compare()<0)pc=k;break;
            case "ble":if(Compare()<=0)pc=k;break;
            case "bge":if(Compare()>=0)pc=k;break;
            case "stind.ref":
              Require(written==V.Null && Eligible && order!=0 && scores==3,"unexpected result write");
              written=stack.Pop();Expect(V.Result);
              Require(written==(order>0?V.A:V.B),"wrong winner");break;
            case "ldind.ref":Expect(V.Result);Require(written!=V.Null,"early result read");stack.Push(written);break;
            case "ldstr":stack.Push(V.Detail);break;
            case "box":Require(stack.Pop()!=V.Result,"result escape");stack.Push(V.Detail);break;
            case "newarr":Require(i.Member==typeof(object) && written!=V.Null,"unexpected array");stack.Pop();stack.Push(V.Array);break;
            case "stelem.ref":Require(stack.Pop()!=V.Result,"result escape");stack.Pop();Expect(V.Array);break;
            case "ret":
              bool defer=!Eligible || order==0;
              Expect(defer?V.True:V.False);
              Require(stack.Count==0 && (written==V.Null)==defer && scores==(Eligible?3:0),"selector return contract");
              return;
            default:throw new InvalidOperationException("unsupported selector operation "+i.Op);
          }
        }
        throw new InvalidOperationException("missing selector return");
      }
      void Field(FieldInfo f,bool global)
      {
        var t=f.DeclaringType;
        Require(f.IsStatic==global,"field access");
        bool Is(Type owner,string name,Type type)=>t==owner && f.Name==name && f.FieldType==type;
        if(Is(typeof(InventoryItemSlot),"Inventory",typeof(BeingInventory)))
        {Expect(V.Slot);stack.Push(Has(2)?V.Inventory:V.Null);}
        else if(Is(typeof(InventoryItemSlot),"Type",typeof(InventorySlotType)))
        {Expect(V.Slot);stack.Push(Has(256)?V.SlotType:V.Null);}
        else if(!mood && Is(typeof(BeingData),"Mind",typeof(Mind)))
        {Expect(V.Owner);stack.Push(Has(8)?V.Mind:V.Null);}
        else if(!mood && Is(typeof(Mind),"Traits",typeof(BeingTraits)))
        {Expect(V.Mind);stack.Push(Has(16)?V.Traits:V.Null);}
        else if(!mood && global && t.Assembly==prefix.Module.Assembly && t.FullName=="ExpandedTraitsMod.ExpandedTraitIds" &&
                f.Name=="MinimalistH" && f.FieldType==typeof(int))stack.Push(V.TraitId);
        else if(mood && Is(typeof(InventorySlotType),"Worn",typeof(bool)))
        {Expect(V.SlotType);Test(Has(8));}
        else if(mood && Is(typeof(BeingData),"Being",typeof(Being)))
        {Expect(V.Owner);stack.Push(Has(512)?V.Being:V.Null);}
        else if(mood && Is(typeof(Entity),"S",typeof(GameState)))
        {Expect(V.Being);stack.Push(V.State);}
        else if(!mood && written!=V.Null)
        {
          if(Is(typeof(BeingData),"Id",typeof(uint)))Expect(V.Owner);
          else if(Is(typeof(InventorySlotType),"IdH",typeof(int)))Expect(V.SlotType);
          else if(Is(typeof(ObjData),"Def",typeof(Def))){V obj=stack.Pop();Require(obj==V.A || obj==V.B,"diagnostic item");stack.Push(Has(512)?V.Definition:V.Null);return;}
          else if(Is(typeof(Def),"Id",typeof(string)))Expect(V.Definition);
          else throw new InvalidOperationException("unknown diagnostic field "+f.Name);
          stack.Push(V.Detail);
        }
        else throw new InvalidOperationException("unknown field "+f.Name);
      }
      void Call(MethodBase m,bool construct)
      {
        var t=m.DeclaringType;
        Require(!m.IsGenericMethod && construct==m.IsConstructor,"unexpected call");
        bool Is(Type owner,string name,bool global,Type result,params Type[] args)=>
          t==owner && m.Name==name && m.IsStatic==global && m is MethodInfo mi && mi.ReturnType==result && Args(m,args);
        bool peer=t.Assembly==prefix.Module.Assembly;
        if(construct && (t==typeof(bool?) || t==typeof(int?)) && Args(m,Nullable.GetUnderlyingType(t)))
        {Require(t==typeof(bool?) || written!=V.Null,"nullable");return;}
        if(Is(typeof(bool?),"GetValueOrDefault",false,typeof(bool)))
        {Expect(V.Local);stack.Push(locals[address]);return;}
        if(Is(typeof(BeingInventory),"get_Owner",false,typeof(BeingData)))
        {Expect(V.Inventory);stack.Push(Owner);return;}
        if(!mood && Is(typeof(BeingTraits),"HasTrait",false,typeof(bool),typeof(int)))
        {Expect(V.TraitId);Expect(V.Traits);Test(Has(32));return;}
        if(mood && peer && t.FullName=="TraitAndClothingCompatibility.TaccSystem")
        {
          if(Is(t,"ActiveFor",true,t,typeof(GameState)))
          {
            bool state=Owner!=V.Null && Has(512);
            Expect(state?V.State:V.Null);stack.Push(state && Has(16)?V.System:V.Null);return;
          }
          if(Is(t,"ManagesEquipment",false,typeof(bool),typeof(BeingData)))
          {Expect(V.Owner);Expect(V.System);Test(Has(32));return;}
        }
        if(mood ? Is(prefix.DeclaringType,"LoadoutMood",true,typeof(int),typeof(InventoryItemSlot),typeof(ObjData),typeof(BeingData))
                : Is(prefix.DeclaringType,"Rank",true,typeof(int),typeof(ObjData)))
        {
          if(mood)Expect(V.Owner);
          var item=stack.Pop();
          if(mood)Expect(V.Slot);
          int bit=item==V.A?1:item==V.B?2:0;
          Require(Eligible && bit!=0 && (scores&bit)==0,"unexpected candidate evaluation");
          scores|=bit;stack.Push(item==V.A?V.ScoreA:V.ScoreB);return;
        }
        if(!mood && written!=V.Null)
        {
          if(Is(typeof(string),"Format",true,typeof(string),typeof(string),typeof(object),typeof(object),typeof(object)))
          {
            for(int j=0;j<4;j++)Require(stack.Pop()!=V.Result,"result escape");
            stack.Push(V.Detail);return;
          }
          if(peer && t.FullName=="ExpandedTraitsMod.ValidationDiagnostics" &&
             Is(t,"Once",true,typeof(void),typeof(string),typeof(string),typeof(object[])))
          {Expect(V.Array);Expect(V.Detail);Expect(V.Detail);return;}
        }
        throw new InvalidOperationException("unsupported call "+t.FullName+"."+m.Name);
      }
    }
  }
}


