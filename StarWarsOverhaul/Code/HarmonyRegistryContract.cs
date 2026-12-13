using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Threading;
using HarmonyLib;
using Table = System.Collections.Generic.Dictionary<System.Reflection.MethodBase,byte[]>;

namespace Game.Systems.StarWarsOverhaul
{
  // Validate normal Harmony patch publication once. Never run a probe patch,
  // deserialize foreign data or retain reflection traces on the hot path.
  internal sealed class HarmonyRegistryContract
  {
    static readonly Lazy<Table> registry=new Lazy<Table>(Resolve);
    internal static Table Get() => registry.Value;
    static Table Resolve()
    {
      try
      {
        var table=(Table)Inspect(typeof(Harmony).Assembly).GetValue(null);
        Require(table?.GetType()==typeof(Table),"registry unavailable");
        return table;
      }
      catch(Exception e)
      {
        var reason=e.Message??e.GetType().Name;
        ProcessHookLifecycle.SafeWarn("[StarWarsOverhaul] Harmony registry cache unavailable. Using fresh strict checks. "+reason.Substring(0,Math.Min(150,reason.Length)));
        return null;
      }
    }

    const BindingFlags All=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static|BindingFlags.Instance|BindingFlags.DeclaredOnly;
    readonly Dictionary<MethodBase,List<Instruction>> bodies=new Dictionary<MethodBase,List<Instruction>>();
    static void Require(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
    static MethodInfo Method(Type t,string name,Type result,params Type[] args)
    {
      var m=t.GetMethod(name,All,null,args,null);
      Require(m!=null && m.ReturnType==result && m.GetParameters().Select(p=>p.ParameterType).SequenceEqual(args),t.Name+"."+name);
      return m;
    }
    sealed class Instruction
    {
      internal string Op,Text; internal bool Branch; internal int Offset;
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
          Require(code.Count<1024,"excessive registry complexity");
          labels.Add((int)stream.Position,code.Count);
          int offset=(int)stream.Position;
          int value=r.ReadByte();
          if(value==254)value=0xfe00|r.ReadByte();
          var op=ops[unchecked((short)value)];
          var line=new Instruction{Op=op.Name,Offset=offset,Branch=op.FlowControl==FlowControl.Branch||op.FlowControl==FlowControl.Cond_Branch};
          switch(op.OperandType)
          {
            case OperandType.InlineNone:break;
            case OperandType.ShortInlineVar:line.Value=r.ReadByte();break;
            case OperandType.InlineVar:line.Value=r.ReadUInt16();break;
            case OperandType.ShortInlineI:line.Value=r.ReadSByte();break;
            case OperandType.InlineI:line.Value=r.ReadInt32();break;
            case OperandType.InlineString:line.Text=m.Module.ResolveString(r.ReadInt32());break;
            case OperandType.InlineTok:case OperandType.InlineField:case OperandType.InlineType:case OperandType.InlineMethod:
              line.Member=m.Module.ResolveMember(r.ReadInt32(),m.DeclaringType.GetGenericArguments(),m.IsGenericMethod?m.GetGenericArguments():null);break;
            case OperandType.InlineBrTarget:case OperandType.ShortInlineBrTarget:
              int delta=op.OperandType==OperandType.InlineBrTarget?r.ReadInt32():r.ReadSByte();
              
              line.Value=checked((int)stream.Position+delta); jumps.Add(line);break;
            default:throw new InvalidOperationException("unsupported operand "+op.Name);
          }
          if(line.Op.EndsWith(".s",StringComparison.Ordinal))line.Op=line.Op.Substring(0,line.Op.Length-2);
          foreach(var prefix in new[]{"ldarg","ldloc","stloc","ldc.i4"})
            if(line.Op.StartsWith(prefix+".",StringComparison.Ordinal))
            {
              line.Value=line.Op=="ldc.i4.m1"?-1:int.Parse(line.Op.Substring(prefix.Length+1));
              line.Op=prefix;
            }
          if(line.Op!="nop")code.Add(line);
        }
      }
      foreach(var jump in jumps)jump.Value=labels[jump.Value];
      bodies.Add(m,code);
      return code;
    }




