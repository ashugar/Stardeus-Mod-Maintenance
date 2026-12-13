using System;
using System.IO;
using System.Reflection;
using System.Reflection.Emit;
using System.Collections.Generic;
using System.Linq;

namespace Game.Systems.StarWarsOverhaul
{
  // Preparation only. Resolve members in the loaded module; never invoke peer code.
  internal sealed class HospitalityContract
  {
    readonly Dictionary<MethodBase,List<Instruction>> bodies=new Dictionary<MethodBase,List<Instruction>>();
    static void Require(bool ok,string reason)
    {
      if(!ok)throw new InvalidOperationException(reason);
    }
    static string TypeName(Type t)
    {
      if(t.IsByRef)return TypeName(t.GetElementType())+"&";
      if(t.IsGenericType)return t.GetGenericTypeDefinition().FullName+"<"+string.Join(",",t.GetGenericArguments().Select(TypeName))+">";
      return t.FullName;
    }
    static string Signature(MemberInfo member)
    {
      if(member is Type t)return TypeName(t);
      var id=TypeName(member.DeclaringType)+"."+member.Name;
      if(member is FieldInfo field)return (field.IsStatic?"static ":"")+id+":"+TypeName(field.FieldType);
      var m=(MethodBase)member;
      if(m.IsGenericMethod)id+="<"+string.Join(",",m.GetGenericArguments().Select(TypeName))+">";
      return (m.IsStatic?"static ":"")+id+"("+string.Join(",",m.GetParameters().Select(p=>TypeName(p.ParameterType)))+"):"+
        (m is MethodInfo method?TypeName(method.ReturnType):"System.Void");
    }
    sealed class Instruction
    {
      internal string Op,Text,Name; internal int Offset;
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
          Require(code.Count<1024,"excessive hospitality complexity");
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
            case OperandType.ShortInlineR:line.Text=r.ReadSingle().ToString("R",System.Globalization.CultureInfo.InvariantCulture);break;
            case OperandType.InlineI:line.Value=r.ReadInt32();break;
            case OperandType.InlineString:line.Text=m.Module.ResolveString(r.ReadInt32());break;
            case OperandType.InlineField:case OperandType.InlineType:case OperandType.InlineMethod:
              line.Member=m.Module.ResolveMember(r.ReadInt32());break;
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
          code.Add(line);
        }
      }
      foreach(var jump in jumps)jump.Value=labels[jump.Value];
      bodies.Add(m,code);
      return code;
    }




    // Resolved API surface. These are signature checks, not ordered instruction
    // patterns. Each operation also needs a permitted receiver and inputs below.
    static readonly HashSet<string> imports=new HashSet<string>(StringComparer.Ordinal) {
      "Game.Components.BaseComponent`1<Game.Components.BeingLooksComp>.Being:Game.Data.Being",
      "Game.Components.BaseComponent`1<Game.Components.UnstoredMatComp>.get_Entity():Game.Data.Entity",
      "Game.Components.BaseComponent`1<Game.Components.UnstoredMatComp>.S:Game.Data.GameState",
      "Game.Components.BaseComponent`1<Game.Systems.AI.AIAgentComp>.Being:Game.Data.Being",
      "Game.Components.BaseComponent`1<Game.Systems.Crafting.MultiCrafterComp>.Tile:Game.Data.Tile",
      "Game.Components.BeingLooksComp.Looks:Game.Systems.Creatures.BeingLooks",
      "Game.Components.BeingLooksComp.SpriteSetFor(Game.Constants.Facing+Type,System.Boolean):Game.Rendering.AnimatedSpriteSet",
      "Game.Components.UnstoredMatComp.get_IsAddedToInventory():System.Boolean",
      "Game.Components.UnstoredMatComp.get_StackSize():System.Int32",
      "Game.Components.UnstoredMatComp.Type:Game.Constants.MatType",
      "Game.Constants.MatType.GroupH:System.Int32",
      "Game.Data.Being.AIAgent:Game.Systems.AI.AIAgentComp",
      "Game.Data.Being.get_Data():Game.Systems.Creatures.BeingData",
      "Game.Data.Being.get_IsAlive():System.Boolean",
      "Game.Data.Def.MatType:Game.Constants.MatType",
      "Game.Data.Entity.DefinitionId:System.String",
      "Game.Data.Entity.get_IsCarriedByAny():System.Boolean",
      "Game.Data.Entity.IsActive:System.Boolean",
      "Game.Data.GameState.get_Beings():Game.Systems.Creatures.Beings",
      "Game.Data.GameState.Sys:Game.Systems.GameSystems",
      "Game.Rendering.AnimatedSpriteSet.Offsets:UnityEngine.Vector2[]",
      "Game.Systems.AI.AIActionConsumeDrink",
      "Game.Systems.AI.AIActionFindTable",
      "Game.Systems.AI.AIAgentBlackboard.TargetEntity:Game.Data.Entity",
      "Game.Systems.AI.AIAgentComp.BB:Game.Systems.AI.AIAgentBlackboard",
      "Game.Systems.AI.AIAgentComp.get_CurrentAction():Game.Systems.AI.AIAction",
      "Game.Systems.AI.AIGoal",
      "Game.Systems.AI.AIGoal.get_Agent():Game.Systems.AI.AIAgentComp",
      "Game.Systems.AI.Combat.CombatUnit.get_Data():Game.Systems.Creatures.BeingData",
      "Game.Systems.BodyParts.Body.Sex:Game.Systems.Creatures.BeingSex",
      "Game.Systems.Crafting.Craftable.get_ProductDef():Game.Data.Def",
      "Game.Systems.Crafting.CraftingOrder.Crafter:Game.Systems.Crafting.MultiCrafterComp",
      "Game.Systems.Crafting.CraftingOrder.Demand:Game.Systems.Crafting.CraftingDemand",
      "Game.Systems.Creatures.BeingData.Being:Game.Data.Being",
      "Game.Systems.Creatures.BeingData.Body:Game.Systems.BodyParts.Body",
      "Game.Systems.Creatures.BeingData.get_IsCrew():System.Boolean",
      "Game.Systems.Creatures.BeingData.get_IsGuest():System.Boolean",
      "Game.Systems.Creatures.BeingData.Id:System.UInt32",
      "Game.Systems.Creatures.BeingLooks.BodyType:System.Char",
      "Game.Systems.Creatures.BeingLooks.Get(Game.Systems.Creatures.LookPartTypeDef):Game.Systems.Creatures.LookPart",
      "Game.Systems.Creatures.Beings.Alive:System.Collections.Generic.List`1<Game.Data.Being>",
      "Game.Systems.Creatures.BeingSex.TypeChar:System.Char",
      "Game.Systems.Creatures.LookPart.Index:System.Int32",
      "Game.Systems.Creatures.LookPart.Offset:UnityEngine.Vector2",
      "Game.Systems.Creatures.LookPart.Scale:System.Single",
      "Game.Systems.GameSystems.Get<GuestDeck.GuestDeckSys>():GuestDeck.GuestDeckSys",
      "GuestDeck.GuestDeckSys.Bookings:GuestDeck.HotelLedger",
      "GuestDeck.HotelBooking.GuestIds:System.Collections.Generic.List`1<System.UInt32>",
      "GuestDeck.HotelLedger.Current:GuestDeck.HotelBooking",
      "GuestDeck.HotelLedger.History:System.Collections.Generic.List`1<GuestDeck.HotelBooking>",
      "GuestDeck.HotelLedger.IsHotelGuest(System.UInt32):System.Boolean",
      "GuestDeck.HotelLedger.Rescues:System.Collections.Generic.List`1<GuestDeck.RescueIdentity>",
      "GuestDeck.RescueIdentity.BeingId:System.UInt32",
      "GuestDeck.ServiceLocalStock+Scope.Owner:Game.Systems.Crafting.MultiCrafterComp",
      "static Game.A.S:Game.Data.GameState",
      "static Game.Systems.Creatures.LookPartTypeDef.get_Body():Game.Systems.Creatures.LookPartTypeDef",
      "static Game.Systems.Creatures.LookPartTypeDef.get_Clothing():Game.Systems.Creatures.LookPartTypeDef",
      "static GuestDeck.ActiveDrinkProtection.Consumer(Game.Components.UnstoredMatComp):Game.Systems.AI.AIAgentComp",
      "static GuestDeck.ActiveDrinkProtection.Transfer(Game.Components.UnstoredMatComp,Game.Data.Being,System.Object,System.Int32&):System.Boolean",
      "static GuestDeck.GuestBarComp.IsBarDefinition(System.String):System.Boolean",
      "static GuestDeck.GuestCombatSafety.Applies(Game.Systems.AI.Combat.CombatUnit):System.Boolean",
      "static GuestDeck.GuestCombatSafety.Target(Game.Systems.AI.Combat.CombatUnit,Game.Systems.AI.Combat.CombatUnit&):System.Void",
      "static GuestDeck.GuestDeckSys.For(Game.Data.GameState):GuestDeck.GuestDeckSys",
      "static GuestDeck.HotelBarBeverages.CanCraft(Game.Systems.Crafting.MultiCrafterComp,Game.Systems.Crafting.Craftable,System.Boolean&):System.Boolean",
      "static GuestDeck.HotelBarBeverages.IsDrink(Game.Systems.Crafting.Craftable):System.Boolean",
      "static GuestDeck.HotelBarComp.IsBar(System.String):System.Boolean",
      "static GuestDeck.RescueTruce.BlockCrewFight(Game.Systems.AI.Combat.CombatUnit,Game.Systems.AI.Combat.CombatUnit,System.Boolean&):System.Boolean",
      "static GuestDeck.RescueTruce.Covers(Game.Systems.Creatures.BeingData):System.Boolean",
      "static GuestDeck.RescueTruce.FilterTarget(Game.Systems.AI.Combat.CombatUnit,Game.Systems.AI.Combat.CombatUnit&):System.Void",
      "static GuestDeck.RescueTruce.ProtectedPair(Game.Systems.Creatures.BeingData,Game.Systems.Creatures.BeingData):System.Boolean",
      "static GuestDeck.ServiceLocalStock.Bind(Game.Systems.Crafting.MultiCrafterComp,Game.Systems.Crafting.CraftingDemand):System.Void",
      "static GuestDeck.ServiceLocalStock.BindOrder(Game.Systems.Crafting.CraftingOrder):System.Void",
      "static GuestDeck.ServiceLocalStock.scopes:System.Runtime.CompilerServices.ConditionalWeakTable`2<Game.Systems.Crafting.CraftingDemand,GuestDeck.ServiceLocalStock+Scope>",
      "static GuestDeck.ServiceLocalStock.Service(Game.Systems.Crafting.MultiCrafterComp):System.Boolean",
      "static GuestDeck.SpaAppearance.Active(Game.Components.BeingLooksComp):System.Boolean",
      "static GuestDeck.SpaAppearance.BodyBounds(Game.Components.BeingLooksComp,Game.Constants.Facing+Type):UnityEngine.Rect",
      "static GuestDeck.SpaAppearance.CoverageForBody(UnityEngine.Rect,System.Char,System.Char):UnityEngine.Rect",
      "static GuestDeck.SpaAppearance.Position(Game.Components.BeingLooksComp,Game.Constants.Facing+Type,System.Boolean):System.Void",
      "static GuestDeck.SpaAppearance.RawBodyBounds(Game.Components.BeingLooksComp,Game.Constants.Facing+Type):UnityEngine.Rect",
      "static GuestDeck.SpaChanging.Changed(Game.Data.Being):System.Boolean",
      "static GuestDeck.TowelTests.IsTest(Game.Data.Being):System.Boolean",
      "static System.Linq.Enumerable.Any<GuestDeck.HotelBooking>(System.Collections.Generic.IEnumerable`1<GuestDeck.HotelBooking>,System.Func`2<GuestDeck.HotelBooking,System.Boolean>):System.Boolean",
      "static System.Linq.Enumerable.Any<GuestDeck.RescueIdentity>(System.Collections.Generic.IEnumerable`1<GuestDeck.RescueIdentity>,System.Func`2<GuestDeck.RescueIdentity,System.Boolean>):System.Boolean",
      "static System.String.op_Equality(System.String,System.String):System.Boolean",
      "static UnityEngine.Vector2.get_zero():UnityEngine.Vector2",
      "static UnityEngine.Vector2.op_Addition(UnityEngine.Vector2,UnityEngine.Vector2):UnityEngine.Vector2",
      "static UnityEngine.Vector2.op_Multiply(UnityEngine.Vector2,System.Single):UnityEngine.Vector2",
      "static UnityEngine.Vector2.op_Subtraction(UnityEngine.Vector2,UnityEngine.Vector2):UnityEngine.Vector2",
      "System.Collections.Generic.List`1+Enumerator<Game.Data.Being>",
      "System.Collections.Generic.List`1+Enumerator<Game.Data.Being>.get_Current():Game.Data.Being",
      "System.Collections.Generic.List`1+Enumerator<Game.Data.Being>.MoveNext():System.Boolean",
      "System.Collections.Generic.List`1<Game.Data.Being>.GetEnumerator():System.Collections.Generic.List`1+Enumerator<Game.Data.Being>",
      "System.Collections.Generic.List`1<System.UInt32>.Contains(System.UInt32):System.Boolean",
      "System.Func`2<GuestDeck.HotelBooking,System.Boolean>..ctor(System.Object,System.IntPtr):System.Void",
      "System.Func`2<GuestDeck.RescueIdentity,System.Boolean>..ctor(System.Object,System.IntPtr):System.Void",
      "System.IDisposable.Dispose():System.Void",
      "System.Nullable`1<System.Boolean>",
      "System.Nullable`1<System.Boolean>..ctor(System.Boolean):System.Void",
      "System.Nullable`1<System.Boolean>.GetValueOrDefault():System.Boolean",
      "System.Nullable`1<System.Int32>",
      "System.Nullable`1<System.Int32>..ctor(System.Int32):System.Void",
      "System.Nullable`1<System.Int32>.GetValueOrDefault():System.Int32",
      "System.Runtime.CompilerServices.ConditionalWeakTable`2<Game.Systems.Crafting.CraftingDemand,GuestDeck.ServiceLocalStock+Scope>.GetOrCreateValue(Game.Systems.Crafting.CraftingDemand):GuestDeck.ServiceLocalStock+Scope",
      "System.Runtime.CompilerServices.ConditionalWeakTable`2<Game.Systems.Crafting.CraftingDemand,GuestDeck.ServiceLocalStock+Scope>.TryGetValue(Game.Systems.Crafting.CraftingDemand,GuestDeck.ServiceLocalStock+Scope&):System.Boolean",
      "UnityEngine.Rect.get_center():UnityEngine.Vector2",
      "UnityEngine.Vector2",
      "UnityEngine.Vector2..ctor(System.Single,System.Single):System.Void",
    };
    static readonly Dictionary<string,string> harmonyNames=new Dictionary<string,string>{
      {"SpaAppearance.Position","__instance facing vertical"},
      {"ServiceLocalStock.BindOrder","__instance"},
      {"HotelBarBeverages.CanCraft","__instance craftable __result"},
      {"GuestCombatSafety.Target","__instance target"},
      {"RescueTruce.FilterTarget","__instance target"},
      {"RescueTruce.BlockCrewFight","attacker target __result"},
      {"ActiveDrinkProtection.Transfer","__instance who ctx __result"}
    };
    static string Short(Type type)=>type.Name.Split((char)96)[0];
    static string Name(MemberInfo m)=>m is Type t?Short(t):Short(m.DeclaringType)+"."+m.Name;
    MethodInfo method,lambda;
    Type closure;
    FieldInfo capture;
    string key;
    readonly HashSet<Instruction> covered=new HashSet<Instruction>();
    List<Instruction> code;
    internal static void Verify(MethodInfo method,string key)=>new HospitalityContract().Check(method,key);
    void Check(MethodInfo m,string role)
    {
      method=m;key=role;
      Require(!m.IsGenericMethod && m.DeclaringType.FullName=="GuestDeck."+role.Substring(0,role.LastIndexOf('.')) &&
        Name(m)==role && imports.Contains(Signature(m)) && !m.GetParameters().Any(p=>p.IsOut||p.IsIn),"signature");
      if(harmonyNames.TryGetValue(key,out var names))
        Require(string.Join(" ",m.GetParameters().Select(p=>p.Name))==names,"Harmony arguments");
      code=Read(m);
      bool drink=role=="ActiveDrinkProtection.Consumer";
      Require(m.GetMethodBody().ExceptionHandlingClauses.Count==(drink?1:0),"exception regions");
      foreach(var i in code)
      {
        if(i.Op=="ldstr")Require(role=="GuestBarComp.IsBarDefinition" &&
          i.Text=="Objects/GuestDeck/AutomatedBar","unexpected bar identifier");
        if(i.Op=="ldc.i4" && i.Value!=0 && i.Value!=1)
          Require((role=="SpaAppearance.BodyBounds" && i.Value==78) ||
            ((role=="HotelBarBeverages.IsDrink" || drink) && i.Value==-864063531),"unexpected decision constant");
        if(i.Member==null)continue;
        var type=i.Member as Type??i.Member.DeclaringType;
        if(type.DeclaringType==m.DeclaringType && (role=="RescueTruce.Covers" || role=="HotelLedger.IsHotelGuest"))
        {
          CheckCapture(i,type);continue;
        }
        Require(imports.Contains(Signature(i.Member)),"unrecognized API "+Name(i.Member));
        if(type.Namespace=="GuestDeck")Require(type.Assembly==m.Module.Assembly,"foreign receiver");
        if(type.Namespace?.StartsWith("Game.",StringComparison.Ordinal)==true || type.Namespace=="Game")
          Require(type.Assembly==typeof(Game.Data.GameState).Assembly,"unexpected Core type");
        if(type.FullName=="System.Linq.Enumerable")Require(type==typeof(Enumerable) && i.Member.Name=="Any","sequence lookup");
        i.Name=Name(i.Member);
      }
      if(drink)CheckLoop();
      if(closure!=null)CheckPredicate();
      Scenarios();
      Require(code.All(i=>i.Op=="nop"||covered.Contains(i)),"unexamined path");
    }
    void CheckCapture(Instruction i,Type type)
    {
      Require(closure==null||closure==type,"ambiguous closure");
      closure=type;
      if(i.Op=="newobj"){
        var ctor=(ConstructorInfo)i.Member;
        var init=Read(ctor).Where(x=>x.Op!="nop").ToArray();
        Require(ctor.GetParameters().Length==0 && type.BaseType==typeof(object) && type.TypeInitializer==null &&
          ctor.GetMethodBody().ExceptionHandlingClauses.Count==0 && init.Length==3 && init[0].Op=="ldarg" && init[0].Value==0 &&
          init[1].Op=="call" && Equals(init[1].Member,typeof(object).GetConstructor(Type.EmptyTypes)) && init[2].Op=="ret","closure allocation");
        i.Name="newCapture";
      }else if(i.Op=="ldftn"){
        Require(lambda==null,"duplicate predicate");
        lambda=(MethodInfo)i.Member;i.Name="predicate";
      }else{
        Require(i.Op=="stfld"||i.Op=="ldfld","unexpected closure access");
        var field=(FieldInfo)i.Member;
        Require(!field.IsStatic && field.FieldType==method.GetParameters()[0].ParameterType &&
          (capture==null||capture==field),"capture type");
        capture=field;i.Name="capture";
      }
    }
    void CheckPredicate()
    {
      bool rescue=key=="RescueTruce.Covers";
      Type item=method.Module.Assembly.GetType(rescue?"GuestDeck.RescueIdentity":"GuestDeck.HotelBooking",true);
      Require(capture!=null && lambda!=null && !lambda.IsStatic && !lambda.IsGenericMethod &&
        lambda.ReturnType==typeof(bool) && lambda.GetParameters().Select(p=>p.ParameterType).SequenceEqual(new[]{item}) &&
        lambda.GetMethodBody().ExceptionHandlingClauses.Count==0,"predicate signature");
      var outer=code;
      code=Read(lambda);
      foreach(var i in code)
      {
        Require(i.Op!="ldstr" && i.Op!="ldc.i4","unexpected identifier literal");
        if(i.Member==null)continue;
        if(Equals(i.Member,capture))i.Name="capture";
        else{
          Require(imports.Contains(Signature(i.Member)),"predicate member");
          i.Name=Name(i.Member);
        }
      }
      for(int n=0;n<2;n++){
        var s=new Scenario("closure","entry");
        s.Captured=rescue?"guest":"id";
        if(rescue){
          s.Add("RescueIdentity.BeingId entry",n==1?"id":"other");
          s.Add("BeingData.Id guest","id");
        }else{
          s.Add("HotelBooking.GuestIds entry","ids");
          s.Add("List.Contains ids id",B(n==1));
        }
        Run(s,B(n==1));
      }
      Require(code.All(i=>i.Op=="nop"||covered.Contains(i)),"predicate path");
      code=outer;
    }
    void CheckLoop()
    {
      var clause=method.GetMethodBody().ExceptionHandlingClauses[0];
      Require(clause.Flags==ExceptionHandlingClauseOptions.Finally,"missing disposal");
      bool Inside(Instruction i)=>i.Offset>=clause.TryOffset && i.Offset<clause.TryOffset+clause.TryLength;
      var cleanup=code.Where(i=>i.Offset>=clause.HandlerOffset && i.Offset<clause.HandlerOffset+clause.HandlerLength).ToArray();
      foreach(var i in cleanup)covered.Add(i);
      var body=cleanup.Where(i=>i.Op!="nop").ToArray();
      var move=code.Single(i=>i.Name=="Enumerator.MoveNext");
      var current=code.Single(i=>i.Name=="Enumerator.get_Current");
      Require(Inside(move)&&Inside(current)&&body.Length==4 && body[0].Op=="ldloca" && body[1].Op=="constrained." &&
        body[1].Member==typeof(List<Game.Data.Being>.Enumerator) && body[2].Op=="callvirt" &&
        body[2].Name=="IDisposable.Dispose" && body[3].Op=="endfinally","enumerator cleanup");
      disposeLocal=body[0].Value;
      foreach(var i in code.Where(Inside)){
        bool leave=i.Op=="leave";
        if(i.Op.StartsWith("br",StringComparison.Ordinal)||i.Op.StartsWith("bne",StringComparison.Ordinal)||leave)
          Require(Inside(code[i.Value])!=leave,"invalid loop exit");
        Require(i.Op!="ret","return bypasses disposal");
      }
    }
    int disposeLocal=-1;
    static string B(bool b)=>b?"1":"0";
    sealed class Scenario
    {
      internal readonly string[] Args;
      internal string Captured,ExpectedCapture;
      internal int Moves, Count=1;
      internal bool Iterates;
      internal readonly Dictionary<string,string> Values=new Dictionary<string,string>(StringComparer.Ordinal);
      internal Scenario(params string[] args){Args=args;}
      internal void Add(string call,string value)=>Values.Add(call,value);
      internal string Get(string call)
      {
        Require(Values.TryGetValue(call,out var result),"unexpected operand or call "+call);
        return result;
      }
    }
    // Each scenario supplies symbolic inputs and the only permitted external reads.
    // Track result addresses separately from values. Effects must match exactly.
    void Run(Scenario s,string result,string effect=null)
    {
      var stack=new Stack<string>();
      var locals=new Dictionary<int,string>();
      var used=new HashSet<string>();
      string Pop()=>stack.Pop();
      void Need(string value)=>Require(Pop()==value,"expected "+value);
      string address(int slot)=>"@"+slot;
      int Slot(string value)=>int.Parse(value.Substring(1));
      string Value(string x)=>x.StartsWith("@",StringComparison.Ordinal)?locals[Slot(x)]:x;
      bool Truth(){
        string x=Pop();
        Require(x!=null && !x.StartsWith("@",StringComparison.Ordinal),"address condition");
        return x!="null" && x!="0";
      }
      string observed=null;
      void Emit(string value){Require(observed==null,"multiple effects");observed=value;}
      int pc=0,steps=0;
      bool left=false;
      while(pc<code.Count)
      {
        Require(++steps<1024,"unbounded control flow");
        var i=code[pc++]; int k=i.Value;
        covered.Add(i);
        switch(i.Op)
        {
          case "nop":break;
          case "ldarg":stack.Push(s.Args[k]);break;
          case "ldloc":stack.Push(locals[k]);break;
          case "stloc":locals[k]=Pop();break;
          case "ldloca":stack.Push(address(k));break;
          case "initobj":
            Require(i.Member==typeof(bool?) || i.Member==typeof(int?),"unexpected object initialization");
            var ptr=Pop();Require(ptr.StartsWith("@",StringComparison.Ordinal),"nonlocal address");
            locals[Slot(ptr)]="0";break;
          case "ldnull":stack.Push("null");break;
          case "ldstr":stack.Push("lit:"+i.Text);break;
          case "ldc.i4":stack.Push(k.ToString(System.Globalization.CultureInfo.InvariantCulture));break;
          case "ldc.r4":stack.Push("float:"+i.Text);break;
          case "dup":stack.Push(stack.Peek());break;
          case "pop":Pop();break;
          case "br":pc=k;break;
          case "brtrue":if(Truth())pc=k;break;
          case "brfalse":if(!Truth())pc=k;break;
          case "ceq":stack.Push(B(Pop()==Pop()));break;
          case "beq":if(Pop()==Pop())pc=k;break;
          case "bne.un":if(Pop()!=Pop())pc=k;break;
          case "bge":case "blt":
            int right=int.Parse(Pop()),leftValue=int.Parse(Pop());
            if((leftValue>=right)==(i.Op=="bge"))pc=k;
            break;
          case "ldind.ref":Need("refTarget");stack.Push(s.Get("target"));break;
          case "stind.ref":case "stind.i4":case "stind.i1":
            string val=Pop();Emit(i.Op+" "+Pop()+" "+val);break;
          case "stelem":case "stelem.any":
            Require(i.Member==typeof(UnityEngine.Vector2),"offset element");
            var vector=Pop();var index=Pop();Emit("offset "+Pop()+" "+index+" "+vector);break;
          case "ldftn":Require(i.Name=="predicate","unexpected delegate");stack.Push("predicate");break;
          case "isinst":stack.Push(s.Get(i.Name+" "+Pop()));break;
          case "ldsfld":stack.Push(s.Get(i.Name));break;
          case "ldfld":
            if(i.Name=="capture"){Need("closure");Require(s.Captured!=null,"capture before assignment");stack.Push(s.Captured);}
            else stack.Push(s.Get(i.Name+" "+Pop()));
            break;
          case "stfld":
            var fieldValue=Pop();
            if(i.Name=="capture"){
              Need("closure");Require(s.Captured==null && fieldValue==s.ExpectedCapture,"unexpected capture");
              s.Captured=fieldValue;
            }else Emit(i.Name+" "+Pop()+" "+fieldValue);
            break;
          case "newobj":case "call":case "callvirt":
          {
            var fn=(MethodBase)i.Member;
            var ctor=i.Op=="newobj";
            Require(ctor==fn.IsConstructor,"constructor access");
            var args=new string[fn.GetParameters().Length+(!fn.IsStatic&&!ctor?1:0)];
            for(int n=args.Length-1;n>=0;n--)args[n]=Pop();
            if(i.Name=="newCapture"){
              Require(used.Add("closure"),"duplicate closure");stack.Push("closure");break;
            }
            if(i.Name=="Func..ctor"){
              Require(fn.DeclaringType.GetGenericArguments()[0]==lambda.GetParameters()[0].ParameterType &&
                args[0]=="closure" && args[1]=="predicate" && s.Captured!=null,"predicate binding");
              stack.Push("match");break;
            }
            if(i.Name=="Nullable..ctor"){stack.Push(args[0]);break;}
            if(i.Name=="Nullable.GetValueOrDefault"){stack.Push(Value(args[0]));break;}
            if(i.Name=="String.op_Equality"){stack.Push(B(args[0]==args[1]));break;}
            if(i.Name=="ConditionalWeakTable.TryGetValue")
            {
              Require(args[2].StartsWith("@",StringComparison.Ordinal),"nonlocal scope output");
              args[2]="out";
            }
            if(i.Name=="Rect.get_center")args[0]=Value(args[0]);
            if(i.Name=="Enumerator.MoveNext" || i.Name=="Enumerator.get_Current")
            {
              Require(disposeLocal>=0 && args[0]==address(disposeLocal) && Value(args[0])=="iterator","wrong enumerator");
              if(i.Name=="Enumerator.MoveNext"){
                Require(s.Iterates && ++s.Moves<=s.Count+1,"unexpected loop test");stack.Push(B(s.Moves<=s.Count));break;
              }
              Require(s.Moves>=1 && s.Moves<=s.Count,"invalid current");
              stack.Push(s.Moves<s.Count?"inactive":"candidate");break;
            }
            var call=i.Name+(args.Length==0?"":" "+string.Join(" ",args));
            if(i.Name=="ServiceLocalStock.Bind"){Emit(call);break;}
            if(i.Name=="ConditionalWeakTable.GetOrCreateValue")Require(used.Add("owner"),"duplicate scope creation");
            stack.Push(s.Get(call));break;
          }
          case "leave":
            Require(disposeLocal>=0 && locals[disposeLocal]=="iterator" && !left && stack.Count==0,"missing disposal");
            left=true;pc=k;break;
          case "ret":
            if(result!=null)Need(result);
            Require(stack.Count==0 && observed==effect,"wrong write or return");
            Require(!used.Contains("owner") || effect!=null,"unconditional scope creation");
            Require(!s.Iterates || (left && s.Moves==(result=="agent"?s.Count:s.Count+1)),"consumer loop exit");
            Require(s.ExpectedCapture==null || s.Captured==s.ExpectedCapture,"capture");
            return;
          default:throw new InvalidOperationException("unsupported operation "+i.Op);
        }
      }
      throw new InvalidOperationException("missing return");
    }

    void Scenarios()
    {
      void Cases(int bits,Action<Func<int,bool>> evaluate)
      {
        for(int mask=0;mask<(1<<bits);mask++)evaluate(n=>(mask&(1<<n))!=0);
      }
      switch(key)
      {
        case "GuestCombatSafety.Target":
          Cases(1,b=>{
            var s=new Scenario("actor","refTarget");
            s.Add("GuestCombatSafety.Applies actor",B(b(0)));
            Run(s,null,b(0)?"stind.ref refTarget null":null);
          });break;
        case "GuestCombatSafety.Applies":
          Cases(2,b=>{
            var s=new Scenario(b(0)?"actor":"null");
            s.Add("CombatUnit.get_Data actor","a");
            s.Add("RescueTruce.Covers "+(b(0)?"a":"null"),B(b(1)));
            Run(s,B(b(1)));
          });break;
        case "RescueTruce.FilterTarget":
        case "RescueTruce.BlockCrewFight":
          bool filter=key=="RescueTruce.FilterTarget";
          Cases(3,b=>{
            bool actor=filter||b(0);
            string target=b(1)?"target":"null";
            var s=filter?new Scenario("actor","refTarget"):new Scenario(actor?"actor":"null",target,"result");
            s.Add("target",target);
            s.Add("CombatUnit.get_Data actor","a");s.Add("CombatUnit.get_Data target","b");
            s.Add("RescueTruce.ProtectedPair "+(actor?"a":"null")+" "+(b(1)?"b":"null"),B(b(2)));
            Run(s,filter?null:B(!b(2)),!b(2)?null:filter?"stind.ref refTarget null":"stind.i1 result 0");
          });break;
        case "RescueTruce.ProtectedPair":
          Cases(6,b=>{
            var s=new Scenario(b(0)?"a":"null",b(1)?"b":"null");
            s.Add("RescueTruce.Covers a",B(b(2)));s.Add("RescueTruce.Covers b",B(b(3)));
            s.Add("BeingData.get_IsCrew a",B(b(4)));s.Add("BeingData.get_IsCrew b",B(b(5)));
            Run(s,B(b(0)&&b(1)&&((b(2)&&(b(5)||b(3)))||(b(3)&&b(4)))));
          });break;
        case "GuestDeckSys.For":
          var lookup=new Scenario("state");
          lookup.Add("GameState.Sys state","systems");lookup.Add("GameSystems.Get systems","hotel");
          Run(lookup,"hotel");break;
        case "RescueTruce.Covers":
          Cases(8,b=>{
            string who=b(0)?"guest":"null";
            var s=new Scenario(who){ExpectedCapture=who};
            s.Add("A.S",b(1)?"state":"null");s.Add("BeingData.Being guest",b(2)?"being":"null");
            s.Add("Being.get_IsAlive being",B(b(3)));s.Add("BeingData.get_IsGuest guest",B(b(4)));
            bool ready=b(0)&&b(1)&&b(2)&&b(3)&&b(4);
            if(ready)s.Add("GuestDeckSys.For state",b(5)?"system":"null");
            s.Add("GuestDeckSys.Bookings system","ledger");s.Add("BeingData.Id guest","id");
            s.Add("HotelLedger.IsHotelGuest ledger id",B(b(6)));
            s.Add("HotelLedger.Rescues ledger","rescues");s.Add("Enumerable.Any rescues match",B(b(7)));
            Run(s,B(ready&&b(5)&&(b(6)||b(7))));
          });break;
        case "HotelLedger.IsHotelGuest":
          Cases(3,b=>{
            var s=new Scenario("ledger","id"){ExpectedCapture="id"};
            s.Add("HotelLedger.Current ledger",b(0)?"booking":"null");
            s.Add("HotelBooking.GuestIds booking","ids");s.Add("List.Contains ids id",B(b(1)));
            s.Add("HotelLedger.History ledger","history");s.Add("Enumerable.Any history match",B(b(2)));
            Run(s,B((b(0)&&b(1))||b(2)));
          });break;
        default:ServiceCases();break;
      }
    }
    void ServiceCases()
    {
      void Cases(int bits,Action<Func<int,bool>> evaluate)
      {
        for(int mask=0;mask<(1<<bits);mask++)evaluate(n=>(mask&(1<<n))!=0);
      }
      switch(key)
      {
        case "ServiceLocalStock.BindOrder":
          var order=new Scenario("order");
          order.Add("CraftingOrder.Crafter order","crafter");order.Add("CraftingOrder.Demand order","demand");
          Run(order,null,"ServiceLocalStock.Bind crafter demand");break;
        case "ServiceLocalStock.Bind":
          Cases(3,b=>{
            var s=new Scenario("crafter",b(0)?"demand":"null");
            s.Add("ServiceLocalStock.Service crafter",B(b(1)));s.Add("ServiceLocalStock.scopes","scopes");
            s.Add("ConditionalWeakTable.TryGetValue scopes demand out",B(b(2)));
            s.Add("ConditionalWeakTable.GetOrCreateValue scopes demand","scope");
            Run(s,null,b(0)&&(b(1)||b(2))?"Scope.Owner scope crafter":null);
          });break;
        case "HotelBarBeverages.CanCraft":
          Cases(3,b=>{
            var s=new Scenario("crafter","recipe","result");
            s.Add("BaseComponent.Tile crafter",b(0)?"tile":"null");s.Add("Entity.DefinitionId tile","id");
            s.Add("GuestBarComp.IsBarDefinition "+(b(0)?"id":"null"),B(b(1)));
            if(b(1))s.Add("HotelBarBeverages.IsDrink recipe",B(b(2)));
            Run(s,B(!b(1)),b(1)?"stind.i1 result "+B(b(2)):null);
          });break;
        case "GuestBarComp.IsBarDefinition":
          Cases(2,b=>{
            string id=b(0)?"lit:Objects/GuestDeck/AutomatedBar":"other";
            var s=new Scenario(id);s.Add("HotelBarComp.IsBar "+id,B(b(1)));
            Run(s,B(b(0)||b(1)));
          });
          var missing=new Scenario("null");
          missing.Add("HotelBarComp.IsBar null","0");Run(missing,"0");
          break;
        case "HotelBarBeverages.IsDrink":
          foreach(string group in new[]{"0","1","2345","-42"})
          Cases(4,b=>{
            var s=new Scenario(b(0)?"recipe":"null");
            s.Add("Craftable.get_ProductDef recipe",b(1)?"product":"null");
            s.Add("Def.MatType product",b(2)?"type":"null");
            s.Add("MatType.GroupH type",b(3)?"-864063531":group);
            Run(s,B(b(0)&&b(1)&&b(2)&&b(3)));
          });break;
        case "ActiveDrinkProtection.Transfer":
          Cases(4,b=>{
            var s=new Scenario("pile",b(1)?"owner":"other","context","result");
            s.Add("ActiveDrinkProtection.Consumer pile",b(0)?"consumer":"null");
            s.Add("BaseComponent.Being consumer","owner");
            s.Add("AIGoal context",b(2)?"goal":"null");
            s.Add("AIGoal.get_Agent goal",b(3)?"consumer":"otherAgent");
            bool pass=!b(0)||b(1)||(b(2)&&b(3));
            Run(s,B(pass),pass?null:"stind.i4 result 0");
          });break;
        case "ActiveDrinkProtection.Consumer":
          // Exercise all preconditions separately from all per-being decisions.
          foreach(string group in new[]{"0","1","2345","-42"})
          Cases(7,b=>{
            bool scan=b(0)&&b(1)&&b(2)&&b(3)&&b(4)&&(!b(5)||b(6));
            var s=new Scenario(b(0)?"pile":"null"){Iterates=scan};
            s.Add("UnstoredMatComp.Type pile",b(1)?"type":"null");
            s.Add("MatType.GroupH type",b(2)?"-864063531":group);
            s.Add("BaseComponent.get_Entity pile","entity");s.Add("Entity.IsActive entity",B(b(3)));
            s.Add("UnstoredMatComp.get_StackSize pile",B(b(4)));
            s.Add("UnstoredMatComp.get_IsAddedToInventory pile",B(b(5)));
            s.Add("Entity.get_IsCarriedByAny entity",B(b(6)));
            if(scan)Scan(s,true,true,true,true,1);
            Run(s,scan?"agent":"null");
          });
          Cases(4,b=>{
            for(int action=0;action<3;action++)
            for(int count=0;count<=2;count++){
              var s=new Scenario("pile"){Iterates=true,Count=count};
              s.Add("UnstoredMatComp.Type pile","type");s.Add("MatType.GroupH type","-864063531");
              s.Add("BaseComponent.get_Entity pile","entity");s.Add("Entity.IsActive entity","1");
              s.Add("UnstoredMatComp.get_StackSize pile",count==1?"2":"100");s.Add("UnstoredMatComp.get_IsAddedToInventory pile","0");
              Scan(s,b(0),b(1),b(2),b(3),action);
              Run(s,count>0&&b(0)&&b(1)&&b(2)&&b(3)&&action!=0?"agent":"null");
            }
          });break;
        case "SpaAppearance.Active":
          Cases(2,b=>{
            var s=new Scenario("looks");s.Add("BaseComponent.Being looks","being");
            s.Add("TowelTests.IsTest being",B(b(0)));s.Add("SpaChanging.Changed being",B(b(1)));
            Run(s,B(b(0)||b(1)));
          });break;
        case "SpaAppearance.BodyBounds":
          Cases(1,b=>{
            var s=new Scenario("looks","facing");
            s.Add("SpaAppearance.RawBodyBounds looks facing","raw");
            s.Add("BeingLooksComp.Looks looks","parts");s.Add("BeingLooks.BodyType parts","shape");
            s.Add("BaseComponent.Being looks","being");s.Add("Being.get_Data being","data");
            s.Add("BeingData.Body data","body");s.Add("Body.Sex body",b(0)?"sex":"null");
            s.Add("BeingSex.TypeChar sex","sexChar");
            s.Add("SpaAppearance.CoverageForBody raw shape "+(b(0)?"sexChar":"78"),"bounds");
            Run(s,"bounds");
          });break;
        case "SpaAppearance.Position":
          Cases(5,b=>{
            var s=new Scenario("looks","facing",B(b(0)));
            if(b(0))s.Add("SpaAppearance.Active looks",B(b(1)));
            bool active=b(0)&&b(1);
            if(active)s.Add("BeingLooksComp.Looks looks","parts");
            s.Add("LookPartTypeDef.get_Body","bodyKey");s.Add("LookPartTypeDef.get_Clothing","clothingKey");
            s.Add("BeingLooks.Get parts bodyKey",b(4)?"body":"null");
            s.Add("BeingLooks.Get parts clothingKey",b(2)?"clothing":"null");
            if(active&&b(2))s.Add("BeingLooksComp.SpriteSetFor looks facing 1",b(3)?"sprites":"null");
            bool position=active&&b(2)&&b(3);
            if(position)s.Add("SpaAppearance.BodyBounds looks facing","bounds");
            s.Add("LookPart.Scale body","scale");s.Add("AnimatedSpriteSet.Offsets sprites","offsets");
            s.Add("LookPart.Index clothing","index");s.Add("LookPart.Offset body","origin");
            s.Add("Vector2.get_zero","zero");s.Add("Rect.get_center bounds","center");
            s.Add("Vector2..ctor float:0.5 float:0.5","half");
            s.Add("Vector2.op_Subtraction center half","shift");
            s.Add("Vector2.op_Multiply shift "+(b(4)?"scale":"float:1"),"scaled");
            s.Add("Vector2.op_Addition "+(b(4)?"origin":"zero")+" scaled","vector");
            Run(s,null,position?"offset offsets index vector":null);
          });break;
        default:throw new InvalidOperationException("unknown role "+key);
      }
    }
    static void Scan(Scenario s,bool active,bool alive,bool agent,bool matches,int action)
    {
      s.Add("BaseComponent.S pile","state");s.Add("GameState.get_Beings state","beings");
      s.Add("Beings.Alive beings","list");s.Add("List.GetEnumerator list","iterator");
      s.Add("Entity.IsActive inactive","0");s.Add("Entity.IsActive candidate",B(active));s.Add("Being.get_IsAlive candidate",B(alive));
      s.Add("Being.AIAgent candidate",agent?"agent":"null");
      s.Add("AIAgentComp.BB agent","bb");s.Add("AIAgentBlackboard.TargetEntity bb",matches?"entity":"other");
      s.Add("AIAgentComp.get_CurrentAction agent","action");
      s.Add("AIActionConsumeDrink action",action==1?"drink":"null");
      s.Add("AIActionFindTable action",action==2?"table":"null");
    }
  }
}



