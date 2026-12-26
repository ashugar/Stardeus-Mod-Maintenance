using Mono.Cecil;
using Mono.Cecil.Cil;
partial class Program {
static void AddCurrentCases(List<(string,Action<ModuleDefinition>,bool,bool)> cases) {
 using var native=ModuleDefinition.ReadModule(Path.Combine(managed,"Game.dll"));
 if(!Build(native).Body.Instructions.Any(i=>i.Operand is MethodReference r&&r.Name=="get_CarriesLots"))return;
 void Add(string name,Action<ModuleDefinition> edit)=>cases.Add((name,edit,false,true));
 Add("lots-inverted-label-arm",m=>{var i=Call(Build(m),"get_CarriesLots").Next;i.OpCode=OpCodes.Brfalse;});
 Add("lots-predicate-other-material",m=>{var b=Build(m);Before(b,Call(b,"get_CarriesLots"),Instruction.Create(OpCodes.Pop),Instruction.Create(OpCodes.Ldnull));});
 Add("lots-helper-other-material",m=>{var b=Build(m);Before(b,Call(b,"StorageLotTag"),Instruction.Create(OpCodes.Pop),Instruction.Create(OpCodes.Ldnull));});
 Add("lots-helper-other-storage",m=>{var b=Build(m);var helper=Call(b,"StorageLotTag");var i=helper.Previous.Previous.Previous; // storage field load, located by symbolic type below
 i=b.Body.Instructions.TakeWhile(x=>x!=helper).Last(x=>x.Operand is FieldReference f&&f.FieldType.FullName=="Game.Components.MatStorageComp");b.Body.GetILProcessor().InsertAfter(i,Instruction.Create(OpCodes.Pop));b.Body.GetILProcessor().InsertAfter(i.Next,Instruction.Create(OpCodes.Ldnull));});
 Add("lots-duplicate-discarded-helper",m=>{var b=Build(m);var helper=Call(b,"StorageLotTag");var mat=new VariableDefinition(((MethodReference)helper.Operand).Parameters[1].ParameterType);var storage=new VariableDefinition(((MethodReference)helper.Operand).Parameters[0].ParameterType);b.Body.Variables.Add(mat);b.Body.Variables.Add(storage);Before(b,helper,Instruction.Create(OpCodes.Stloc,mat),Instruction.Create(OpCodes.Stloc,storage),Instruction.Create(OpCodes.Ldloc,storage),Instruction.Create(OpCodes.Ldloc,mat),Instruction.Create(OpCodes.Call,(MethodReference)helper.Operand),Instruction.Create(OpCodes.Pop),Instruction.Create(OpCodes.Ldloc,storage),Instruction.Create(OpCodes.Ldloc,mat));});
 Add("lots-duplicate-discarded-concat",m=>{var b=Build(m);var concat=Call(b,"Concat");var arg=new VariableDefinition(m.TypeSystem.String);var left=new VariableDefinition(m.TypeSystem.String);b.Body.Variables.Add(arg);b.Body.Variables.Add(left);Before(b,concat,Instruction.Create(OpCodes.Stloc,arg),Instruction.Create(OpCodes.Stloc,left),Instruction.Create(OpCodes.Ldloc,left),Instruction.Create(OpCodes.Ldloc,arg),Instruction.Create(OpCodes.Call,(MethodReference)concat.Operand),Instruction.Create(OpCodes.Pop),Instruction.Create(OpCodes.Ldloc,left),Instruction.Create(OpCodes.Ldloc,arg));});
 Add("lots-missing-suffix",m=>{var b=Build(m);var i=Call(b,"Concat");Before(b,i,Instruction.Create(OpCodes.Pop),Instruction.Create(OpCodes.Ldstr,""));});
 Add("lots-concat-reversed",m=>{var b=Build(m);var i=Call(b,"Concat");var right=new VariableDefinition(m.TypeSystem.String);var left=new VariableDefinition(m.TypeSystem.String);b.Body.Variables.Add(right);b.Body.Variables.Add(left);Before(b,i,Instruction.Create(OpCodes.Stloc,right),Instruction.Create(OpCodes.Stloc,left),Instruction.Create(OpCodes.Ldloc,right),Instruction.Create(OpCodes.Ldloc,left));});
 Add("lots-label-extra-gameplay-effect",m=>{var b=Build(m);Before(b,Call(b,"StorageLotTag"),Instruction.Create(OpCodes.Call,m.ImportReference(typeof(GC).GetMethod("Collect",Type.EmptyTypes))));});
 Add("lots-ordinary-label-literal",m=>{var b=Build(m);var i=b.Body.Instructions.First(x=>x.Operand is MethodReference r&&r.Name=="get_NameT");i.OpCode=OpCodes.Pop;i.Operand=null;b.Body.GetILProcessor().InsertAfter(i,Instruction.Create(OpCodes.Ldstr,"ordinary"));});
 Add("note-wrong-prefab",m=>Call(Build(m),"Note").Previous.Operand="WContent2TextBlock");
 Add("note-wrong-text",m=>{var i=Build(m).Body.Instructions.Single(x=>x.Operand is FieldReference f&&f.Name=="StorageEmpty");i.OpCode=OpCodes.Ldstr;i.Operand="StorageEmpty";});
 Add("note-wrong-lifetime",m=>{var b=Build(m);var note=Call(b,"Note");var i=b.Body.Instructions.TakeWhile(x=>x!=note).Last(x=>x.Operand is FieldReference f&&f.Name=="contentsLifetime");b.Body.GetILProcessor().InsertAfter(i,Instruction.Create(OpCodes.Pop));b.Body.GetILProcessor().InsertAfter(i.Next,Instruction.Create(OpCodes.Ldnull));});
 Add("note-wrong-container",m=>{var b=Build(m);var note=Call(b,"Note");var text=b.Body.Instructions.Single(x=>x.Operand is FieldReference f&&f.Name=="StorageEmpty");var life=b.Body.Instructions.TakeWhile(x=>x!=note).Last(x=>x.Operand is FieldReference f&&f.Name=="contentsLifetime");var container=life.Next;container.OpCode=OpCodes.Ldnull;container.Operand=null;});
 Add("note-wrong-sibling",m=>{var b=Build(m);var note=Call(b,"Note");var text=b.Body.Instructions.Single(x=>x.Operand is FieldReference f&&f.Name=="StorageEmpty");var store=text.Previous;var load=store;while(!load.OpCode.Name.StartsWith("ldloc"))load=load.Previous;load.OpCode=OpCodes.Ldc_I4_7;load.Operand=null;});
 }
}