    MethodInfo current;
    List<Instruction> code;
    int pos;
    void Begin(MethodInfo m,int handlers=0)
    {
      current=m; code=Read(m); pos=0;
      Check(m.GetMethodBody().ExceptionHandlingClauses.Count==handlers);
    }
    void Check(bool ok) => Require(ok,current.Name+" registry flow at "+pos);
    int Take(string op,MemberInfo member=null)
    {
      var i=code[pos++];
      Check(i.Op==op && (member==null||member.Equals(i.Member)));
      return i.Value;
    }
    void Arg(int n)=>Check(Take("ldarg")==n);
    void Load(int n)=>Check(Take("ldloc")==n);
    void End(){Take("ret"); Check(pos==code.Count);}
    int Index(int offset)=>code.TakeWhile(i=>i.Offset<offset).Count();
    static readonly MethodInfo enter=Method(typeof(Monitor),"Enter",typeof(void),typeof(object),typeof(bool).MakeByRefType());
    static readonly MethodInfo exit=Method(typeof(Monitor),"Exit",typeof(void),typeof(object));

    // Bind the actual lock and taken flag. A finally must cover acquisition
    // and access, releasing that same monitor on the acquired path.
    void Protected(FieldInfo mutex,Action access,int stream=-1)
    {
      int handle=stream,flag=stream;
      if(mutex!=null)
      {
        Take("ldsfld",mutex); handle=Take("stloc");
        Check(Take("ldc.i4")==0); flag=Take("stloc"); Check(handle!=flag);
      }
      int start=pos;
      var region=current.GetMethodBody().ExceptionHandlingClauses.Single(c=>
        c.Flags==ExceptionHandlingClauseOptions.Finally && Index(c.TryOffset)==start);
      if(mutex!=null)
      {
        Load(handle); Check(Take("ldloca")==flag); Take("call",enter);
      }
      int first=pos;
      access();
      Check(!code.Skip(first).Take(pos-first).Any(i=>(i.Op=="stloc"||i.Op=="ldloca")&&(i.Value==handle||i.Value==flag)));
      int resume=Take("leave");
      Check(Index(region.TryOffset+region.TryLength)==pos && Index(region.HandlerOffset)==pos);
      Load(flag); int skip=Take("brfalse"); Load(handle);
      if(mutex!=null)Take("call",exit);
      else Take("callvirt",typeof(IDisposable).GetMethod("Dispose"));
      Check(skip==pos); Take("endfinally");
      Check(resume==pos && Index(region.HandlerOffset+region.HandlerLength)==pos);
    }
    void NullableResult(Action read,Action<int> project,FieldInfo mutex)
    {
      int value=-1;
      Protected(mutex,()=>{read();value=Take("stloc");});
      Load(value); int found=Take("brtrue"); Take("ldnull"); Take("ret");
      Check(found==pos); project(value); End();
    }

    void Payload(MethodInfo method,Type info,bool encode)
    {
      Begin(method,1);
      if(!encode)Arg(0);
      Take("newobj",typeof(MemoryStream).GetConstructor(encode?Type.EmptyTypes:new[]{typeof(byte[])}));
      int stream=Take("stloc"), result=-1;
      var formatter=method.DeclaringType.GetField("binaryFormatter",All);
      var type=formatter.FieldType;
      Check(type.FullName=="System.Runtime.Serialization.Formatters.Binary.BinaryFormatter");
      Protected(null,()=>{
        Take("ldsfld",formatter); Load(stream);
        if(encode)
        {
          Arg(0); Take("callvirt",Method(type,"Serialize",typeof(void),typeof(Stream),typeof(object)));
          Load(stream); Take("callvirt",Method(typeof(MemoryStream),"GetBuffer",typeof(byte[])));
        }
        else
        {
          Take("callvirt",Method(type,"Deserialize",typeof(object),typeof(Stream)));
          Take("castclass",info);
        }
        result=Take("stloc");
      },stream);
      Load(result); End();
    }

