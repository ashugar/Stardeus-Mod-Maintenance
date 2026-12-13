using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using Game.Components;
using Game.Data;
using Game.Systems.UIUX;
using Game.Utils;
using HarmonyLib;
using KL.Utils;

namespace Game.Systems.StarWarsOverhaul
{
  public sealed class StartingFactionSys : GameSystem, ISaveable
  {
    const string Key="StarWarsOverhaulStartingFaction";
    public override string Id => Key;
    internal string SelectedId {get; private set;}="None";

    // Core disposes the menu before GameState.New and can retry generation with the
    // same config. Keep only the ID alive with that config, never a widget or world.
    internal sealed class Choice { internal string Id="None"; }
    static readonly ConditionalWeakTable<GameSetupData,Choice> drafts=new ConditionalWeakTable<GameSetupData,Choice>();
    internal static Choice Begin(GameSetupData data)
    {
      drafts.Remove(data);
      var choice=new Choice();
      drafts.Add(data,choice);
      return choice;
    }

    static object hooks;
    [SelfInit(SelfInit.Stage.CoreDefs, 11)]
    static void Register()
    {
      GameSystems.Register(Key,()=>new StartingFactionSys());
      var target=AccessTools.Method(typeof(GameState),"New",new[]{typeof(GameSetupData)});
      if(target==null){ProcessHookLifecycle.SafeWarn("[StarWarsOverhaul] Starting faction creation hook unavailable");return;}
      ProcessHookLifecycle.Ensure(ref hooks,"StartingFactionCreation","jleas.stardeus.starwarsoverhaul.startingfactioncreation",
        new MethodBase[]{target},new[]{AccessTools.Method(typeof(StartingFactionSys),nameof(Created))},new[]{false});
    }

    static void Created(GameState __instance,GameSetupData __0)
    {
      try {
        var sys=__instance.Sys.Get<StartingFactionSys>(Key);
        if(sys==null)return;
        sys.SelectedId=__0!=null && !__0.IsQuickStart && drafts.TryGetValue(__0,out var draft)
          ? StartingFactionCatalog.ValidId(draft.Id) : "None";
        ProcessHookLifecycle.SafeInfo("[StarWarsOverhaul] Starting faction new game: "+sys.SelectedId);
      } catch(Exception ex) { ProcessHookLifecycle.SafeWarn("[StarWarsOverhaul] Starting faction unavailable: "+ex.Message); }
    }

    protected override void OnInitialize() { SelectedId="None"; }
    public override void Unload() { SelectedId="None"; }
    public ComponentData Save()
    {
      var record=new ComponentData(0,Key);
      record.SetInt("Schema",1);
      record.SetString("FactionId",SelectedId);
      return record;
    }
    public void Load(ComponentData data)
    {
      SelectedId=data!=null && data.GetInt("Schema",0)==1
        ? StartingFactionCatalog.ValidId(data.GetString("FactionId",null)) : "None";
      ProcessHookLifecycle.SafeInfo("[StarWarsOverhaul] Starting faction restored: "+SelectedId);
    }
  }
}
