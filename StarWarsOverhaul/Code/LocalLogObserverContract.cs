using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Text;
using Game.Data;
using Game.Systems.AI;
using Game.Systems.AI.Combat;

namespace Game.Systems.StarWarsOverhaul
{
  // Inspect resolved symbols and data flow. Nothing from the optional peer is executed.
  internal sealed class LocalLogObserverContract
  {
    const BindingFlags Static=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static|BindingFlags.DeclaredOnly;
    readonly Type sys,log;
    readonly MethodInfo observer,canObserve,observing,world,record,guard,write,entity;
    readonly Dictionary<FieldInfo,string> captures=new Dictionary<FieldInfo,string>();
    readonly Dictionary<MethodBase,List<Instruction>> bodies=new Dictionary<MethodBase,List<Instruction>>();
    readonly HashSet<Instruction> visited=new HashSet<Instruction>();
    Type closure;
    MethodInfo callback;
    static void Require(bool ok,string reason)
    {
      if(!ok)throw new InvalidOperationException(reason);
    }
    static MethodInfo Helper(Type t,string name,Type result,params Type[] args)
    {
      var m=t.GetMethod(name,Static,null,args,null);
      Require(m!=null && !m.IsGenericMethod && m.ReturnType==result &&
        m.GetParameters().Select(p=>p.ParameterType).SequenceEqual(args),"helper signature "+name);
      return m;
    }
    internal static void Verify(MethodInfo method)
    {
      var t=method.DeclaringType;
      Require(t!=null && t.Assembly.GetName().Name=="LocalLogMod" && t.FullName=="LocalLogMod.Beings.BeingHooks" &&
        method.IsPrivate && method.IsStatic && !method.IsGenericMethod && method.Name=="CombatStarted" &&
        method.ReturnType==typeof(void) &&
        method.GetParameters().Select(p=>p.Name).SequenceEqual(new[]{"__instance","attacker","target","__result"}) &&
        method.GetParameters().Select(p=>p.ParameterType).SequenceEqual(new[]{typeof(CombatSys),typeof(CombatUnit),typeof(CombatUnit),typeof(bool)}),
        "expected by-value CombatStarted postfix");
      new LocalLogObserverContract(method).Check();
    }
    LocalLogObserverContract(MethodInfo method)
    {
      observer=method;
      var asm=method.Module.Assembly;
      sys=asm.GetType("LocalLogMod.LocalLogModSys",true);
      log=asm.GetType("LocalLogMod.Logging.SessionLog",true);
      canObserve=Helper(sys,"CanObserve",typeof(bool),typeof(object));
      observing=Helper(sys,"get_IsObserving",typeof(bool));
      world=Helper(sys,"IsObservingWorld",typeof(bool),typeof(GameState));
      record=Helper(log,"get_CanRecord",typeof(bool));
      guard=Helper(log,"Guard",typeof(void),typeof(string),typeof(Action));
      write=Helper(log,"Write",typeof(void),typeof(string),typeof(string));
      entity=Helper(log,"Entity",typeof(string),typeof(Entity));
    }
    sealed class Instruction
    {
      internal string Op,Text; internal int Offset;
      internal int Value;
      internal MemberInfo Member;
    }
    static readonly Dictionary<short,OpCode> ops = typeof(OpCodes).GetFields(BindingFlags.Public|BindingFlags.Static)
      .Where(f=>f.FieldType==typeof(OpCode)).Select(f=>(OpCode)f.GetValue(null)).GroupBy(x=>x.Value).ToDictionary(g=>g.Key,g=>g.First());