    // The mutable wrapper must be published under the very same original,
    // with the same PatchInfo, before leaving the processor lock.
    void Publication(MethodInfo method,MethodInfo wrap,MethodInfo publish,MethodInfo read,FieldInfo locker,bool job)
    {
      Begin(method,job?2:1);
      int Unique(MemberInfo m)=>Enumerable.Range(0,code.Count).Single(k=>m.Equals(code[k].Member));
      int lockAt=Unique(locker), update=Unique(wrap), write=Unique(publish), fetch=Unique(read);
      int arg=job?1:0;
      var owner=job?method.GetParameters()[0].ParameterType:method.DeclaringType;
      var original=owner.GetField("original",All);
      Check(original.FieldType==typeof(MethodBase) && !original.IsStatic);
      void Key(){Arg(arg); Take("ldfld",original);}
      pos=lockAt;
      var region=method.GetMethodBody().ExceptionHandlingClauses.Single(c=>c.Flags==ExceptionHandlingClauseOptions.Finally);
      int release=Index(region.HandlerOffset);
      Take("ldsfld",locker); int handle=Take("stloc");
      Check(Take("ldc.i4")==0); int flag=Take("stloc");
      Check(handle!=flag && pos==Index(region.TryOffset)); Load(handle); Check(Take("ldloca")==flag); Take("call",enter);
      Key(); Take("call",read);
      Check(pos==fetch+1 && pos<update-3 && update<write && write<release);
      for(int k=0;k<release;k++)
      {
        var i=code[k];
        if(i.Branch)
          Check(i.Value>k && (k<lockAt ? i.Value<=lockAt || (job && i.Value==Index(region.HandlerOffset+region.HandlerLength)) : (k>=pos && i.Value<=update-3) || (k>write && i.Op=="leave" && i.Value>=release)));
        if(k>=pos)
          Check(i.Op!="starg" && i.Op!="stfld" && i.Op!="ret" && i.Op!="throw" &&
            !((i.Op=="stloc"||i.Op=="ldloca")&&(i.Value==handle||i.Value==flag)));
      }
      if(job)
      {
        var caught=method.GetMethodBody().ExceptionHandlingClauses.Single(c=>c.Flags==ExceptionHandlingClauseOptions.Clause);
        Check(Index(caught.TryOffset)==fetch-2 && Index(caught.TryOffset+caught.TryLength)>write &&
          Index(caught.HandlerOffset)>write && Index(caught.HandlerOffset+caught.HandlerLength)==release);
      }
      pos=update-3; Key(); int payload=Take("ldloc"); Take("call",wrap);
      int wrapper=Take("stloc"); Key(); Load(wrapper); Load(payload); Take("call",publish);
      Check(pos==write+1 && release==Index(region.TryOffset+region.TryLength));
      pos=release; Load(flag); int skip=Take("brfalse"); Load(handle); Take("call",exit);
      Check(skip==pos); Take("endfinally"); Check(pos==Index(region.HandlerOffset+region.HandlerLength));
    }

