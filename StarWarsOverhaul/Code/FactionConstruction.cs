using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using Game.Data;
using Game.Systems.UIUX;
using Game.Tools;
using Game.Utils;
using HarmonyLib;
using Kind = AutoUtilitiesModFramework.FrameworkHookKind;

namespace Game.Systems.StarWarsOverhaul
{
  internal static class FactionConstruction
  {
    static object hooks;
    static bool ready;
    // New returns an iterator that increments GameId after the creation postfix.
    // Replace on every creation/restore and clear on system reset or unload.
    static readonly ConditionalWeakTable<GameState,StartingProfile> scopes = new ConditionalWeakTable<GameState,StartingProfile>();
    internal static void Clear(GameState state)
    {
      if (state != null) scopes.Remove(state);
    }
    internal static void Bind(GameState state,string id)
    {
      Clear(state);
      if (!ready || id=="None" || state==null) return;
      try
      {
        var profile=StartingFactionLoader.Load().Resolve(id);
        scopes.Add(state,profile);
        ProcessHookLifecycle.SafeInfo("[StarWarsOverhaul] Construction profile active for "+profile.Id);
      }
      catch (Exception ex) { ProcessHookLifecycle.SafeWarn("[StarWarsOverhaul] Construction profile unavailable "+ex.Message); }
    }
    internal static StartingProfile For(GameState state) =>
      state!=null && !ProcessHookLifecycle.RestartRequired && scopes.TryGetValue(state,out var profile) ? profile : null;

    internal static void Register()
    {
      try
      {
        var tool=typeof(ToolPlaceTiles);
        var copy=typeof(BuildACopyAction);
        var targets=new List<MethodBase>();
        var handlers=new List<MethodInfo>();
        var kinds=new List<Kind>();
        void Hook(Type type,string name,Type result,string handler,Kind kind,params Type[] args)
        {
          var method=AccessTools.DeclaredMethod(type,name,args);
          if (method==null || method.ReturnType!=result || method.IsStatic!=(name=="BuildACopy"))
            throw new MissingMethodException(type.Name,name);
          targets.Add(method);
          handlers.Add(AccessTools.DeclaredMethod(typeof(FactionConstruction),handler));
          kinds.Add(kind);
        }
        if (AccessTools.Field(tool,"S")?.FieldType!=typeof(GameState) ||
            AccessTools.Field(typeof(BuildTileSearchAdapter),"Results")?.FieldType!=typeof(List<BaseSearchResult>))
          throw new MissingFieldException("Construction UI fields");
        Hook(tool,"get_UnlockedParams",typeof(List<string>),nameof(Menu),Kind.Postfix);
        Hook(typeof(BuildTileSearchAdapter),"Query",typeof(void),nameof(Search),Kind.Postfix,typeof(string),typeof(string),typeof(Regex));
        Hook(tool,"IsAbleToPlace",typeof(bool),nameof(Preview),Kind.Postfix,typeof(int),typeof(bool),typeof(bool));
        Hook(tool,"PlaceTile",typeof(void),nameof(Place),Kind.Prefix,typeof(int),typeof(bool));
        Hook(tool,"PlaceTiles",typeof(void),nameof(PlaceMany),Kind.Prefix,typeof(List<int>));
        Hook(copy,"ApplyFor",typeof(bool),nameof(Single),Kind.Prefix,typeof(GameState),typeof(Tile),typeof(EntityActionData).MakeByRefType());
        Hook(copy,"BuildACopy",typeof(bool),nameof(Multiple),Kind.Prefix,typeof(List<Tile>),typeof(bool),typeof(int).MakeByRefType());
        // Reject new orders before planning capture or debris clearing.
        ready=ProcessHookLifecycle.Ensure(ref hooks,"FactionConstruction","jleas.stardeus.starwarsoverhaul.factionconstruction",
          targets.ToArray(),handlers.ToArray(),kinds.ToArray(),Priority.First);
      }
      catch(Exception ex) { ProcessHookLifecycle.SafeWarn("[StarWarsOverhaul] Construction hooks unavailable "+ex.Message); }
    }
    static string Canonical(string id) => id==null ? null : The.Defs.Get(id)?.Id ?? id;
    static void Menu(GameState ___S,ref List<string> __result) =>
      __result=ConstructionPolicy.Filter(For(___S),__result,Canonical);
    static void Search(List<BaseSearchResult> ___Results)
    {
      var profile=For(A.S);
      if (profile==null) return;
      for(int i=___Results.Count-1;i>=0;i--)
        if (___Results[i] is BuildTileSearchResult item && !ConstructionPolicy.Allows(profile,item.Id))
          ___Results.RemoveAt(i);
    }
    static bool Place(ToolPlaceTiles __instance,GameState ___S)
    {
      var profile=For(___S);
      return profile==null || __instance.Reinstallable!=null ||
        ConstructionPolicy.Allows(profile,Canonical(__instance.CurrentParam));
    }
    static bool PlaceMany(ToolPlaceTiles __instance,GameState ___S) => Place(__instance,___S);
    static void Preview(ToolPlaceTiles __instance,GameState ___S,ref bool __result)
    {
      if (__result && !Place(__instance,___S)) __result=false;
    }
    static bool Single(GameState __0,Tile __1,ref EntityActionData __2,ref bool __result)
    {
      if (ConstructionPolicy.Allows(For(__0),CopyId(__1))) return true;
      __2=EntityActionData.Unavailable;
      __result=false;
      return false;
    }
    static string CopyId(Tile t) => EntityUtils.ParentObj(t).Definition.Id;
    static bool Multiple(ref List<Tile> __0,ref int __2,ref bool __result)
    {
      if (__0==null || __0.Count==0) return true;
      __0=ConstructionPolicy.Filter(For(__0[0].S),__0,CopyId);
      if (__0.Count!=0) return true;
      __2=0;
      __result=false;
      return false;
    }
  }
}
