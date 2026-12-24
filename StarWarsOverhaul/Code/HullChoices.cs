using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using Game.Data;
using Game.Systems.Areas;
using Game.UI;
using Game.Utils;
using Game.Systems.UIUX;
using Game.Visuals.Hull;
using HarmonyLib;
using KL.Utils;

namespace Game.Systems.StarWarsOverhaul
{
  internal static class HullChoices
  {
    static object hooks;
    internal static void Register()
    {
      try
      {
        var popup=AccessTools.DeclaredMethod(typeof(AreasContextPopup),"LoadPopupContent",
          new[]{typeof(Lifetime),typeof(WGroup),typeof(WGroup)});
        if(popup==null || popup.IsStatic || popup.ReturnType!=typeof(string))
          throw new MissingMethodException("Rooms popup");
        ProcessHookLifecycle.Ensure(ref hooks,"HullChoices","jleas.stardeus.starwarsoverhaul.hullchoices",
          new MethodBase[]{popup},new[]{AccessTools.DeclaredMethod(typeof(HullChoices),nameof(FilterPopup))},
          new[]{AutoUtilitiesModFramework.FrameworkHookKind.Transpiler});
      }
      catch(Exception ex) { ProcessHookLifecycle.SafeWarn("[StarWarsOverhaul] Hull choices unavailable "+ex.Message); }
    }

    // Filter before Core captures the list for both the dropdown and its selection callback.
    // Leave renderer, global style catalogue and saved ship data alone.
    static IEnumerable<CodeInstruction> FilterPopup(IEnumerable<CodeInstruction> instructions)
    {
      var code=instructions.ToList();
      var read=AccessTools.DeclaredMethod(typeof(HullDetails),"Tilesets",Type.EmptyTypes);
      var state=AccessTools.DeclaredField(typeof(AreasContextPopup),"S");
      if(read==null || !read.IsStatic || read.ReturnType!=typeof(List<string>) ||
         state==null || state.IsStatic || state.FieldType!=typeof(GameState) ||
         code.Count(x=>x.Calls(read))!=1)
      {
        ProcessHookLifecycle.SafeWarn("[StarWarsOverhaul] Unrecognized hull dropdown, retaining Core choices.");
        return code;
      }
      code.InsertRange(code.FindIndex(x=>x.Calls(read))+1,new[]{
        new CodeInstruction(OpCodes.Ldarg_0),new CodeInstruction(OpCodes.Ldfld,state),
        new CodeInstruction(OpCodes.Call,AccessTools.DeclaredMethod(typeof(HullChoices),nameof(Choices)))});
      // Only change the options handed to this dropdown. Keep the captured IDs for selection.
      var load=AccessTools.DeclaredMethod(typeof(WDropdown),"Load",new[]{typeof(List<string>),typeof(int),typeof(Action<int>)});
      if(load!=null && !load.IsStatic && load.ReturnType==typeof(void) && code.Count(x=>x.Calls(load))==1)
      {
        var call=code.Single(x=>x.Calls(load));
        call.opcode=OpCodes.Call;
        call.operand=AccessTools.DeclaredMethod(typeof(HullChoices),nameof(LoadLabels));
      }
      else ProcessHookLifecycle.SafeWarn("[StarWarsOverhaul] Retaining native hull labels.");
      return code;
    }
    static void LoadLabels(WDropdown dropdown,List<string> ids,int selected,Action<int> choose) =>
      dropdown.Load(ids.ConvertAll(SourceSections.HullLabel),selected,choose);
    static List<string> Choices(List<string> names,GameState state) =>
      ConstructionPolicy.Hulls(FactionConstruction.For(state),names);
  }
}
