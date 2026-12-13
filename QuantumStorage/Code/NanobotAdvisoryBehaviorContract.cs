using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using V = Game.Systems.QuantumStorage.BehavioralFlow.Value;
using E = Game.Systems.QuantumStorage.BehavioralFlow.Event;
namespace Game.Systems.QuantumStorage
{
    internal static class NanobotAdvisoryBehaviorContract
    {
        const string Controller="Game.Systems.Nanobots.NanobotHaulingController", Inventory="Game.Systems.Inventory.InventorySys", Gate="Game.Systems.Inventory.MatClaimGate";
        internal static BehaviorContractResult Validate(MethodInfo candidate, MethodInfo decision, FieldInfo state)
        {
            try {
                if(candidate==null||decision==null||state==null||candidate.DeclaringType.FullName!=Controller||candidate.Name!="TryFindCandidate"||candidate.IsStatic||candidate.ReturnType!=typeof(bool)||state.DeclaringType!=candidate.DeclaringType||state.Name!="S"||state.IsStatic||state.FieldType.FullName!="Game.Data.GameState")return No("TryFindCandidate","signature-state");
                var cp=candidate.GetParameters();
                if(cp.Length!=3||cp[0].ParameterType.FullName!="Game.Systems.AI.AIGoal"||cp[1].ParameterType!=typeof(bool)||!cp[2].ParameterType.IsByRef||cp[2].ParameterType.GetElementType().FullName!="Game.Systems.Nanobots.NanobotMaterialHaulCandidate")return No("TryFindCandidate","signature");
                var dr=Decision(decision);if(!dr.Accepted)return dr;
                return Candidate(candidate,state);
            }catch(Exception){return No("NanobotAdvisory","unsupported-contract");}
        }
        static BehaviorContractResult No(string m,string p)=>BehaviorContractResult.Refuse(m,p);
        static bool Is(E e,string owner,string name)=>e.Kind=="call"&&BehavioralFlow.Member(e.Member,owner,name);
        static bool F(V v,string owner,string name,V root)=>BehavioralFlow.FieldIs(v,owner,name)&&v.Inputs[0].Same(root);
        static V Field(V r,Type t,string n)=>new V("field",t.GetField(n,BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance),r);
        static bool Query(E e,string owner,string name,params string[] args) {
            if(!Is(e,owner,name)||!(e.Member is MethodInfo m)||m.IsStatic||m.ReturnType!=(name=="AllowedCount"?typeof(int):typeof(bool)))return false;
            return m.GetParameters().Select(p=>p.ParameterType.FullName).SequenceEqual(args);
        }
        static BehaviorContractResult Decision(MethodInfo m)
        {
            if(m.DeclaringType.FullName!=Gate||m.Name!="Decide"||!m.IsStatic||m.ReturnType.FullName!="Game.Systems.Inventory.MatClaimVerdict"||!m.GetParameters().Select(p=>p.ParameterType.FullName).SequenceEqual(new[]{Inventory,"Game.Components.IMatRequester","Game.Data.MatRequest","System.Int32","System.Int64"}))return No("Decide","signature");
            var flow=BehavioralFlow.Analyze(m);if(!flow.Accepted)return No("Decide",flow.Failure);
            if(!NumericUses(flow,v=>BehavioralFlow.Call(v,Inventory,"AllowedCount"),"cgt",0))return No("Decide","allowed-count-positive-condition");
            var next=m.GetParameters()[2].ParameterType;V type=new V("call",next.GetProperty("Type").GetGetMethod(),V.Arg(2)),amount=Field(V.Arg(2),next,"Amount");
            var calls=flow.Events.Where(e=>e.Kind=="call").ToList();
            foreach(var e in flow.Events) {
                if(e.Kind!="call")return No("Decide","no-mutation");
                bool valid=Is(e,"Game.Data.MatRequest","get_Type")&&e.Receiver.Same(V.Arg(2))&&e.Args.Length==0 || Query(e,Inventory,"HasEnoughFor","Game.Constants.MatType","System.Int32","Game.Components.IMatRequester","System.Int32")&&e.Receiver.Same(V.Arg(0))&&Same(e.Args,type,amount,V.Arg(1),V.Arg(3)) ||
                    Query(e,Inventory,"AllowedCount","Game.Constants.MatType")&&e.Receiver.Same(V.Arg(0))&&Same(e.Args,type)||
                    Query(e,Inventory,"HasEnough","Game.Constants.MatType","System.Int32","System.Int32","Game.Data.Being")&&e.Receiver.Same(V.Arg(0))&&Same(e.Args,type,V.Const(1),V.Const(-1),V.Const(null))||
                    e.Member.Name=="IsHeldBy"&&e.Receiver!=null&&F(e.Receiver,Inventory,"Claims",V.Arg(0))&&e.Member.DeclaringType==((FieldInfo)e.Receiver.Data).FieldType&&BehavioralFlow.Signature(e.Member,false,"System.Boolean","Game.Constants.MatType","Game.Components.IMatRequester","System.Int64")&&Same(e.Args,type,V.Arg(1),V.Arg(4));
                if(!valid&&!SafeDiagnostic(e))return No("Decide","query-provenance-effects");
            }
            int available=Convert.ToInt32(Enum.Parse(m.ReturnType,"Available")),trickle=Convert.ToInt32(Enum.Parse(m.ReturnType,"Trickle")),reserved=Convert.ToInt32(Enum.Parse(m.ReturnType,"Reserved")),lacking=Convert.ToInt32(Enum.Parse(m.ReturnType,"Lacking"));
            for(int mask=0;mask<16;mask++) {
                bool enough=(mask&1)!=0,allowed=(mask&2)!=0,one=(mask&4)!=0,held=(mask&8)!=0;
                var env=new Dictionary<string,object>{{"HasEnoughFor",enough},{"AllowedCount",allowed?1:0},{"HasEnough",one},{"IsHeldBy",held}};
                var paths=flow.Paths.Where(p=>p.Facts.All(f=>Truth(Eval(f.Test,env))==f.Truth)).ToList();
                if(paths.Count==0)return No("Decide","truth-table-coverage");
                int want=enough?available:allowed&&one?(held?trickle:reserved):lacking;
                foreach(var p in paths) {
                    if(Convert.ToInt32(Eval(p.Result,env))!=want)return No("Decide","verdict-truth-table");
                    if(p.Events.Any(e=>e.Member?.Name=="HasEnough")&&(enough||!allowed))return No("Decide","short-circuit");
                    if(enough&&p.Events.Any(e=>e.Member?.Name=="IsHeldBy"||e.Member?.Name=="AllowedCount"))return No("Decide","available-short-circuit");
                }
            }
            return BehaviorContractResult.Pass("Decide");
        }
        internal static bool Same(V[] values,params V[] expected)=>values.Length==expected.Length&&values.Zip(expected,(a,b)=>a.Same(b)).All(x=>x);
        static bool Truth(object x)=>x!=null&&(x is bool b?b:x is IConvertible?Convert.ToDouble(x)!=0:true);
        static object Eval(V v,Dictionary<string,object> env) {
            if(v.Kind=="const")return v.Data;
            if(v.Kind=="arg"&&env.TryGetValue("arg:"+v.Data,out var av))return av;
            if(v.Kind=="field"&&env.TryGetValue(((MemberInfo)v.Data).Name,out var fv))return fv;
            if(v.Kind=="call"&&env.TryGetValue(((MemberInfo)v.Data).Name,out var value))return value;
            var a=v.Inputs.Length>0?Eval(v.Inputs[0],env):null;var b=v.Inputs.Length>1?Eval(v.Inputs[1],env):null;
            switch(v.Kind){case "ceq":return Equals(a,b)||a!=null&&b!=null&&a is IConvertible&&b is IConvertible&&Convert.ToDouble(a)==Convert.ToDouble(b);case "cgt":case "cgt.un":return Convert.ToDouble(a)>Convert.ToDouble(b);case "clt":case "clt.un":return Convert.ToDouble(a)<Convert.ToDouble(b);case "and":return Truth(a)&&Truth(b);case "or":return Truth(a)||Truth(b);case "not":return !Truth(a);default:throw new NotSupportedException();}
        }
        internal static bool SafeDiagnostic(E e) {
            if(!(e.Member is MethodInfo m)||!m.IsStatic||m.ReturnType!=typeof(void))return false;
            string t=m.DeclaringType.FullName;
            if(t!="System.Diagnostics.Debug"&&t!="System.Diagnostics.Trace"&&t!="System.Console")return false;
            if(m.Name!="WriteLine"&&m.Name!="Write")return false;
            return e.Args.All(a=>a.Kind=="const");
        }
        static BehaviorContractResult Candidate(MethodInfo m,FieldInfo state)
        {
            var flow=BehavioralFlow.Analyze(m);if(!flow.Accepted)return No("TryFindCandidate",flow.Failure);
            V self=V.Arg(0),goal=V.Arg(1),world=new V("field",state,self);
            var calls=flow.Events.Where(e=>e.Kind=="call").ToList();
            var available=calls.Where(e=>Is(e,Inventory,"AvailableFor")).ToList();
            if(available.Count==0)return No("TryFindCandidate","availability-dominates-candidate");
            foreach(var e in available) {
                if(e.Args.Length!=3||!BehavioralFlow.Call(e.Args[0],"Game.Data.MatRequest","get_Type")||!BehavioralFlow.Call(e.Args[0].Inputs[0],"Game.Components.IMatRequester","get_NextMissingMat")||!e.Args[0].Inputs[0].Inputs[0].Same(e.Args[1])||!BehavioralFlow.FieldIs(e.Args[2],"Game.Systems.AI.AIGoal","GoalPriority")||!e.Args[2].Inputs[0].Same(goal)||!InventoryFrom(e.Receiver,world))return No("TryFindCandidate","inventory-request-provenance");
            }
            var invocations=calls.Where(e=>e.Member.Name=="Invoke"&&e.Receiver!=null&&BehavioralFlow.FieldIs(e.Receiver,"Game.Systems.AI.AIGoal","CheckDoable")).ToList();
            if(invocations.Count==0)return No("TryFindCandidate","synchronous-checkdoable");
            foreach(var e in invocations)if(!e.Receiver.Inputs[0].Same(goal)||!Same(e.Args,world,goal)||!BehavioralFlow.Implies(e.Facts,V.Arg(2),false))return No("TryFindCandidate","allowfailed-world-callback");
            foreach(var p in flow.Paths) {
                var candidateStores=p.Events.Where(e=>e.Kind=="indirect-store"&&e.Receiver.Same(V.Arg(3))&&e.Args[0].Kind=="new").ToList();
                if(p.Result.IsConst(1)?candidateStores.Count!=1:candidateStores.Count!=0)return No("TryFindCandidate","candidate-success-output");
                foreach(var output in candidateStores) {
                    var allocation=output.Args[0];var avail=p.Events.FirstOrDefault(e=>Is(e,Inventory,"AvailableFor"));
                    if(avail==null||!BehavioralFlow.Implies(output.Facts,new V("clt",null,avail.Result,V.Const(1)),false))return No("TryFindCandidate","availability-dominates-candidate");
                    var req=avail.Args[1];var next=avail.Args[0].Inputs[0];
                    var fields=p.Events.Where(e=>e.Kind=="store"&&e.Receiver.Same(allocation)).ToList();
                    if(!Store(fields,"Goal",goal)||!Store(fields,"Requester",req)||!Store(fields,"Type",avail.Args[0])||!Store(fields,"Amount",Field(next,((MethodInfo)avail.Args[0].Data).DeclaringType,"Amount")))return No("TryFindCandidate","candidate-provenance");
                    var invoke=p.Events.FirstOrDefault(e=>invocations.Contains(e));
                    if(invoke!=null) {
                        var doable=Field(invoke.Result,((MethodInfo)invoke.Member).ReturnType,"IsDoable");
                        if(!BehavioralFlow.Implies(output.Facts,doable,true))return No("TryFindCandidate","doable-dominates-candidate");
                    }
                }
            }
            var exemplar=available[0];var requester=exemplar.Args[1];var nextRequest=exemplar.Args[0].Inputs[0];
            var target=Field(goal,m.GetParameters()[0].ParameterType,"Target");
            if(requester.Kind!="isinst"||((Type)requester.Data).FullName!="Game.Components.IMatRequester"||!requester.Inputs[0].Same(target))return No("TryFindCandidate","requester-origin");
            var destination=calls.FirstOrDefault(e=>e.Member.DeclaringType==m.DeclaringType&&e.Member.Name=="DestinationPosFor"&&e.Receiver.Same(self)&&Same(e.Args,requester));
            var entity=calls.FirstOrDefault(e=>Is(e,"Game.Components.IWithEntity","get_Entity")&&e.Receiver.Same(requester));
            var goalUsable=calls.FirstOrDefault(e=>e.Member.DeclaringType==m.DeclaringType&&e.Member.Name=="IsGoalUsable"&&e.Receiver.Same(self)&&Same(e.Args,goal,V.Arg(2)));
            var requestUsable=calls.FirstOrDefault(e=>e.Member.DeclaringType==m.DeclaringType&&e.Member.Name=="IsUsableRequest"&&e.Receiver.Same(self)&&Same(e.Args,nextRequest));
            if(destination==null||entity==null||goalUsable==null||requestUsable==null)return No("TryFindCandidate","required-helper-provenance");
            var bounds=calls.FirstOrDefault(e=>Is(e,"Game.Data.EntityUtils","IsWithinBounds")&&Same(e.Args,destination.Result));
            if(bounds==null)return No("TryFindCandidate","destination-validity");
            var active=Field(entity.Result,((MethodInfo)entity.Member).ReturnType,"IsActive");
            var callback=Field(goal,m.GetParameters()[0].ParameterType,"CheckDoable");
            var doableResult=Field(invocations[0].Result,((MethodInfo)invocations[0].Member).ReturnType,"IsDoable");
            var atoms=new[]{world,goalUsable.Result,active,requestUsable.Result,exemplar.Result,V.Arg(2),callback,doableResult,bounds.Result};
            foreach(var path in flow.Paths) {
                bool excluded=path.Facts.Any(f=>f.Test.Kind=="isinst"&&f.Test.Inputs[0].Same(target)&&(((Type)f.Test.Data).FullName=="Game.Components.UnstoredMatComp"&&f.Truth||((Type)f.Test.Data).FullName=="Game.Components.IMatRequester"&&!f.Truth));
                if(excluded)continue;
                if(!path.Result.IsConst(0)&&!path.Result.IsConst(1))return No("TryFindCandidate","requester-result");
                foreach(var output in path.Events.Where(e=>e.Kind=="indirect-store"&&e.Receiver.Same(V.Arg(3))&&e.Args[0].Kind=="new")) {
                    var fields=path.Events.Where(e=>e.Kind=="store"&&e.Receiver.Same(output.Args[0])).ToList();
                    if(!Store(fields,"DestinationPos",destination.Result)||!Store(fields,"TargetEntity",entity.Result))return No("TryFindCandidate","destination-entity-provenance");
                }
                // Extra predicates are unconstrained. A new early-return condition
                // therefore cannot shrink eligibility unnoticed, while a diagnostic
                // branch whose arms preserve the result does not affect the proof.
                for(int bits=0;bits<512;bits++) {
                    bool compatible=true;
                    foreach(var fact in path.Facts) {
                        int atom=Array.FindIndex(atoms,a=>a.Same(fact.Test));bool flip=false;
                        if(fact.Test.Kind=="clt"&&fact.Test.Inputs[0].Same(exemplar.Result)&&fact.Test.Inputs[1].IsConst(1)){atom=4;flip=true;}
                        else if(fact.Test.Kind=="cgt"&&fact.Test.Inputs[0].Same(exemplar.Result)&&fact.Test.Inputs[1].IsConst(0)){atom=4;}
                        if(atom>=0&&((((bits>>atom)&1)!=0)^flip)!=fact.Truth){compatible=false;break;}
                    }
                    if(!compatible)continue;
                    bool worldOk=(bits&1)!=0,goalOk=(bits&2)!=0,activeOk=(bits&4)!=0,requestOk=(bits&8)!=0,availableOk=(bits&16)!=0,allow=(bits&32)!=0,hasCallback=(bits&64)!=0,doable=(bits&128)!=0,destinationOk=(bits&256)!=0;
                    bool expected=worldOk&&goalOk&&activeOk&&requestOk&&availableOk&&(allow||!hasCallback||doable)&&destinationOk;
                    if(path.Result.IsConst(1)!=expected)return No("TryFindCandidate","requester-eligibility-relation");
                }
            }            // Effect classification is deliberately separate from flow obligations.
            // These reads may synchronously query native state; writes outside fresh
            // candidate construction and the out parameter cannot enter the scope.
            foreach(var e in flow.Events) {
                if(e.Kind=="store"&&e.Receiver.Kind!="new")return No("TryFindCandidate","no-external-state-write");
                if(e.Kind=="indirect-store"&&(!e.Receiver.Same(V.Arg(3))||!(e.Args[0].IsConst(null)||e.Args[0].Kind=="new")))return No("TryFindCandidate","out-candidate-only");
                if(e.Kind=="call"&&!CandidateEffect(e,m.DeclaringType))return No("TryFindCandidate",e.Member.DeclaringType==m.DeclaringType&&e.Member.Name=="IsGoalUsable"?"unproved-goal-helper":e.Member.DeclaringType==m.DeclaringType&&e.Member.Name=="IsUsableRequest"?"unproved-request-helper":e.Member.DeclaringType==m.DeclaringType&&e.Member.Name=="DestinationPosFor"?"unproved-destination-helper":"unproved-call-effect");
            }
            return BehaviorContractResult.Pass("TryFindCandidate");
        }
        static bool Store(List<E> fields,string name,V value)=>fields.Count(e=>e.Member.Name==name&&e.Args[0].Same(value))==1;
        static bool InventoryFrom(V v,V world) {
            if(v==null)return false;
            // Sys and Inventory are native fields (not any similarly named call).
            return BehavioralFlow.FieldIs(v,"Game.Systems.Systems","Inventory")&&v.Inputs[0].Inputs.Length==1&&v.Inputs[0].Inputs[0].Same(world) ||
                v.Kind=="field"&&((FieldInfo)v.Data).Name=="Inventory"&&v.Inputs[0].Kind=="field"&&((FieldInfo)v.Inputs[0].Data).Name=="Sys"&&v.Inputs[0].Inputs[0].Same(world);
        }
        static bool CandidateEffect(E e,Type controller) {
            var m=(MethodBase)e.Member;string t=m.DeclaringType.FullName,n=m.Name;
            if(SafeDiagnostic(e))return true;
            if(m is ConstructorInfo ctor)return t=="Game.Systems.Nanobots.NanobotMaterialHaulCandidate"&&BehavioralFlow.PureConstructor(ctor);
            if(t==Inventory&&n=="AvailableFor")return BehavioralFlow.Signature(m,false,"System.Int32","Game.Constants.MatType","Game.Components.IMatRequester","System.Int32");
            if(t=="Game.Data.MatRequest"&&n=="get_Type")return BehavioralFlow.Signature(m,false,"Game.Constants.MatType");
            if(t=="Game.Components.IWithEntity"&&n=="get_Entity")return BehavioralFlow.Signature(m,false,"Game.Data.Entity");
            if(t=="Game.Components.IMatRequester"&&n=="get_NextMissingMat")return BehavioralFlow.Signature(m,false,"Game.Data.MatRequest");
            if((t=="Game.Entity"||t=="Game.Entities.Entity")&&n=="get_IsActive")return true;
            if(t=="Game.Systems.AI.AIGoalCheckResult"&&n=="get_IsDoable")return true;
            if(n=="Invoke"&&e.Receiver!=null&&BehavioralFlow.FieldIs(e.Receiver,"Game.Systems.AI.AIGoal","CheckDoable"))return m.DeclaringType==((FieldInfo)e.Receiver.Data).FieldType&&BehavioralFlow.Signature(m,false,"Game.Systems.AI.AIGoalCheckResult","Game.Data.GameState","Game.Systems.AI.AIGoal");
            if(t=="Game.Data.EntityUtils"&&n=="IsWithinBounds")return BehavioralFlow.Signature(m,true,"System.Boolean","System.Int32");
            if(t==controller.FullName&&n=="TryFindStorageCandidate")return e.Receiver.Same(V.Arg(0))&&e.Args.Length==3&&e.Args[0].Same(V.Arg(1))&&e.Args[1].Kind=="isinst"&&((Type)e.Args[1].Data).FullName=="Game.Components.UnstoredMatComp"&&F(e.Args[1].Inputs[0],"Game.Systems.AI.AIGoal","Target",V.Arg(1))&&e.Args[2].Same(V.Arg(3))&&BehavioralFlow.Implies(e.Facts,e.Args[1],true); // structurally unreachable from armed requester scopes; prefix always pushes a disabled pile frame.
            if(t==controller.FullName&&(n=="IsGoalUsable"||n=="IsUsableRequest"||n=="DestinationPosFor"))return Helper((MethodInfo)m);
            return false;
        }
        static bool Helper(MethodInfo m)
        {
            if(!(m.Name=="IsGoalUsable"&&BehavioralFlow.Signature(m,false,"System.Boolean","Game.Systems.AI.AIGoal","System.Boolean")||m.Name=="IsUsableRequest"&&BehavioralFlow.Signature(m,false,"System.Boolean","Game.Data.MatRequest")||m.Name=="DestinationPosFor"&&BehavioralFlow.Signature(m,false,"System.Int32","Game.Components.IMatRequester")))return false;
            var f=BehavioralFlow.Analyze(m);if(!f.Accepted)return false;
            foreach(var e in f.Events) {
                if(e.Kind!="call")return false;if(SafeDiagnostic(e))continue;
                var n=e.Member.Name;var t=e.Member.DeclaringType.FullName;var mi=(MethodInfo)e.Member;
                bool query=t=="Game.Systems.AI.AIGoal"&&(n=="get_Agent"||n=="get_NonRetryable")&&!mi.IsStatic&&e.Args.Length==0&&e.Receiver.Same(V.Arg(1))&&(n=="get_Agent"?mi.ReturnType.FullName=="Game.Systems.AI.AIAgentComp":mi.ReturnType==typeof(bool))||t=="Game.Systems.AI.AIGoal"&&(n=="IsActive"||n=="IsFailed")&&mi.IsStatic&&mi.ReturnType==typeof(bool)&&Same(e.Args,V.Arg(1))||
                    t=="Game.Data.MatRequest"&&n=="get_Type"&&!mi.IsStatic&&mi.ReturnType.FullName=="Game.Constants.MatType"&&e.Args.Length==0&&e.Receiver.Same(V.Arg(1))||
                    t=="Game.Components.IMatRequester"&&n=="get_InPort"&&!mi.IsStatic&&mi.ReturnType==typeof(int)&&e.Args.Length==0&&e.Receiver.Same(V.Arg(1))||
                    t=="Game.Components.IWithEntity"&&n=="get_Entity"&&!mi.IsStatic&&mi.ReturnType.FullName=="Game.Data.Entity"&&e.Args.Length==0&&e.Receiver.Same(V.Arg(1))||
                    t=="Game.Data.EntityUtils"&&n=="IsWithinBounds"&&mi.IsStatic&&mi.ReturnType==typeof(bool)&&e.Args.Length==1;
                if(!query)return false;
            }
            // Check the helper's observable rejection/selection relation under each
            // finite truth assignment, not its complete IL expression or shape.
            if(m.Name=="IsGoalUsable") {
                for(int mask=0;mask<32;mask++) {
                    bool agent=(mask&1)!=0,active=(mask&2)!=0,failed=(mask&4)!=0,allow=(mask&8)!=0,nonretry=(mask&16)!=0;
                    var env=new Dictionary<string,object>{{"get_Agent",agent?new object():null},{"IsActive",active},{"IsFailed",failed},{"arg:2",allow},{"get_NonRetryable",nonretry}};
                    if(!Relation(f,env,agent?false:active||allow&&failed&&!nonretry))return false;
                }
            }else if(m.Name=="IsUsableRequest") {
                if(!NumericUses(f,v=>F(v,"Game.Data.MatRequest","Amount",V.Arg(1)),"cgt",0)||f.Paths.Any(p=>p.Facts.Select(x=>x.Test).Concat(new[]{p.Result}).Any(v=>WrongRequestField(v))))return false;
                for(int mask=0;mask<16;mask++) {
                    bool request=(mask&1)!=0,type=(mask&2)!=0,cancelled=(mask&4)!=0,amount=(mask&8)!=0;
                    var env=new Dictionary<string,object>{{"arg:1",request?new object():null},{"get_Type",type?new object():null},{"IsCancelled",cancelled},{"Amount",amount?1:0}};
                    if(!Relation(f,env,request&&type&&!cancelled&&amount))return false;
                }
            }else if(m.Name=="DestinationPosFor") {
                var portCall=f.Events.FirstOrDefault(e=>e.Kind=="call"&&e.Member.Name=="get_InPort");
                var entityCall=f.Events.FirstOrDefault(e=>Is(e,"Game.Components.IWithEntity","get_Entity"));
                if(portCall==null||entityCall==null||!NumericUses(f,v=>v.Same(portCall.Result),"cgt",0,true))return false;
                var fallback=Field(entityCall.Result,((MethodInfo)entityCall.Member).ReturnType,"PosIdx");
                foreach(var path in f.Paths) {
                    bool valid=BehavioralFlow.Implies(path.Facts,new V("cgt",null,portCall.Result,V.Const(0)),true)&&path.Facts.Any(x=>x.Truth&&BehavioralFlow.Call(x.Test,"Game.Data.EntityUtils","IsWithinBounds")&&Same(x.Test.Inputs,portCall.Result));
                    if(valid?!path.Result.Same(portCall.Result):!path.Result.Same(fallback))return false;
                }            }else return false;
            return true;
        }
        // Integer domains are not approximated by testing a few sample values.
        // Only the explicitly required numeric predicate may consume this value;
        // arbitrary equality tests, narrowing conversions and shifted thresholds
        // are refused before exhaustive Boolean path interpretation.
        static bool NumericUses(BehavioralFlow.Result flow,Func<V,bool> numeric,string comparison,int boundary,bool allowResult=false) {
            bool Valid(V value,V parent) {
                if(numeric(value))return allowResult&&parent!=null&&BehavioralFlow.Call(parent,"Game.Data.EntityUtils","IsWithinBounds")&&parent.Inputs.Length==1 || parent!=null&&parent.Kind==comparison&&parent.Inputs.Length==2&&parent.Inputs[0].Same(value)&&parent.Inputs[1].IsConst(boundary);
                return value.Inputs.All(x=>Valid(x,value));
            }
            return flow.Paths.All(p=>(allowResult&&numeric(p.Result)||Valid(p.Result,null))&&p.Facts.All(f=>Valid(f.Test,null)));
        }        static bool WrongRequestField(V value) => value.Kind=="field"&&value.Data is FieldInfo field&&field.DeclaringType.FullName=="Game.Data.MatRequest"&&(field.Name=="Amount"||field.Name=="IsCancelled")&&!value.Inputs[0].Same(V.Arg(1))||value.Inputs.Any(WrongRequestField);        static bool Relation(BehavioralFlow.Result f,Dictionary<string,object> env,object expected) {
            var paths=f.Paths.Where(p=>p.Facts.All(x=>Truth(Eval(x.Test,env))==x.Truth)).ToList();
            return paths.Count>0&&paths.All(p=>Convert.ToInt32(Eval(p.Result,env))==Convert.ToInt32(expected));
        }
    }
}