    List<Instruction> Read(MethodBase m)
    {
      if(bodies.TryGetValue(m,out var existing))return existing;
      var body=m.GetMethodBody();
      Require(body!=null && body.LocalVariables.Count<128,"missing or excessive body");
      var code=new List<Instruction>();
      var labels=new Dictionary<int,int>();
      var jumps=new List<Instruction>();
      using(var r=new BinaryReader(new MemoryStream(body.GetILAsByteArray())))
      {
        var stream=r.BaseStream;
        while(stream.Position<stream.Length)
        {
          Require(code.Count<1024,"excessive observer complexity");
          labels.Add((int)stream.Position,code.Count);
          int offset=(int)stream.Position;
          int value=r.ReadByte();
          if(value==254)value=0xfe00|r.ReadByte();
          var op=ops[unchecked((short)value)];
          var line=new Instruction{Op=op.Name,Offset=offset};
          switch(op.OperandType)
          {
            case OperandType.InlineNone:break;
            case OperandType.ShortInlineVar:line.Value=r.ReadByte();break;
            case OperandType.InlineVar:line.Value=r.ReadUInt16();break;
            case OperandType.ShortInlineI:line.Value=r.ReadSByte();break;
            case OperandType.InlineI:line.Value=r.ReadInt32();break;
            case OperandType.InlineString:line.Text=m.Module.ResolveString(r.ReadInt32());break;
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
      bodies.Add(m,code);
      return code;
    }


    void Check()
    {
      // Probe both sides of every world gate using symbolic field values.
      for(int mask=0;mask<64;mask++)
      {
        Run(record,mask);
        Run(observing,mask);
        Run(world,mask);
        Run(canObserve,mask);
      }
      Run(observer,0);
      Run(observer,1);
      Require(callback!=null && captures.Count==3,"guarded closure");
      for(int mask=0;mask<16;mask++)Run(callback,mask);
      foreach(var m in new[]{observer,callback,record,observing,world})
        Require(Read(m).All(i=>i.Op=="nop" || visited.Contains(i)),"unreviewed branch in "+m.Name);
      CheckLogging();
    }
    // Only the GameSystem branch of CanObserve is reachable from CombatSys.
    // Null combatants and agents are checked independently for both entities.
    void Run(MethodInfo method,int mask)
    {
      Require(method.GetMethodBody().ExceptionHandlingClauses.Count==0,"unexpected control handler");
      var code=Read(method);
      var stack=new Stack<string>();
      var locals=new Dictionary<int,string>();
      bool Bit(int bit)=>(mask&bit)!=0;
      string Bool(bool value)=>value?"true":"false";
      string Pop()=>stack.Pop();
      void Need(string value)=>Require(Pop()==value,method.Name+" argument "+value);
      bool Equal()
      {
        string a=Pop(), b=Pop();
        Require((a=="true" || a=="false") && (b=="true" || b=="false") ||
          method==world && (a=="null" || a=="bound" || a=="other") &&
          (b=="null" || b=="bound" || b=="other"),"unsupported comparison");
        return a==b;
      }
      bool Truth()
      {
        var x=Pop();
        Require(x=="true" || x=="false" ||
          method==callback && (x=="null" || x=="attacker" || x=="target" || x=="attackerAgent" || x=="targetAgent") ||
          method==canObserve && x=="system" ||
          (method==world || method==observing) && (x=="null" || x=="active" || x=="bound" || x=="other"),
          "unexpected condition in "+method.Name);
        return x!="null" && x!="false";
      }
      string bound=Bit(8)?"bound":"null";
      string state=!Bit(16)?"null":Bit(32)?"bound":"other";
      string[] args=method==observer?new[]{"system","attacker","target","result"}:
        new[]{method==world?state:method==callback?"closure":"system"};
      string[] parts=null;
      int pc=0,writes=0,guards=0,gates=0,formatted=0,allocations=0;
      while(pc<code.Count)
      {
        var i=code[pc++];
        visited.Add(i);
        var k=i.Value;
        switch(i.Op)
        {
          case "nop":break;
          case "ldarg":stack.Push(args[k]);break;
          case "ldloc":stack.Push(locals[k]);break;
          case "stloc":locals[k]=Pop();break;
          case "ldnull":stack.Push("null");break;
          case "ldstr":stack.Push("str:"+i.Text);break;
          case "ldc.i4":stack.Push(k==0?"false":k==1?"true":"n"+k);break;
          case "dup":stack.Push(stack.Peek());break;
          case "pop":Pop();break;
          case "br":pc=k;break;
          case "brfalse":if(!Truth())pc=k;break;
          case "brtrue":if(Truth())pc=k;break;
          case "bne.un":if(!Equal())pc=k;break;
          case "beq":if(Equal())pc=k;break;
          case "ceq":stack.Push(Bool(Equal()));break;
          case "isinst":
            Require(method==canObserve && i.Member==typeof(GameSystem),"unexpected source test");
            Need("system");stack.Push("system");break;
          case "ldsfld":
          {
            var f=(FieldInfo)i.Member;
            if(f.DeclaringType==log && f.FieldType==typeof(bool) && (f.Name=="started"||f.Name=="failed"))
              stack.Push(Bool(Bit(f.Name=="started"?1:2)));
            else if(f.DeclaringType==sys && f.Name=="hooksInstalled" && f.FieldType==typeof(bool))stack.Push(Bool(Bit(1)));
            else if(f.DeclaringType==sys && f.Name=="activeWorld" && f.FieldType==sys)stack.Push(Bit(4)?"active":"null");
            else throw new InvalidOperationException("unexpected static read "+f.Name);
            break;
          }
          case "newobj":
          {
            var ctor=(ConstructorInfo)i.Member;
            Require(method==observer,"unexpected allocation");
            if(ctor.DeclaringType==typeof(Action))
            {
              Need("function");Need("closure");stack.Push("action");break;
            }
            closure=ctor.DeclaringType;
            Require(++allocations==1 && closure.DeclaringType==observer.DeclaringType &&
              closure.BaseType==typeof(object) && closure.TypeInitializer==null && ctor.GetParameters().Length==0,
              "closure allocation");
            var init=Read(ctor).Where(x=>x.Op!="nop").ToArray();
            Require(init.Length==3 && init[0].Op=="ldarg" && init[0].Value==0 && init[1].Op=="call" &&
              Equals(init[1].Member,typeof(object).GetConstructor(Type.EmptyTypes)) && init[2].Op=="ret" &&
              ctor.GetMethodBody().ExceptionHandlingClauses.Count==0,"closure constructor effects");
            stack.Push("closure");break;
          }
          case "stfld":
          {
            var f=(FieldInfo)i.Member;
            var value=Pop();Need("closure");
            Require(method==observer && f.DeclaringType==closure && !f.IsStatic &&
              ((value=="result" && f.FieldType==typeof(bool)) ||
              ((value=="attacker"||value=="target") && f.FieldType==typeof(CombatUnit))) &&
              (!captures.TryGetValue(f,out var prior)||prior==value),"foreign or changed capture");
            captures[f]=value;break;
          }
          case "ldfld":case "ldflda":
          {
            var f=(FieldInfo)i.Member;
            var source=Pop();
            bool address=i.Op=="ldflda";
            if(source=="closure" && method==callback && captures.TryGetValue(f,out var capture))
            {
              Require(address==(capture=="result"),"capture reference");
              stack.Push(capture=="result"?capture:Bit(capture=="attacker"?1:4)?capture:"null");
            }
            else if(!address && source=="active" && f.DeclaringType==sys && f.FieldType==typeof(GameState) && f.Name=="boundState")stack.Push(bound);
            else if(!address && source=="system" && f.DeclaringType==typeof(GameSystem) && f.Name=="S" && f.FieldType==typeof(GameState))stack.Push("systemState");
            else if(!address && (source=="attacker"||source=="target") && f.DeclaringType==typeof(CombatUnit) && f.Name=="Agent" && f.FieldType==typeof(AIAgentComp))
              stack.Push(Bit(source=="attacker"?2:8)?source+"Agent":"null");
            else if(!address && (source=="attackerAgent"||source=="targetAgent") && f.Name=="Being" &&
              f.DeclaringType.IsAssignableFrom(typeof(AIAgentComp)) && f.FieldType==typeof(Being))
              stack.Push(source+"Being");
            else throw new InvalidOperationException("unexpected field read "+f.Name);
            break;
          }
          case "ldftn":
            callback=(MethodInfo)i.Member;
            Require(method==observer && callback.DeclaringType==closure && !callback.IsStatic &&
              !callback.IsGenericMethod && callback.ReturnType==typeof(void) && callback.GetParameters().Length==0,"delegate target");
            stack.Push("function");break;
          case "newarr":
            Require(method==callback && i.Member==typeof(string) && parts==null,"message array");
            int length=int.Parse(Pop().Substring(1));
            Require(length>=3 && length<=64,"message length");parts=new string[length];stack.Push("array");break;
          case "stelem.ref":
          {
            string text=Pop(),index=Pop();Need("array");
            parts[index=="false"?0:index=="true"?1:int.Parse(index.Substring(1))]=text;break;
          }
          case "call":case "callvirt":
          {
            var c=(MethodInfo)i.Member;
            if(c==canObserve && method==observer){Need("system");gates++;stack.Push(Bool(Bit(1)));}
            else if(c==observing && method==canObserve)stack.Push(Bool(Bit(1)));
            else if(c==record && method==observing)stack.Push(Bool(Bit(2)));
            else if(c==world && method==observing){Need(Bit(4)?bound:"null");stack.Push(Bool(Bit(16)));}
            else if(c==world && method==canObserve){Need("systemState");stack.Push(Bool(Bit(2)));}
            else if(method==world && c.DeclaringType==typeof(GameState) && c.Name=="IsCurrent" && c.IsStatic &&
              c.ReturnType==typeof(bool) && c.GetParameters().Select(x=>x.ParameterType).SequenceEqual(new[]{typeof(GameState)}))
            {Need(state);stack.Push(Bool(Bit(1)));}
            else if(c==guard && method==observer)
            {Need("action");Need("str:beings.combat");guards++;}
            else if(c==entity && method==callback)
            {
              bool first=formatted++==0;
              Need(first?(Bit(1)&&Bit(2)?"attackerAgentBeing":"null"):(Bit(4)&&Bit(8)?"targetAgentBeing":"null"));
              stack.Push(first?"from":"to");
            }
            else if(c==typeof(bool).GetMethod("ToString",Type.EmptyTypes) && method==callback)
            {Need("result");stack.Push("success");}
            else if(c==typeof(string).GetMethod("Concat",new[]{typeof(string[])}) && method==callback)
            {
              Need("array");
              Require(parts.All(x=>x!=null) && parts.Where(x=>!x.StartsWith("str:",StringComparison.Ordinal))
                .SequenceEqual(new[]{"from","to","success"}),"message provenance");
              stack.Push("message");
            }
            else if(c==write && method==callback){Need("message");Need("str:Beings");writes++;}
            else throw new InvalidOperationException("unexpected call "+c.Name);
            break;
          }
          case "ret":
            if(method==observer)Require(gates==1 && guards==(Bit(1)?1:0),"observation gate");
            else if(method==callback)Require(writes==1 && formatted==2,"combat log writes");
            else if(method==record)Need(Bool(Bit(1)&&!Bit(2)));
            else if(method==world)Need(Bool(Bit(4)&&Bit(8)&&Bit(16)&&Bit(32)&&Bit(1)));
            else if(method==observing)Need(Bool(Bit(1)&&Bit(2)&&Bit(16)));
            else Need(Bool(Bit(1)&&Bit(2)));
            Require(stack.Count==0,"unbalanced observer");return;
          default:throw new InvalidOperationException("unsupported observer operation "+i.Op);
        }
      }
      throw new InvalidOperationException("missing return");
    }
    // Limit downstream effects to the logger's own buffers, failure flag,
    // error reporting and append-only sink. Never inspect other logging features.
    void CheckLogging()
    {
      var path=Helper(log,"WritePath",typeof(void),typeof(string),typeof(string));
      var flush=Helper(log,"FlushOne",typeof(void),typeof(string),typeof(StringBuilder));
      var fail=Helper(log,"Fail",typeof(void),typeof(string),typeof(Exception));
      var invoke=typeof(Action).GetMethod("Invoke");
      var calls=new HashSet<MethodBase>{path,flush,fail,invoke,typeof(StringBuilder).GetConstructor(Type.EmptyTypes)};
      void Allow(Type t,string name,params Type[] args)
      {
        var method=t.GetMethod(name,args);
        Require(method!=null && method.GetParameters().Select(p=>p.ParameterType).SequenceEqual(args),"log API "+name);
        calls.Add(method);
      }
      var str=typeof(string);
      Allow(str,"Concat",str,str);
      Allow(str,"Concat",typeof(string[]));
      Allow(str,"Replace",typeof(char),typeof(char));
      Allow(typeof(int),"ToString");
      Allow(typeof(object),"ToString");
      Allow(typeof(System.Threading.Monitor),"Enter",typeof(object),typeof(bool).MakeByRefType());
      Allow(typeof(System.Threading.Monitor),"Exit",typeof(object));
      Allow(typeof(HashSet<string>),"Add",str);
      Allow(typeof(Dictionary<string,StringBuilder>),"TryGetValue",str,typeof(StringBuilder).MakeByRefType());
      Allow(typeof(Dictionary<string,StringBuilder>),"Add",str,typeof(StringBuilder));
      Allow(typeof(System.IO.Path),"Combine",str,str,str);
      Allow(typeof(DateTime),"get_Now");
      Allow(typeof(DateTime),"ToString",str,typeof(IFormatProvider));
      Allow(typeof(System.Globalization.CultureInfo),"get_InvariantCulture");
      foreach(var t in new[]{str,typeof(char),typeof(long)})Allow(typeof(StringBuilder),"Append",t);
      Allow(typeof(StringBuilder),"AppendLine",str);
      Allow(typeof(StringBuilder),"get_Length");
      Allow(typeof(StringBuilder),"Clear");
      Allow(typeof(Encoding),"get_UTF8");
      Allow(typeof(File),"AppendAllText",str,str,typeof(Encoding));
      Allow(typeof(KL.Utils.D),"Err",str,typeof(object),typeof(object));
      foreach(var method in new[]{guard,write,entity,path,flush,fail})
      {
        var code=Read(method);
        foreach(var i in code)
        {
          switch(i.Op)
          {
            case "nop":case "ldarg":case "ldloc":case "ldloca":case "stloc":
            case "ldstr":case "ldc.i4":case "br":case "brfalse":case "brtrue":case "blt":
            case "dup":case "pop":case "ret":case "leave":case "endfinally":break;
            case "newarr":Require(method==entity && i.Member==str,"format allocation");break;
            case "stelem.ref":Require(method==entity,"external array write");break;
            case "ldfld":case "ldflda":
              Require(method==entity && i.Member.DeclaringType==typeof(Entity) &&
                (i.Member.Name=="Id" || i.Member.Name=="PosIdx" || i.Member.Name=="DefinitionId"),"entity formatting");break;
            case "ldsfld":
              Require(i.Member.DeclaringType==log || i.Member.DeclaringType==typeof(System.IO.Path) && i.Member.Name=="DirectorySeparatorChar","foreign static");break;
            case "stsfld":
              Require(method==fail && i.Member.DeclaringType==log && i.Member.Name=="failed","foreign state write");break;
            case "call":case "callvirt":case "newobj":
              var call=(MethodBase)i.Member;
              Require(calls.Contains(call) && (call!=invoke || method==guard) &&
                (call.DeclaringType!=typeof(File) || method==flush) &&
                (call!=path || method==write) && (call!=flush && call!=fail || method==path),
                "unexpected logging helper "+method.Name+" -> "+call.Name);
              break;
            default:throw new InvalidOperationException("unsupported log effect "+method.Name+" "+i.Op);
          }
        }
      }
      var guarded=Read(guard).Where(i=>i.Op!="nop").ToList();
      var action=guarded.Single(i=>Equals(i.Member,invoke));
      Require(guarded[0].Op=="ldarg" && guarded[0].Value==1 && guarded[1]==action &&
        guard.GetMethodBody().ExceptionHandlingClauses.Any(c=>c.Flags==ExceptionHandlingClauseOptions.Clause &&
        c.CatchType==typeof(Exception) && c.TryOffset<=action.Offset && action.Offset<c.TryOffset+c.TryLength),
        "action must execute once inside exception guard");
      var sink=Read(write).Where(i=>i.Op!="nop").ToArray();
      Require(sink.Length==6 && sink[0].Op=="ldarg" && sink[0].Value==0 && sink[1].Text==".log" &&
        Equals(sink[2].Member,str.GetMethod("Concat",new[]{str,str})) && sink[3].Op=="ldarg" &&
        sink[3].Value==1 && Equals(sink[4].Member,path) && sink[5].Op=="ret","log routing");
    }
  }
}


