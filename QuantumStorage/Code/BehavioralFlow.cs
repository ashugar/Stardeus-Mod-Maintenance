using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;

namespace Game.Systems.QuantumStorage
{
    internal sealed class BehaviorContractResult
    {
        internal bool Accepted;
        internal string Method, Predicate;
        internal static BehaviorContractResult Pass(string method) => new BehaviorContractResult { Accepted = true, Method = method, Predicate = "verified" };
        internal static BehaviorContractResult Refuse(string method, string predicate) => new BehaviorContractResult { Method = method, Predicate = predicate };
    }

    // Setup-only abstract execution. Values retain origins, aliases and branch facts;
    // no game methods are invoked. Tokens and offsets locate the current body only.
    internal static class BehavioralFlow
    {
        internal sealed class Value
        {
            internal string Kind;
            internal object Data; internal int Generation; internal FieldInfo ReadField; internal Value ReadReceiver;
            internal Value[] Inputs;
            internal Value(string kind, object data = null, params Value[] inputs) { Kind = kind; Data = data; Inputs = inputs ?? new Value[0]; }
            internal static Value Arg(int n) => new Value("arg", n);
            internal static Value Const(object n) => new Value("const", n);
            internal bool IsConst(object n) => Kind == "const" && Equals(Data, n);
            internal bool Same(Value other) => other != null && Kind == other.Kind && Generation == other.Generation && Equals(Data, other.Data) && Inputs.Length == other.Inputs.Length && Inputs.Zip(other.Inputs, (a,b) => a.Same(b)).All(x => x);
            internal bool Contains(Value other) => Same(other) || Inputs.Any(x => x.Contains(other));
            public override string ToString() => Kind + ":" + Generation + ":" + (Data is MemberInfo m ? (m.DeclaringType?.FullName ?? "module") + "." + m.ToString() : Data) + (Inputs.Length == 0 ? "" : "(" + string.Join(",", Inputs.Select(x => x.ToString())) + ")");
        }
        internal sealed class Fact { internal Value Test; internal bool Truth; }
        internal sealed class Event
        {
            internal string Kind;
            internal MemberInfo Member;
            internal Value Receiver, Result;
            internal Value[] Args;
            internal int Site;
            internal List<Fact> Facts;
            internal Dictionary<string, Value> Heap;
        }
        internal sealed class Path
        {
            internal List<Event> Events;
            internal List<Fact> Facts;
            internal Value Result;
        }
        internal sealed class Result
        {
            internal string Failure; internal string Debug;
            internal List<Path> Paths = new List<Path>(); internal List<Event> Reached = new List<Event>(); internal List<int[]> Backedges = new List<int[]>();
            internal List<Event> Events => Reached;
            internal Dictionary<int,List<Value>> BranchTests = new Dictionary<int,List<Value>>();
            internal bool Accepted => Failure == null;
        }
        internal sealed class Instruction { internal int Offset, Next; internal OpCode Code; internal object Operand; }
        internal sealed class State
        {
            internal int Pc, Steps, Generation;
            internal List<Value> Stack = new List<Value>();
            internal Dictionary<int, Value> Locals = new Dictionary<int, Value>();
            internal Dictionary<string, Value> Heap = new Dictionary<string, Value>();
            internal Dictionary<int,int> Visits = new Dictionary<int,int>();
            internal List<Fact> Facts = new List<Fact>();
            internal List<Event> Events = new List<Event>();
            internal State Clone() => new State { Pc=Pc, Steps=Steps, Generation=Generation, Stack=new List<Value>(Stack), Locals=new Dictionary<int,Value>(Locals), Heap=new Dictionary<string,Value>(Heap), Visits=new Dictionary<int,int>(Visits), Facts=new List<Fact>(Facts), Events=new List<Event>(Events) };
            internal Value Pop() { if (Stack.Count == 0) throw new InvalidProgramException(); var v=Stack[Stack.Count-1]; Stack.RemoveAt(Stack.Count-1); return v; }
        }
        private static readonly Dictionary<ushort,OpCode> Codes = typeof(OpCodes).GetFields(BindingFlags.Public|BindingFlags.Static).Where(x=>x.FieldType==typeof(OpCode)).Select(x=>(OpCode)x.GetValue(null)).ToDictionary(x=>unchecked((ushort)x.Value));
        internal static string Key(Value receiver, FieldInfo field) => receiver + "|" + field.DeclaringType.FullName + "." + field.Name + ":" + field.FieldType.FullName;
        internal static Value Field(Value receiver, FieldInfo field, Dictionary<string,Value> heap) { if(field.GetRequiredCustomModifiers().Length!=0||field.GetOptionalCustomModifiers().Length!=0)throw new NotSupportedException(); var source=heap.TryGetValue(Key(receiver,field),out var v)?v:new Value("field",field,receiver); return new Value(source.Kind,source.Data,source.Inputs){Generation=source.Generation,ReadField=field,ReadReceiver=receiver}; }
        internal static bool Member(MemberInfo m, string owner, string name) => m != null && m.DeclaringType.FullName == owner && m.Name == name;
        internal static bool SupportedSignature(MethodBase method) => method!=null&&(method.CallingConvention&CallingConventions.VarArgs)==0&&method.GetParameters().All(p=>p.GetRequiredCustomModifiers().Length==0&&p.GetOptionalCustomModifiers().Length==0)&&(!(method is MethodInfo info)||info.ReturnParameter.GetRequiredCustomModifiers().Length==0&&info.ReturnParameter.GetOptionalCustomModifiers().Length==0);        internal static bool Signature(MemberInfo member,bool isStatic,string returns,params string[] parameters) => member is MethodInfo method&&SupportedSignature(method)&&method.IsStatic==isStatic&&method.ReturnType.FullName==returns&&!method.IsGenericMethodDefinition&&method.GetParameters().Select(p=>p.ParameterType.FullName).SequenceEqual(parameters);
        internal static bool Call(Value v, string owner, string name) => v != null && v.Kind == "call" && Member(v.Data as MemberInfo,owner,name);
        internal static bool FieldIs(Value v, string owner, string name) => v != null && v.Kind == "field" && Member(v.Data as MemberInfo,owner,name);
        internal static bool Implies(IEnumerable<Fact> facts, Value test, bool truth) => facts.Any(f=>f.Test.Same(test)&&f.Truth==truth);
        internal static List<Instruction> Decode(MethodBase method)
        {
            var body=method.GetMethodBody(); var bytes=body?.GetILAsByteArray();
            if(bytes==null || bytes.Length==0 || bytes.Length>64000) throw new InvalidProgramException();
            var list=new List<Instruction>(); int p=0;
            var tc=method.DeclaringType.IsGenericType?method.DeclaringType.GetGenericArguments():null;
            var mc=method.IsGenericMethod?method.GetGenericArguments():null;
            while(p<bytes.Length) {
                int start=p; ushort code=bytes[p++]; if(code==0xfe)code=(ushort)(0xfe00|bytes[p++]);
                if(!Codes.TryGetValue(code,out var op))throw new InvalidProgramException(); object operand=null;
                int I() { int n=BitConverter.ToInt32(bytes,p); p+=4; return n; }
                switch(op.OperandType) {
                    case OperandType.InlineNone:break;
                    case OperandType.ShortInlineI:operand=(int)(sbyte)bytes[p++];break;
                    case OperandType.InlineI:operand=I();break;
                    case OperandType.InlineI8:operand=BitConverter.ToInt64(bytes,p);p+=8;break;
                    case OperandType.ShortInlineR:operand=BitConverter.ToSingle(bytes,p);p+=4;break;
                    case OperandType.InlineR:operand=BitConverter.ToDouble(bytes,p);p+=8;break;
                    case OperandType.ShortInlineVar:operand=(int)bytes[p++];break;
                    case OperandType.InlineVar:operand=(int)BitConverter.ToUInt16(bytes,p);p+=2;break;
                    case OperandType.ShortInlineBrTarget:operand=p+1+(sbyte)bytes[p];p++;break;
                    case OperandType.InlineBrTarget: { int delta=I();operand=p+delta;break; }
                    case OperandType.InlineSwitch: { int n=I();if(n<0||n>512)throw new InvalidProgramException();var a=new int[n];for(int j=0;j<n;j++)a[j]=I();for(int j=0;j<n;j++)a[j]+=p;operand=a;break; }
                    case OperandType.InlineMethod:operand=method.Module.ResolveMethod(I(),tc,mc);break;
                    case OperandType.InlineField:operand=method.Module.ResolveField(I(),tc,mc);break;
                    case OperandType.InlineType:operand=method.Module.ResolveType(I(),tc,mc);break;
                    case OperandType.InlineString:operand=method.Module.ResolveString(I());break;
                    case OperandType.InlineTok:operand=method.Module.ResolveMember(I(),tc,mc);break;
                    default:throw new NotSupportedException();
                }
                list.Add(new Instruction {Offset=start,Next=p,Code=op,Operand=operand});
            }
            var offsets=new HashSet<int>(list.Select(x=>x.Offset));
            foreach(var i in list) { if(i.Code.OperandType==OperandType.InlineBrTarget||i.Code.OperandType==OperandType.ShortInlineBrTarget)if(!offsets.Contains((int)i.Operand))throw new InvalidProgramException(); }
            return list;
        }
        internal static bool PureConstructor(ConstructorInfo ctor) {
            if(!SupportedSignature(ctor)||ctor.GetParameters().Length!=0)return false;var f=Analyze(ctor);
            return f.Accepted&&f.Events.All(e=>e.Kind=="call"&&e.Member is ConstructorInfo c&&c.DeclaringType==typeof(object)&&e.Args.Length==0&&e.Receiver.Same(Value.Arg(0))||e.Kind=="call"&&NanobotAdvisoryBehaviorContract.SafeDiagnostic(e)||e.Kind=="store"&&e.Member.DeclaringType==ctor.DeclaringType&&e.Receiver.Same(Value.Arg(0))&&e.Args[0].Kind=="const");
        }
        internal static Result Analyze(MethodBase method, Dictionary<string,Value> heap=null, Value receiver=null, Func<Instruction,Result,bool> panelLabelBranch=null)
        {
            var result=new Result();
            try { Run(method,heap,receiver,result,panelLabelBranch); }
            catch(Exception ex) { result.Failure="unsupported-flow"; result.Debug += ":"+ex.GetType().Name; }
            return result;
        }
        private static bool IsolatedDiagnosticBranch(Instruction branch,List<Instruction> loop,List<Event> events,List<Instruction> all,int continuation)
        {
            if(!(branch.Operand is int end)||end<=branch.Next||end>continuation)return false;
            var region=loop.Where(i=>i.Offset>=branch.Next&&i.Offset<end).ToList();
            if(region.Count==0)return true;
            foreach(var i in region) {
                string n=i.Code.Name;
                if(n=="call"||n=="callvirt") {var reached=events.Where(e=>e.Site==i.Offset).ToList();if(reached.Count==0||reached.Any(e=>!NanobotAdvisoryBehaviorContract.SafeDiagnostic(e)))return false;continue;}
                if(n.StartsWith("stloc",StringComparison.Ordinal)) {
                    int slot=n=="stloc.0"?0:n=="stloc.1"?1:n=="stloc.2"?2:n=="stloc.3"?3:(int)i.Operand;
                    if(all.Where(x=>x.Offset<branch.Next||x.Offset>=end).Any(x=>x.Code.Name.StartsWith("ldloc",StringComparison.Ordinal)&&(x.Code.Name=="ldloc."+slot||x.Operand is int s&&s==slot)))return false;
                    continue;
                }
                if(n=="nop"||n=="pop"||n=="dup"||n=="add"||n=="sub"||n=="mul"||n=="ceq"||n=="cgt"||n=="clt"||n=="ldnull"||n=="ldstr"||n.StartsWith("ldc.",StringComparison.Ordinal)||n.StartsWith("ldloc",StringComparison.Ordinal))continue;
                if(i.Code.FlowControl==FlowControl.Branch&&i.Operand is int target&&target==end)continue;
                return false;
            }
            return true;
        }        private static void Run(MethodBase method,Dictionary<string,Value> heap,Value receiver,Result result,Func<Instruction,Result,bool> panelLabelBranch)
        {
            if(!SupportedSignature(method))throw new NotSupportedException();
            var il=Decode(method); var instructions=il.ToDictionary(x=>x.Offset);
            var clauses=method.GetMethodBody().ExceptionHandlingClauses;
            if(clauses.Any(c=>c.Flags!=ExceptionHandlingClauseOptions.Finally))throw new NotSupportedException();
            var pending=new List<State>(); pending.Add(new State {Pc=0,Heap=heap==null?new Dictionary<string,Value>():new Dictionary<string,Value>(heap)}); int budget=0;
            while(pending.Count>0) {
                var s=pending[pending.Count-1]; pending.RemoveAt(pending.Count-1); bool done=false;
                while(!done) {
                    if(++budget>60000||++s.Steps>4000||result.Paths.Count>1024)throw new NotSupportedException();
                    var i=instructions[s.Pc];s.Pc=i.Next;string n=i.Code.Name; result.Debug=n;
                    int Slot(string prefix) => n.Length==prefix.Length+2&&n[prefix.Length]=='.'&&char.IsDigit(n[n.Length-1])?n[n.Length-1]-'0':(int)i.Operand;
                    Value Arg(int a) => !method.IsStatic&&a==0?(receiver??Value.Arg(0)):Value.Arg(a);
                    void Event(string kind,MemberInfo member,Value recv,Value[] args,Value value=null) { var ev = new Event {Kind=kind,Member=member,Receiver=recv,Args=args,Result=value,Site=i.Offset,Facts=new List<Fact>(s.Facts),Heap=new Dictionary<string,Value>(s.Heap)}; s.Events.Add(ev); result.Reached.Add(ev); }
                    void Go(int target) {
                        if(target<=i.Offset) { s.Visits.TryGetValue(target,out int v); if(v>=2){result.Backedges.Add(new[]{i.Offset,target});result.Paths.Add(new Path{Events=s.Events,Facts=s.Facts,Result=new Value("loop-summary")});done=true;return;}s.Visits[target]=v+1; }
                        s.Pc=target;
                    }
                    bool AddFact(State state,Value test,bool truth) {
                        while((test.Kind=="ceq"||test.Kind=="cgt.un")&&test.Inputs.Length==2&&(test.Inputs[1].IsConst(null)||test.Inputs[1].IsConst(0))) { if(test.Kind=="ceq")truth=!truth;test=test.Inputs[0]; }
                        if(test.Kind=="const") { bool b=test.Data!=null&&!Equals(test.Data,0)&&!Equals(test.Data,false);return b==truth; }
                        if(state.Facts.Any(f=>f.Test.Same(test)&&f.Truth!=truth))return false;
                        state.Facts.Add(new Fact{Test=test,Truth=truth});return true;
                    }
                    if(n=="nop"||n=="break"||n=="volatile."||n=="readonly."||n=="tail."||n=="constrained.")continue;
                    if(n.StartsWith("ldarg",StringComparison.Ordinal)) { int a=Slot(n.StartsWith("ldarga",StringComparison.Ordinal)?"ldarga":"ldarg");s.Stack.Add(n.StartsWith("ldarga",StringComparison.Ordinal)?new Value("address",null,Arg(a)):Arg(a));continue; }
                    if(n.StartsWith("ldloc",StringComparison.Ordinal)) { int a=Slot(n.StartsWith("ldloca",StringComparison.Ordinal)?"ldloca":"ldloc");if(!s.Locals.TryGetValue(a,out var v))v=new Value("local-default",a);s.Stack.Add(n.StartsWith("ldloca",StringComparison.Ordinal)?new Value("local-address",a):v);continue; }
                    if(n.StartsWith("stloc",StringComparison.Ordinal)){s.Locals[Slot("stloc")]=s.Pop();continue;}
                    if(n.StartsWith("ldc.i4",StringComparison.Ordinal)){s.Stack.Add(Value.Const(n=="ldc.i4.m1"?-1:n.Length==8&&char.IsDigit(n[7])?n[7]-'0':(int)i.Operand));continue;}
                    if(n=="ldnull"){s.Stack.Add(Value.Const(null));continue;}
                    if(n=="ldstr"||n=="ldc.i8"||n=="ldc.r4"||n=="ldc.r8"){s.Stack.Add(Value.Const(i.Operand));continue;}
                    if(n=="dup"){var v=s.Pop();s.Stack.Add(v);s.Stack.Add(v);continue;}
                    if(n=="pop"){s.Pop();continue;}
                    if(n=="ldfld"||n=="ldflda"||n=="ldsfld"||n=="ldsflda") { var f=(FieldInfo)i.Operand;var r=f.IsStatic?new Value("static",f.DeclaringType):s.Pop();if(r.Kind=="local-address")r=s.Locals[(int)r.Data];var v=Field(r,f,s.Heap);s.Stack.Add(n.EndsWith("a",StringComparison.Ordinal)?new Value("address",null,v):v);continue; }
                    if(n=="stfld"||n=="stsfld") { var f=(FieldInfo)i.Operand;var v=s.Pop();var r=f.IsStatic?new Value("static",f.DeclaringType):s.Pop();s.Heap[Key(r,f)]=v;Event("store",f,r,new[]{v});continue; }
                    if(n=="ldftn"||n=="ldvirtftn"){var r=n=="ldvirtftn"?s.Pop():Value.Const(null);s.Stack.Add(new Value("function",i.Operand,r));continue;}
                    if(n=="call"||n=="callvirt"||n=="newobj") {
                        var m=(MethodBase)i.Operand;if(!SupportedSignature(m))throw new NotSupportedException();var args=new Value[m.GetParameters().Length];for(int a=args.Length-1;a>=0;a--)args[a]=s.Pop();var r=n=="newobj"||m.IsStatic?null:s.Pop();
                        if(r!=null&&r.Kind=="local-address"&&s.Locals.TryGetValue((int)r.Data,out var rv))r=rv;
                        Value v=null;
                        if(n=="newobj") { s.Visits.TryGetValue(-i.Offset-1,out int count);s.Visits[-i.Offset-1]=++count;v=new Value("new",m.DeclaringType.FullName+"@"+i.Offset+":"+count);if(typeof(Delegate).IsAssignableFrom(m.DeclaringType))v=new Value("delegate",args[1].Data,args[0]); }
                        else if(m is MethodInfo mi&&mi.ReturnType!=typeof(void))v=new Value("call",m,(r==null?args:new Value[]{r}.Concat(args).ToArray()));
                        if(v!=null&&(m.Name=="MoveNext"||m.Name=="get_Current"||m.Name=="GetEnumerator"))v.Generation=++s.Generation;
                        if(m.Name=="TryGetValue"&&m.DeclaringType.IsGenericType&&m.DeclaringType.GetGenericTypeDefinition()==typeof(Dictionary<,>)&&args.Length==2&&args[1].Kind=="local-address")s.Locals[(int)args[1].Data]=new Value("lookup-value",null,r,args[0]);
                        Event("call",m,r,args,v);if(v!=null)s.Stack.Add(v);continue;
                    }
                    if(n=="isinst"||n=="castclass"||n=="box"||n=="unbox.any"){s.Stack.Add(new Value(n,i.Operand,s.Pop()));continue;}
                    if(n=="initobj"){var a=s.Pop();if(a.Kind=="local-address")s.Locals[(int)a.Data]=new Value("default",i.Operand);else Event("indirect-store",null,a,new[]{new Value("default",i.Operand)});continue;}
                    if(n=="ldobj"||n.StartsWith("ldind",StringComparison.Ordinal)){var a=s.Pop();s.Stack.Add(a.Kind=="local-address"?s.Locals[(int)a.Data]:new Value("indirect",null,a));continue;}
                    if(n=="stobj"||n.StartsWith("stind",StringComparison.Ordinal)){var v=s.Pop();var a=s.Pop();if(a.Kind=="local-address")s.Locals[(int)a.Data]=v;else Event("indirect-store",null,a,new[]{v});continue;}
                    if(n.StartsWith("conv.",StringComparison.Ordinal)){s.Stack.Add(new Value(n,null,s.Pop()));continue;}
                    if(n=="ceq"||n=="cgt"||n=="cgt.un"||n=="clt"||n=="clt.un"||n=="add"||n=="sub"||n=="mul"||n=="div"||n=="and"||n=="or"||n=="xor") { var b=s.Pop();var a=s.Pop();s.Stack.Add(new Value(n,null,a,b));continue; }
                    if(n=="not"||n=="neg"){s.Stack.Add(new Value(n,null,s.Pop()));continue;}
                    if(n=="br"||n=="br.s"){Go((int)i.Operand);continue;}
                    if(n=="leave"||n=="leave.s") {
                        // Execute each exited finally as part of the normal path. A
                        // synthetic continuation is local execution state, not IL identity.
                        var exited=clauses.Where(c=>i.Offset>=c.TryOffset&&i.Offset<c.TryOffset+c.TryLength&&((int)i.Operand<c.TryOffset||(int)i.Operand>=c.TryOffset+c.TryLength)).OrderBy(c=>c.TryLength).ToList();
                        if(exited.Count>1)throw new NotSupportedException();
                        if(exited.Count==1){s.Locals[-1]=Value.Const((int)i.Operand);s.Pc=exited[0].HandlerOffset;}else Go((int)i.Operand);s.Stack.Clear();continue;
                    }
                    if(n=="endfinally"){s.Pc=(int)s.Locals[-1].Data;continue;}
                    if(i.Code.FlowControl==FlowControl.Cond_Branch) {
                        if(n=="switch")throw new NotSupportedException();
                        Value test;bool taken=true;
                        if(n.StartsWith("brtrue",StringComparison.Ordinal)||n.StartsWith("brfalse",StringComparison.Ordinal)){test=s.Pop();taken=n.StartsWith("brtrue",StringComparison.Ordinal);}
                        else {var b=s.Pop();var a=s.Pop();string op=n.Split('.')[0];if(op=="beq"||op=="bne"){test=new Value("ceq",null,a,b);taken=op=="beq";}else if(op=="bge"||op=="blt"){test=new Value(n.Contains(".un")?"clt.un":"clt",null,a,b);taken=op=="blt";}else if(op=="ble"||op=="bgt"){test=new Value(n.Contains(".un")?"cgt.un":"cgt",null,a,b);taken=op=="bgt";}else throw new NotSupportedException();}
                        if(!result.BranchTests.TryGetValue(i.Offset,out var tests))result.BranchTests[i.Offset]=tests=new List<Value>();
                        tests.Add(test);
                        var branch=s.Clone();if(AddFact(branch,test,taken)){branch.Pc=(int)i.Operand;if(branch.Pc<=i.Offset){branch.Visits.TryGetValue(branch.Pc,out int v);if(v<2){branch.Visits[branch.Pc]=v+1;pending.Add(branch);}else {result.Backedges.Add(new[]{i.Offset,branch.Pc});result.Paths.Add(new Path{Events=branch.Events,Facts=branch.Facts,Result=new Value("loop-summary")});}}else pending.Add(branch);}
                        if(!AddFact(s,test,!taken))done=true;continue;
                    }
                    if(n=="ret"){var v=!(method is MethodInfo rm)||rm.ReturnType==typeof(void)?Value.Const(null):s.Pop();if(s.Stack.Count!=0)throw new InvalidProgramException();result.Paths.Add(new Path{Events=s.Events,Facts=s.Facts,Result=v});done=true;continue;}
                    if(n=="throw"||n=="rethrow")throw new NotSupportedException();
                    throw new NotSupportedException();
                }
            }
            if(result.Paths.Count==0)throw new NotSupportedException();
            foreach(var edge in result.Backedges) {
                var loop=il.Where(x=>x.Offset>=edge[1]&&x.Offset<=edge[0]).ToList();
                var branches=loop.Where(x=>x.Code.FlowControl==FlowControl.Cond_Branch).ToList();
                var continuations=branches.Where(branch=>loop.TakeWhile(x=>x!=branch).LastOrDefault(x=>x.Code!=OpCodes.Nop)?.Operand is MethodInfo move&&move.Name=="MoveNext"&&move.ReturnType==typeof(bool)&&move.GetParameters().Length==0&&move.DeclaringType==typeof(System.Collections.IEnumerator)).ToList();
                if(continuations.Count!=1) {result.Failure="unsupported-loop-summary";return;}
                foreach(var branch in branches.Where(x=>x!=continuations[0]))if(!IsolatedDiagnosticBranch(branch,loop,result.Reached,il,continuations[0].Offset)&&
                    // Explicit caller opt-in: symbolic execution still explores both
                    // arms, and the panel contract proves the complete label flow.
                    !(panelLabelBranch!=null&&branch.Operand is int target&&target>branch.Next&&target<continuations[0].Offset&&panelLabelBranch(branch,result))) {result.Failure="unsupported-loop-summary";return;}            }
        }
    }
}
