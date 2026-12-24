using System;
using System.Reflection;
using Game.Constants;
using Game.Data;
using Game.Tools;
using Game.Utils;
using Game.Systems.ConstructionSections;
using HarmonyLib;
using KL.Utils;

namespace Game.Systems.StarWarsOverhaul
{
  public sealed class BuildMenuSectionsSys : GameSystem
  {
    private static object declaration;
    private static WeakReference<BuildMenuSectionsSys> current;
    public override string Id => "StarWarsOverhaulBuildMenuSections";
    public override bool SkipInSandbox => false;
    [SelfInit]
    private static void Register() => GameSystems.Register("StarWarsOverhaulBuildMenuSections",()=>new BuildMenuSectionsSys());

    protected override void OnInitialize()
    {
      current=new WeakReference<BuildMenuSectionsSys>(this);
      var method=AccessTools.DeclaredMethod(typeof(ToolPlaceTiles),"CanShowInBuildMenu",new[]{typeof(Def)});
      if(method==null || !method.IsStatic || method.ReturnType!=typeof(bool) ||
          !ProcessHookLifecycle.Ensure(ref declaration,"EmblemVisibility","jleas.stardeus.starwarsoverhaul.emblems",
            new MethodBase[]{method},new[]{AccessTools.DeclaredMethod(typeof(BuildMenuSectionsSys),nameof(HideEmblems))},new[]{false}))
        ProcessHookLifecycle.SafeWarn("[StarWarsOverhaul] Emblem visibility unavailable.");
      FactionIdentity.RegisterSections(S);
    }
    static void HideEmblems(Def __0,ref bool __result)
    {
      if(__result && __0!=null && FactionIdentity.IsEmblem(__0.Id) && !ProcessHookLifecycle.RestartRequired &&
          current!=null && current.TryGetTarget(out var owner) && owner.S!=null && GameState.IsCurrent(owner.S))
        __result=false;
    }
    public override void Unload()=>Clear();
    public override void OnDeactivate()=>Clear();
    void Clear()
    {
      if(current==null || !current.TryGetTarget(out var owner) || !ReferenceEquals(owner,this))return;
      current=null;
      SectionApi.Unregister(S,"StarWarsOverhaul");
    }
  }
}
