using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using Game.Data;
using Game.Procgen;
using Game.Systems.Creatures;
using Game.Systems.Naming;
using Game.Systems.Quests;
using Game.Systems.UIUX;
using HarmonyLib;

namespace Game.Systems.StarWarsOverhaul
{
  internal static class SeparatistContracts
  {
    static MethodInfo Method(Type t,string name,Type result,params Type[] args)
    {
      var method=AccessTools.DeclaredMethod(t,name,args);
      if(method==null || method.ReturnType!=result)throw new MissingMethodException(t.Name,name);
      return method;
    }

    static bool Branch(List<CodeInstruction> code,int index,out int target)
    {
      target=-1;
      if(index<0 || index>=code.Count || code[index].opcode.FlowControl!=FlowControl.Cond_Branch ||
          !(code[index].operand is Label label))return false;
      target=code.FindIndex(x=>x.labels.Contains(label));
      return target>=0;
    }

    internal static bool Check(MethodInfo spawn,MethodInfo judge)
    {
      try
      {
        var stage=typeof(StartingAreaGenStage);
        var code=PatchProcessor.GetOriginalInstructions(spawn).Where(i=>i.opcode!=OpCodes.Nop).ToList();
        var robot=Method(stage,"BuildConstructionRobot",typeof(bool),typeof(int),typeof(int));
        var get=Method(typeof(BaseShipGenStage),"GetBeingData",typeof(BeingData),typeof(GameState),typeof(Species),typeof(BeingType),typeof(GameSetupData));
        int field(string name)=>code.FindIndex(i=>i.LoadsField(AccessTools.DeclaredField(stage,name)));
        int first=field("numRobots"),build=code.FindIndex(i=>i.Calls(robot));
        var reads=Enumerable.Range(0,code.Count).Where(i=>code[i].Calls(get)).ToArray();
        if(first<0 || first>=build || !Branch(code,first+1,out var exit) || exit<=build ||
           reads.Length!=3 || !reads.All(i=>i>0 && code[i-1].LoadsField(AccessTools.DeclaredField(stage,"config"))))return false;
        int drone=field("numDrones"),carrier=field("numCarriers");
        if(drone<=reads[0] || carrier<=reads[1] || drone>=reads[1] || carrier>=reads[2] ||
           !Branch(code,drone+1,out var d) || d>=reads[0] || !Branch(code,carrier+1,out var c) || c>=reads[1])return false;
        var crew=code.FindIndex(i=>i.LoadsField(AccessTools.DeclaredField(typeof(GameSetupData),"StartingBeings")));
        var organic=code.FindIndex(i=>i.Calls(AccessTools.PropertyGetter(typeof(Species),"IsBiological")));
        if(crew<=carrier || organic<=crew || organic>=reads[2] || !Branch(code,organic+1,out var skip) || skip<=reads[2])return false;
        int count=code.FindIndex(reads[2],i=>i.Calls(AccessTools.PropertyGetter(typeof(List<StartingBeingData>),"Count")));
        if(count<0 || !code[count+1].LoadsConstant(0) || !Branch(code,count+2,out var loop) || loop>=reads[2])return false;

        var q=typeof(QuestActivator);
        var tick=Method(q,"Tick",typeof(void));
        var validators=Method(typeof(QuestSys),"PassesValidators",typeof(bool),typeof(GameState),typeof(QuestDef));
        var set=Method(typeof(QuestSys),"SetGlobalBools",typeof(bool),typeof(QuestBools));
        var remove=Method(q,"RemoveFromAutoAdd",typeof(void),typeof(QuestDef));
        var verdict=PatchProcessor.GetOriginalInstructions(judge).Where(x=>x.opcode!=OpCodes.Nop).ToList();
        int valid=verdict.FindIndex(i=>i.Calls(validators));
        int scenarios=verdict.FindIndex(i=>i.LoadsField(AccessTools.DeclaredField(typeof(QuestDef),"ForScenarios")));
        if(valid<0 || scenarios<=valid || !verdict[verdict.Count-2].LoadsConstant((int)QuestOfferVerdict.Give) ||
           verdict.Last().opcode!=OpCodes.Ret)return false;
        var flow=PatchProcessor.GetOriginalInstructions(tick).Where(x=>x.opcode!=OpCodes.Nop).ToList();
        int decision=flow.FindIndex(x=>x.Calls(judge));
        if(decision<0)return false;
        int branch=flow.FindIndex(decision,x=>x.LoadsConstant((int)QuestOfferVerdict.SkipForScenario))+1;
        if(branch<=decision || (flow[branch].opcode!=OpCodes.Beq && flow[branch].opcode!=OpCodes.Beq_S) ||
           !Branch(flow,branch,out var start))return false;
        int advance=flow.FindIndex(start,i=>i.Calls(set));
        int stop=flow.FindIndex(start,i=>i.opcode==OpCodes.Ret);
        return advance>start && flow[advance-1].LoadsField(AccessTools.DeclaredField(typeof(QuestDef),"SetOnComplete"))
          && stop>advance && flow.GetRange(advance,stop-advance).Any(i=>i.Calls(remove));
      }
      catch(Exception e){ProcessHookLifecycle.SafeWarn("[StarWarsOverhaul] Separatist contract unavailable "+e.Message);return false;}
    }
  }
}
