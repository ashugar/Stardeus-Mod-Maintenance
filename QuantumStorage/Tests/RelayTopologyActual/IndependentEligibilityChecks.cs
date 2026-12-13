using System;
using System.Reflection;
using Game.Components;
using Game.Systems.AI;
using Game.Systems.QuantumStorage.Relays;
static partial class NanoAdvisoryProgram {
sealed class RequesterTarget : IMatRequester { }
sealed class RequesterPileTarget : UnstoredMatComp, IMatRequester { }
static NanobotCandidateQueries.CandidateState Prefix(World w, object target) {
var args=new object[]{w.State,new AIGoal{Target=target},false,null};
typeof(NanobotCandidateQueries).GetMethod("CandidateBefore",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,args);
return (NanobotCandidateQueries.CandidateState)args[3];}
static void IndependentEligibilityChecks() {
var w=new World();w.Relay(10);w.Build();Enable(w);
object[] targets={new RequesterTarget(),new UnstoredMatComp(),new RequesterPileTarget(),new object(),null};
for(int outer=0;outer<targets.Length;outer++)for(int inner=0;inner<targets.Length;inner++) {
var a=Prefix(w,targets[outer]);var da=NanobotCandidateQueries.EnterDecision(w.Inventory);
Must(NanobotCandidateQueries.IsAdvisory(w.Inventory)==(outer==0),"outer target qualification "+outer);
var b=Prefix(w,targets[inner]);
Must(!NanobotCandidateQueries.IsAdvisory(w.Inventory),"old outer decision never leaks into nested candidate "+outer+"/"+inner);
var db=NanobotCandidateQueries.EnterDecision(w.Inventory);
Must(NanobotCandidateQueries.IsAdvisory(w.Inventory)==(outer==0&&inner==0),"nested target qualification "+outer+"/"+inner);
NanobotCandidateQueries.ExitDecision(db);Must(!NanobotCandidateQueries.IsAdvisory(w.Inventory),"inner decision exit cannot reuse outer decision before candidate exit");
NanobotCandidateQueries.ExitCandidate(b);Must(NanobotCandidateQueries.IsAdvisory(w.Inventory)==(outer==0),"outer eligibility restored after nested strict/eligible frame");
NanobotCandidateQueries.ExitDecision(da);NanobotCandidateQueries.ExitCandidate(a);Must(!NanobotCandidateQueries.IsAdvisory(w.Inventory),"final frame cleanup");
}
Console.WriteLine("Independent requester/pile/both/unknown/null 5x5 nested prefix crossproduct: 150 assertions");
}
}
