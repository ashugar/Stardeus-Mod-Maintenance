using Mono.Cecil;
using Mono.Cecil.Cil;
using System.Security.Cryptography;
using System.Text.Json;

if(args.Length!=3) throw new ArgumentException("source output mutation");
var source=Path.GetFullPath(args[0]);var output=Path.GetFullPath(args[1]);var mode=args[2];
if(source==output||File.Exists(output)) throw new InvalidOperationException("new-private-copy-required");
var resolver=new DefaultAssemblyResolver();resolver.AddSearchDirectory(Path.GetDirectoryName(source)!);
using var module=ModuleDefinition.ReadModule(source,new ReaderParameters{AssemblyResolver=resolver,InMemory=true});
if(mode=="diagnostic-callee-effect"){
 var diagnostic=module.GetType("KL.Utils.D").Methods.Single(m=>m.Name=="Err"&&m.Parameters.Count==3&&m.Parameters[0].ParameterType.FullName=="System.String");
 var extra=new FieldDefinition("FixtureExtraEffect",FieldAttributes.Public|FieldAttributes.Static,module.TypeSystem.Int32);diagnostic.DeclaringType.Fields.Add(extra);
 var end=diagnostic.Body.Instructions.Last(i=>i.OpCode==OpCodes.Ret);diagnostic.Body.GetILProcessor().InsertBefore(end,Instruction.Create(OpCodes.Ldc_I4_1));diagnostic.Body.GetILProcessor().InsertBefore(end,Instruction.Create(OpCodes.Stsfld,extra));
 Directory.CreateDirectory(Path.GetDirectoryName(output)!);module.Write(output);
 File.WriteAllText(output+".json",JsonSerializer.Serialize(new{mode,source,sourceSHA256=Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(source))),output,outputSHA256=Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(output)))},new JsonSerializerOptions{WriteIndented=true}));return;
}
if(mode=="signal-delivery"||mode=="signal-stale-count"){
 var signal=module.Types.Single(t=>t.Namespace=="KL.Signals"&&t.Name.StartsWith("Signal1"));
 var send=signal.Methods.Single(m=>m.Name=="Send");
 if(mode=="signal-delivery"){
  send.Body.Instructions.Clear();send.Body.ExceptionHandlers.Clear();send.Body.Variables.Clear();send.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
 }else{
  var counts=send.Body.Instructions.Where(i=>i.Operand is MethodReference m&&m.Name=="get_Count").ToArray();
  if(counts.Length!=2)throw new InvalidOperationException("signal-count-shape");
  var store=counts[0].Next;
  var local=store.OpCode.Code switch{Code.Stloc_0=>send.Body.Variables[0],Code.Stloc_1=>send.Body.Variables[1],Code.Stloc_2=>send.Body.Variables[2],Code.Stloc_3=>send.Body.Variables[3],Code.Stloc or Code.Stloc_S=>(VariableDefinition)store.Operand,_=>throw new InvalidOperationException("snapshot-local-not-found")};
  var pop=Instruction.Create(OpCodes.Pop);send.Body.GetILProcessor().InsertAfter(counts[1],pop);
  send.Body.GetILProcessor().InsertAfter(pop,Instruction.Create(OpCodes.Ldloc,local));
 }
 Directory.CreateDirectory(Path.GetDirectoryName(output)!);module.Write(output);
 File.WriteAllText(output+".json",JsonSerializer.Serialize(new{kind="independent private signal fixture",mode,source,sourceSHA256=Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(source))),output,outputSHA256=Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(output)))},new JsonSerializerOptions{WriteIndented=true}));
 Console.WriteLine("prepared "+mode);return;
}
var jobs=module.GetType("Game.Systems.Mental.Jobs");var slot=module.GetType("Game.Systems.Mental.JobSlot");
var add=jobs.Methods.Single(m=>m.Name=="AddJob"&&m.Parameters.Count==2&&m.Parameters[1].ParameterType.FullName=="System.Byte");
var notes=new List<string>();
bool Field(Instruction i,string type,string name)=>i.Operand is FieldReference f&&f.DeclaringType.FullName==type&&f.Name==name;
bool Call(Instruction i,string type,string name)=>i.Operand is MethodReference m&&m.DeclaringType.FullName==type&&m.Name==name;
void SetInt(Instruction i,int n){i.OpCode=OpCodes.Ldc_I4;i.Operand=n;}
void Widen(MethodDefinition method){
 foreach(var i in method.Body.Instructions){
  var n=i.OpCode.Name;
  if(n.EndsWith(".s")&&(i.OpCode.FlowControl==FlowControl.Branch||i.OpCode.FlowControl==FlowControl.Cond_Branch)){
   var field=typeof(OpCodes).GetFields().SingleOrDefault(f=>f.FieldType==typeof(OpCode)&&((OpCode)f.GetValue(null)!).Name==n[..^2]);
   if(field==null)throw new InvalidOperationException("unsupported-short-branch");i.OpCode=(OpCode)field.GetValue(null)!;
  }
 }
}
void LocalShift(MethodDefinition method){
 foreach(var i in method.Body.Instructions){
  var name=i.OpCode.Name;
  if(name.StartsWith("ldloc.")||name.StartsWith("stloc.")){
   var suffix=name[6..];if(int.TryParse(suffix,out var index)){i.Operand=method.Body.Variables[index];i.OpCode=name.StartsWith("ldloc.")?OpCodes.Ldloc:OpCodes.Stloc;}
  }
 }
 method.Body.Variables.Insert(0,new VariableDefinition(module.TypeSystem.Object));method.Body.InitLocals=true;
}
void ReturnOnly(MethodDefinition method,bool? value=null){
 method.Body.Instructions.Clear();method.Body.ExceptionHandlers.Clear();method.Body.Variables.Clear();
 if(value.HasValue)method.Body.Instructions.Add(Instruction.Create(value.Value?OpCodes.Ldc_I4_1:OpCodes.Ldc_I4_0));
 method.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
}
switch(mode){
 case "mvid":module.Mvid=Guid.NewGuid();notes.Add("identity only");break;
 case "harmless-rebuild":
  module.Mvid=Guid.NewGuid();
  module.Types.Insert(1,new TypeDefinition("ValidationFixture","UnrelatedType",TypeAttributes.NotPublic|TypeAttributes.Class,module.TypeSystem.Object));
  jobs.Fields.Insert(0,new FieldDefinition("UnrelatedFixtureField",FieldAttributes.Private|FieldAttributes.Static,module.TypeSystem.Int32));
  Widen(add);LocalShift(add);add.Body.Instructions.Insert(0,Instruction.Create(OpCodes.Nop));
  notes.Add("new MVID; inserted unrelated type/field changes tokens; local renumbering; widened branches; harmless nop");break;
 case "priority":
  SetInt(add.Body.Instructions.Single(i=>i.OpCode==OpCodes.Stfld&&Field(i,slot.FullName,"Priority")).Previous,4);break;
 case "level":
  var setLevel=add.Body.Instructions.Single(i=>Call(i,slot.FullName,"set_Level"));SetInt(setLevel.Previous,2);break;
 case "hit-reference":
  var hitReturn=add.Body.Instructions.First(i=>i.OpCode==OpCodes.Ret);
  add.Body.GetILProcessor().InsertBefore(hitReturn,Instruction.Create(OpCodes.Pop));
  add.Body.GetILProcessor().InsertBefore(hitReturn,Instruction.Create(OpCodes.Ldnull));break;
 case "hit-write":
  var hit=add.Body.Instructions.First(i=>i.OpCode==OpCodes.Ret);
  add.Body.GetILProcessor().InsertBefore(hit,Instruction.Create(OpCodes.Dup));
  add.Body.GetILProcessor().InsertBefore(hit,Instruction.Create(OpCodes.Ldc_I4_5));
  add.Body.GetILProcessor().InsertBefore(hit,Instruction.Create(OpCodes.Stfld,slot.Fields.Single(f=>f.Name=="Priority")));break;
 case "owner":
  var own=add.Body.Instructions.Single(i=>i.OpCode==OpCodes.Stfld&&Field(i,slot.FullName,"Owner"));
  // Replace the source Jobs.Owner field read, leaving a null owned slot.
  var read=own.Previous;if(!Field(read,jobs.FullName,"Owner"))throw new InvalidOperationException("owner-shape");
  read.OpCode=OpCodes.Pop;read.Operand=null;add.Body.GetILProcessor().InsertAfter(read,Instruction.Create(OpCodes.Ldnull));break;
 case "missing-add":
  add.Name="AddJob_AbsentFixture";break;
 case "static-add":
  add.IsStatic=true;add.HasThis=false;break;
 case "generic-add":
  add.GenericParameters.Add(new GenericParameter("UnexpectedFixtureType",add));break;
 case "complexity":
  for(int i=0;i<9000;i++)add.Body.Instructions.Insert(0,Instruction.Create(OpCodes.Nop));break;
 case "extra-effect":
  var counter=new FieldDefinition("FixtureExtraEffect",FieldAttributes.Public|FieldAttributes.Static,module.TypeSystem.Int32);jobs.Fields.Add(counter);
  var end=add.Body.Instructions.Last(i=>i.OpCode==OpCodes.Ret);
  add.Body.GetILProcessor().InsertBefore(end,Instruction.Create(OpCodes.Ldc_I4_1));
  add.Body.GetILProcessor().InsertBefore(end,Instruction.Create(OpCodes.Stsfld,counter));break;
 case "tryjob-indirect-owner":
 case "add-indirect-owner":
  var affected=mode.StartsWith("tryjob")?jobs.Methods.Single(m=>m.Name=="TryJob"):add;
  var ret=affected.Body.Instructions.Last(i=>i.OpCode==OpCodes.Ret);
  affected.Body.GetILProcessor().InsertBefore(ret,Instruction.Create(OpCodes.Ldarg_0));
  affected.Body.GetILProcessor().InsertBefore(ret,Instruction.Create(OpCodes.Ldflda,jobs.Fields.Single(f=>f.Name=="Owner")));
  affected.Body.GetILProcessor().InsertBefore(ret,Instruction.Create(OpCodes.Ldnull));
  affected.Body.GetILProcessor().InsertBefore(ret,Instruction.Create(OpCodes.Stind_Ref));break;
 case "owner-after-level":
  var ownerStore=add.Body.Instructions.Single(i=>i.OpCode==OpCodes.Stfld&&Field(i,slot.FullName,"Owner"));
  var ownerBlock=new[]{ownerStore.Previous.Previous.Previous,ownerStore.Previous.Previous,ownerStore.Previous,ownerStore};
  if(ownerBlock[0].OpCode.Code is not (Code.Ldloc_0 or Code.Ldloc_1 or Code.Ldloc_2 or Code.Ldloc_3 or Code.Ldloc or Code.Ldloc_S))throw new InvalidOperationException("owner-block-shape");
  var levelCall=add.Body.Instructions.Single(i=>Call(i,slot.FullName,"set_Level"));
  foreach(var i in ownerBlock)add.Body.Instructions.Remove(i);
  foreach(var i in ownerBlock){add.Body.GetILProcessor().InsertAfter(levelCall,i);levelCall=i;}break;
 case "ambiguous-add":
  var duplicate=new MethodDefinition(add.Name,add.Attributes,add.ReturnType);
  foreach(var p in add.Parameters)duplicate.Parameters.Add(new ParameterDefinition(p.Name,p.Attributes,p.ParameterType));
  duplicate.Body.Instructions.Add(Instruction.Create(OpCodes.Ldnull));duplicate.Body.Instructions.Add(Instruction.Create(OpCodes.Throw));
  jobs.Methods.Add(duplicate);break;
 case "slot-internal":
  var ctor=slot.Methods.Single(m=>m.IsConstructor&&!m.IsStatic&&m.Parameters.Count==1);
  var write=ctor.Body.Instructions.Single(i=>i.OpCode==OpCodes.Stfld&&Field(i,slot.FullName,"IsInternal"));
  ctor.Body.GetILProcessor().InsertBefore(write,Instruction.Create(OpCodes.Ldc_I4_0));
  ctor.Body.GetILProcessor().InsertBefore(write,Instruction.Create(OpCodes.Ceq));break;
 case "callback-after-refresh":
  var setter=slot.Methods.Single(m=>m.Name=="set_Level");
  var callbackCall=setter.Body.Instructions.Single(i=>Call(i,"Game.Systems.UIUX.BCallback","Invoke"));
  var callbackField=setter.Body.Instructions.Single(i=>i.OpCode==OpCodes.Ldfld&&Field(i,slot.FullName,"changedB"));
  var callbackStart=callbackField.Previous;var callbackEnd=setter.Body.Instructions.IndexOf(callbackCall);
  var callbackBlock=setter.Body.Instructions.Skip(setter.Body.Instructions.IndexOf(callbackStart)).Take(callbackEnd-setter.Body.Instructions.IndexOf(callbackStart)+1).ToArray();
  var finalReturn=setter.Body.Instructions.Last(i=>i.OpCode==OpCodes.Ret);
  foreach(var i in callbackBlock)if(i.OpCode.FlowControl==FlowControl.Branch)i.Operand=finalReturn;
  foreach(var i in callbackBlock)setter.Body.Instructions.Remove(i);
  foreach(var i in setter.Body.Instructions)if(ReferenceEquals(i.Operand,finalReturn))i.Operand=callbackStart;
  foreach(var i in callbackBlock)setter.Body.GetILProcessor().InsertBefore(finalReturn,i);
  Widen(setter);break;
 case "contains-early-false":
  var containsMethod=module.GetType("Game.Systems.Mental.JobAffinities").Methods.Single(m=>m.Name=="Contains");
  var positive=containsMethod.Body.Instructions.Single(i=>i.OpCode==OpCodes.Ldc_I4_1&&i.Next.OpCode==OpCodes.Ret);
  var processor=containsMethod.Body.GetILProcessor();
  processor.InsertBefore(positive,Instruction.Create(OpCodes.Ldloc,containsMethod.Body.Variables[0]));
  processor.InsertBefore(positive,Instruction.Create(OpCodes.Ldc_I4_0));
  processor.InsertBefore(positive,Instruction.Create(OpCodes.Bgt,positive));
  processor.InsertBefore(positive,Instruction.Create(OpCodes.Ldc_I4_0));
  processor.InsertBefore(positive,Instruction.Create(OpCodes.Ret));Widen(containsMethod);break;
 case "diagnostic-wrong-overload":
  var errCall=add.Body.Instructions.Single(i=>Call(i,"KL.Utils.D","Err"));
  var diagnosticType=((MethodReference)errCall.Operand).Resolve().DeclaringType;
  var other=diagnosticType.Methods.Single(m=>m.Name=="Err"&&m.Parameters.Count==2&&m.Parameters[0].ParameterType.FullName=="System.String");
  add.Body.GetILProcessor().InsertBefore(errCall,Instruction.Create(OpCodes.Pop));errCall.Operand=module.ImportReference(other);break;
 case "diagnostic-foreign":
  Directory.CreateDirectory(Path.GetDirectoryName(output)!);
  using(var foreign=ModuleDefinition.CreateModule("FixtureForeignDiagnostic",ModuleKind.Dll)){
   var fakeType=new TypeDefinition("KL.Utils","D",TypeAttributes.Public|TypeAttributes.Class,foreign.TypeSystem.Object);foreign.Types.Add(fakeType);
   var fake=new MethodDefinition("Err",MethodAttributes.Public|MethodAttributes.Static,foreign.TypeSystem.Void);
   fake.Parameters.Add(new ParameterDefinition(foreign.TypeSystem.String));fake.Parameters.Add(new ParameterDefinition(foreign.TypeSystem.Object));fake.Parameters.Add(new ParameterDefinition(foreign.TypeSystem.Object));fake.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));fakeType.Methods.Add(fake);
   foreign.Write(Path.Combine(Path.GetDirectoryName(output)!,"FixtureForeignDiagnostic.dll"));
   add.Body.Instructions.Single(i=>Call(i,"KL.Utils.D","Err")).Operand=module.ImportReference(fake);
  }break;
 case "ability-any":
  var sync=jobs.Methods.Single(m=>m.Name=="SyncWithAbilities");
  var any=sync.Body.Instructions.Where(i=>Call(i,"Game.Systems.Mental.JobType","get_RequireAnyAbilities")||Field(i,"Game.Systems.Mental.JobType","RequireAnyAbilities")).ToArray();
  if(any.Length==0)throw new InvalidOperationException("ability-getter-not-found");
  foreach(var i in any){sync.Body.GetILProcessor().InsertAfter(i,Instruction.Create(OpCodes.Ceq));sync.Body.GetILProcessor().InsertAfter(i,Instruction.Create(OpCodes.Ldc_I4_0));}
  Widen(sync);break;
 case "affinity-precedence":
  var affinity=module.GetType("Game.Systems.Mental.JobAffinities").Methods.Single(m=>m.Name=="ApplyToNewSlot");
  var loves=Convert.ToInt32(module.GetType("Game.Systems.Mental.JobAffinityFlags").Fields.Single(f=>f.Name=="Loves").Constant);
  var mask=(~loves)&255;
  var masks=affinity.Body.Instructions.Where(i=>i.OpCode==OpCodes.Ldc_I4_S&&Convert.ToInt32(i.Operand)==mask||i.OpCode==OpCodes.Ldc_I4&&Equals(i.Operand,mask)).ToArray();
  if(masks.Length==0)throw new InvalidOperationException("affinity-mask-not-found");foreach(var i in masks)SetInt(i,255);break;
 case "skill-refresh":
  ReturnOnly(module.GetType("Game.Systems.Stats.SkillStatSource").Methods.Single(m=>m.Name=="Refresh"));break;
 case "skill-wrong-stat":
  var refresh=module.GetType("Game.Systems.Stats.SkillStatSource").Methods.Single(m=>m.Name=="Refresh");
  var key=refresh.Body.Instructions.Single(i=>i.OpCode==OpCodes.Ldfld&&i.Operand is FieldReference f&&f.Name=="StatIdH");
  key.OpCode=OpCodes.Pop;key.Operand=null;refresh.Body.GetILProcessor().InsertAfter(key,Instruction.Create(OpCodes.Ldc_I4_0));Widen(refresh);break;
 case "age-admission":
  ReturnOnly(module.Types.Single(t=>t.Name=="JobAges").Methods.Single(m=>m.Name=="IsTooYoungFor"),false);break;
 case "age-access":
  var ageGetter=slot.Methods.Single(m=>m.Name=="get_TooYoung");
  ageGetter.Attributes=(ageGetter.Attributes & ~MethodAttributes.MemberAccessMask)|MethodAttributes.Assembly;break;
 case "age-flag":
  ReturnOnly(slot.Methods.Single(m=>m.Name=="get_TooYoung"),false);break;
 case "work-age":
  slot.Methods.Single(m=>m.Name=="get_IsDoable").Body.Instructions.Single(i=>i.Operand is MethodReference m&&m.Name=="get_TooYoung").Operand=slot.Methods.Single(m=>m.Name=="get_Incapable");break;
 case "baby-owner":
  ReturnOnly(jobs.Methods.Single(m=>m.Name=="get_IsOwnerBaby"),false);break;
 case "combat-work":
  foreach(var call in module.Types.Single(t=>t.Name=="Body").Methods.Single(m=>m.Name=="ValidateAttackMethods").Body.Instructions.Where(i=>i.Operand is MethodReference m&&m.Name=="CanFightWith"))
   call.Operand=jobs.Methods.Single(m=>m.Name=="CanDo"&&m.Parameters.Count==1&&m.Parameters[0].ParameterType.FullName=="System.Int32");
  break;
 case "attack-refresh":
  ReturnOnly(module.Types.Single(t=>t.Name=="Body").Methods.Single(m=>m.Name=="ValidateAttackMethods"));break;
 case "action-availability":
  ReturnOnly(module.GetType("Game.Systems.AI.AIAction").Methods.Single(m=>m.Name=="IsAvailableFor"),true);break;
 case "action-index":
  var index=module.Types.Single(t=>t.Name=="AIActionIndex");ReturnOnly(index.Methods.Single(m=>m.Name=="MarkDirty"));break;
 case "foreign-symbol":
  Directory.CreateDirectory(Path.GetDirectoryName(output)!);
  using(var foreign=ModuleDefinition.CreateModule("FixtureForeignContracts",ModuleKind.Dll)){
   var fakeType=new TypeDefinition("Game.Systems.Mental","JobAffinities",TypeAttributes.Public|TypeAttributes.Class,foreign.TypeSystem.Object);
   foreign.Types.Add(fakeType);
   var contains=module.GetType("Game.Systems.Mental.JobAffinities").Methods.Single(m=>m.Name=="Contains");
   var fake=new MethodDefinition("Contains",MethodAttributes.Public|MethodAttributes.Static,foreign.TypeSystem.Boolean);
   foreach(var p in contains.Parameters)fake.Parameters.Add(new ParameterDefinition(p.Name,p.Attributes,foreign.ImportReference(p.ParameterType)));
   fake.Body.Instructions.Add(Instruction.Create(OpCodes.Ldc_I4_0));fake.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));fakeType.Methods.Add(fake);
   var foreignPath=Path.Combine(Path.GetDirectoryName(output)!,"FixtureForeignContracts.dll");foreign.Write(foreignPath);
   var imported=module.ImportReference(fake);
   var apply=module.GetType("Game.Systems.Mental.JobAffinities").Methods.Single(m=>m.Name=="Apply");
   int replacements=0;foreach(var i in apply.Body.Instructions.Where(i=>Call(i,"Game.Systems.Mental.JobAffinities","Contains"))){i.Operand=imported;replacements++;}
   if(replacements!=2)throw new InvalidOperationException("foreign-replacement-count");notes.Add("two flag membership calls redirected to same-fullname foreign assembly method with identical signature but false result");
  }break;
 case "coordinated-affinity-enum":
  var flags=module.GetType("Game.Systems.Mental.JobAffinityFlags");flags.Fields.Single(f=>f.Name=="Loves").Constant=(byte)4;
  var flagMethods=module.GetType("Game.Systems.Mental.JobAffinities").Methods.Where(m=>m.Name=="Apply"||m.Name=="ApplyToNewSlot")
   .Concat(slot.Methods.Where(m=>m.Name=="get_Loves")).ToArray();
  int changed=0;foreach(var method in flagMethods)foreach(var i in method.Body.Instructions){
   if(i.OpCode==OpCodes.Ldc_I4_2){SetInt(i,4);changed++;}
   else if(i.OpCode==OpCodes.Ldc_I4&&Equals(i.Operand,253)){SetInt(i,251);changed++;}
  }
  if(changed<3)throw new InvalidOperationException("coordinated-enum-change-count");notes.Add("Loves metadata and native getter/apply/mask literals coherently change2to4 while compiled recovery copy remains2");break;
 default:throw new ArgumentException("unknown-mutation");
}
Directory.CreateDirectory(Path.GetDirectoryName(output)!);module.Write(output);
var result=new{kind="independent private native fixture",mode,source,sourceSHA256=Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(source))),output,outputSHA256=Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(output))),notes};
File.WriteAllText(output+".json",JsonSerializer.Serialize(result,new JsonSerializerOptions{WriteIndented=true}));
Console.WriteLine(JsonSerializer.Serialize(result));
