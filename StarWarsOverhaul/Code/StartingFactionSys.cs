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
    readonly DroidSave droidSave=new DroidSave();
    internal static bool Legacy(GameState state) =>
      state?.Sys?.Known?.TryGetValue(Key, out var sys)==true &&
      sys is StartingFactionSys owner && owner.droidSave.Eligible;
    internal string SelectedId {get; private set;}="None";

    // Older Separatist saves can have a biological crew. Keep their population
    // and quest behavior. Only a new, explicitly configured roster opts in.
    internal bool DroidStart {get; private set;}
    internal static bool DroidWorld(GameState state) =>
      state?.Sys?.Get<StartingFactionSys>(Key)?.DroidStart==true;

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

    internal static bool IsSeparatistStart(GameSetupData data) =>
      data!=null && !data.IsQuickStart && drafts.TryGetValue(data,out var choice) && choice.Id=="SeparatistDroidArmy";

    static object hooks;
    [SelfInit(SelfInit.Stage.CoreDefs, 11)]
    static void Register()
    {
      GameSystems.Register(Key,()=>new StartingFactionSys());
      DroidSave.Register();
      DroidLegacy.Register();
      FactionConstruction.Register();
      HullChoices.Register();
      FactionEquipment.Register();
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
        sys.droidSave.NewWorld();
        sys.SelectedId=__0!=null && !__0.IsQuickStart && drafts.TryGetValue(__0,out var draft)
          ? StartingFactionCatalog.ValidId(draft.Id) : "None";
        sys.DroidStart=IsSeparatistStart(__0);
        FactionConstruction.Bind(__instance,sys.SelectedId);
        FactionEquipment.Bind(__instance,sys.SelectedId);
        ProcessHookLifecycle.SafeInfo("[StarWarsOverhaul] Starting faction new game: "+sys.SelectedId);
      } catch(Exception ex) { ProcessHookLifecycle.SafeWarn("[StarWarsOverhaul] Starting faction unavailable: "+ex.Message); }
    }

    protected override void OnInitialize() { FactionConstruction.Clear(S); FactionEquipment.Clear(S); SelectedId="None"; DroidStart=false; droidSave.Clear(); }
    public override void Unload() { FactionConstruction.Clear(S); FactionEquipment.Clear(S); SelectedId="None"; DroidStart=false; droidSave.Clear(); }
    public ComponentData Save()
    {
      var record=new ComponentData(0,Key);
      record.SetInt("Schema",1);
      record.SetString("FactionId",SelectedId);
      if(DroidStart)record.SetInt("DroidStart",1);
      droidSave.Save(record);
      return record;
    }
    public void Load(ComponentData data)
    {
      SelectedId=data!=null && data.GetInt("Schema",0)==1
        ? StartingFactionCatalog.ValidId(data.GetString("FactionId",null)) : "None";
      DroidStart=SelectedId=="SeparatistDroidArmy" && data?.GetInt("DroidStart",0)==1;
      droidSave.Restore(S,data);
      FactionConstruction.Bind(S,SelectedId);
      FactionEquipment.Bind(S,SelectedId);
      ProcessHookLifecycle.SafeInfo("[StarWarsOverhaul] Starting faction restored: "+SelectedId);
    }
  }
}