    internal static FieldInfo Inspect(Assembly assembly)=>new HarmonyRegistryContract().Validate(assembly);
    FieldInfo Validate(Assembly assembly)
    {
      Type H(string n)=>assembly.GetType("HarmonyLib."+n,true);
      var shared=H("HarmonySharedState"); var processor=H("PatchProcessor");
      var state=shared.GetField("state",All); var locker=processor.GetField("locker",All);
      Require(state.IsStatic && state.IsPrivate && state.IsInitOnly && state.FieldType==typeof(Table)
        && locker.IsStatic && locker.FieldType==typeof(object),"registry storage");
      var key=typeof(MethodBase); var bytes=typeof(byte[]); var info=H("PatchInfo");
      var codec=H("PatchInfoSerialization"); var mi=typeof(MethodInfo);
      var encode=Method(codec,"Serialize",bytes,info);
      var decode=Method(codec,"Deserialize",info,bytes);
      var publish=Method(shared,"UpdatePatchInfo",typeof(void),key,mi,info);
      var read=Method(shared,"GetPatchInfo",info,key);
      var keys=Method(shared,"GetPatchedMethods",typeof(IEnumerable<MethodBase>));
      var view=Method(processor,"GetPatchInfo",H("Patches"),key);
      var api=Method(H("Harmony"),"GetPatchInfo",H("Patches"),key);
      var wrap=Method(H("PatchFunctions"),"UpdateWrapper",mi,key,info);
      var lookup=H("GeneralExtensions").GetMethods(All).Single(m=>m.Name=="GetValueSafe" && m.IsGenericMethodDefinition).MakeGenericMethod(key,bytes);
      Require(new[]{encode,decode,publish,read,keys,view,api,wrap,lookup}.All(m=>m.IsStatic),"registry signature");
      Payload(encode,info,true); Payload(decode,info,false);

      Begin(publish,3);
      Arg(2); Take("call",encode); int fresh=Take("stloc");
      Protected(state,()=>{
        Take("ldsfld",state); Arg(0); Load(fresh);
        Take("callvirt",Method(typeof(Table),"set_Item",typeof(void),key,bytes));
      });
      // Subsequent replacement/address bookkeeping must not reuse the buffer.
      Check(!code.Skip(pos).Any(i=>(i.Branch && i.Value<pos) || (i.Op.StartsWith("ldloc",StringComparison.Ordinal)&&i.Value==fresh)
        || (i.Op=="ldarg" && i.Value==2)));

      Begin(lookup);
      Arg(0);Arg(1);int found=Take("ldloca");
      Take("callvirt",Method(typeof(Table),"TryGetValue",typeof(bool),key,bytes.MakeByRefType()));
      int miss=Take("brfalse"); Load(found); Take("ret"); Check(pos==miss);
      int empty=Take("ldloca"); Take("initobj",bytes); Load(empty); End();

      Begin(read,1);
      NullableResult(()=>{Take("ldsfld",state);Arg(0);Take("call",lookup);},n=>{Load(n);Take("call",decode);},state);
      Begin(keys,1);
      int list=-1;
      Protected(state,()=>{
        Take("ldsfld",state); Take("callvirt",typeof(Table).GetProperty("Keys").GetGetMethod());
        Take("call",typeof(Enumerable).GetMethods().Single(m=>m.Name=="ToArray" && m.IsGenericMethodDefinition &&
          m.GetParameters().Length==1 && m.GetParameters()[0].ParameterType.IsGenericType &&
          m.GetParameters()[0].ParameterType.GetGenericTypeDefinition()==typeof(IEnumerable<>)).MakeGenericMethod(key));
        list=Take("stloc");
      });
      Load(list); End();

      Begin(api); Arg(0); Take("call",view); End();
      Begin(view,1);
      NullableResult(()=>{Arg(0); Take("call",read);},n=>{
        var array=H("Patch").MakeArrayType();
        foreach(var name in new[]{"prefixes","postfixes","transpilers","finalizers"})
        {
          var field=info.GetField(name,All); Check(field.FieldType==array);
          Load(n); Take("ldfld",field);
        }
        var ctor=H("Patches").GetConstructor(All,null,new[]{array,array,array,array},null);
        Check(ctor!=null); Take("newobj",ctor);
      },locker);

      // Limit the private table's direct access surface to these paths.
      foreach(var t in new[]{shared}.Concat(shared.GetNestedTypes(All)))
      foreach(var m in t.GetMethods(All).Cast<MethodBase>().Concat(t.GetConstructors(All)))
      {
        var uses=Read(m).Where(i=>state.Equals(i.Member)).ToArray();
        if(m.Equals(shared.TypeInitializer))Require(uses.Length==1 && uses[0].Op=="stsfld","registry binding");
        else if(m.Equals(read)||m.Equals(keys)||m.Equals(publish))
          Require(uses.Length==2 && uses.All(i=>i.Op=="ldsfld"),"unexpected registry alias");
        else Require(uses.Length==0,"additional registry accessor");
      }

      var jobs=H("PatchClassProcessor").GetMethods(All).Single(m=>m.Name=="ProcessPatchJob");
      Require(jobs.ReturnType==typeof(void) && jobs.GetParameters().Single().ParameterType==
        H("PatchJobs`1+Job").MakeGenericType(mi),"patch job signature");
      foreach(var m in new[]{Method(processor,"Patch",mi), Method(processor,"Unpatch",processor,mi),
        Method(processor,"Unpatch",processor,H("HarmonyPatchType"),typeof(string)),jobs})
      {
        Require(!m.IsStatic,"patch processor receiver");
        Publication(m,wrap,publish,read,locker,m==jobs);
      }
      return state;
    }
  }
}
