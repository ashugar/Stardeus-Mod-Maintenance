using System;
using System.Collections.Generic;

using System.Reflection;

using HarmonyLib;

namespace Game.Systems.StarWarsOverhaul
{
  internal static class ReviewedPatchCompatibility
  {
    internal enum Policy { Legality, Comparison, Headwear, Stock, Trade, Craft, CanCraft }
    // H&H is optional. Review individual callbacks and their decision helpers.
    // No DLL version, MVID, token or file hash participates in these checks.
    private sealed class Role
    {
      internal readonly string Owner, Method;
      internal readonly string[] Helpers;
      internal Role(string method, params string[] helpers)
      {
        Method=method; Helpers=helpers;
        Owner="GuestDeckLocal."+method.Substring(0,method.IndexOf('.'));
      }
    }
    private static readonly Role spa=new Role("SpaAppearance.Position","SpaAppearance.Active","SpaAppearance.BodyBounds");
    private static readonly Role bind=new Role("ServiceLocalStock.BindOrder","ServiceLocalStock.Bind");
    private static readonly Role bar=new Role("HotelBarBeverages.CanCraft","HotelBarBeverages.IsDrink","GuestBarComp.IsBarDefinition");
    private static readonly Role guestTarget=new Role("GuestCombatSafety.Target","GuestCombatSafety.Applies","RescueTruce.Covers","GuestDeckSys.For","HotelLedger.IsHotelGuest");
    private static readonly Role guestStart=new Role("RescueTruce.BlockCrewFight","RescueTruce.ProtectedPair","RescueTruce.Covers","GuestDeckSys.For","HotelLedger.IsHotelGuest");
    private static readonly Role guestFilter=new Role("RescueTruce.FilterTarget","RescueTruce.ProtectedPair","RescueTruce.Covers","GuestDeckSys.For","HotelLedger.IsHotelGuest");
    private static readonly Role drink=new Role("ActiveDrinkProtection.Transfer","ActiveDrinkProtection.Consumer");
    private static readonly Role[] roles={spa,bind,bar,guestTarget,guestStart,guestFilter,drink};
    private static readonly Dictionary<MethodInfo,Role> reviewed=new Dictionary<MethodInfo,Role>();
    private static readonly Dictionary<MethodInfo,string> validated=new Dictionary<MethodInfo,string>();
    private static readonly string[] noOrder=Array.Empty<string>();
    private static void VerifyMethod(MethodInfo method,string key)
    {
      if(method==null)throw new MissingMethodException(key);
      if(validated.TryGetValue(method,out var known))
      {
        if(known!=key)throw new InvalidOperationException(key+" unavailable or rejected");
        return;
      }
      validated.Add(method,null);
      try { HospitalityContract.Verify(method,key); validated[method]=key; }
      catch(Exception e){throw new InvalidOperationException(key+" - "+e.Message);}
    }
    private static void ReviewHospitality(MethodInfo method)
    {
      lock(gate)
      {
        if(reviewed.ContainsKey(method))return;
        reviewed.Add(method,null);
        var assembly=method.Module.Assembly;
        var name=method.DeclaringType?.FullName+"."+method.Name;
        try
        {
          foreach(var role in roles)
          {
            if(name!="GuestDeck."+role.Method)continue;
            VerifyMethod(method,role.Method);
            foreach(var key in role.Helpers)
            {
              int split=key.LastIndexOf('.');
              var type=assembly.GetType("GuestDeck."+key.Substring(0,split),true);
              VerifyMethod(type.GetMethod(key.Substring(split+1),BindingFlags.Static|BindingFlags.Instance|BindingFlags.Public|
                BindingFlags.NonPublic|BindingFlags.DeclaredOnly),key);
            }
            reviewed[method]=role;
            ProcessHookLifecycle.SafeInfo("[StarWarsOverhaul] H&H callback verified: "+name);
            return;
          }
          throw new InvalidOperationException("unreviewed callback");
        }
        catch(Exception ex)
        {
          ProcessHookLifecycle.SafeWarn("[StarWarsOverhaul] H&H callback rejected: "+name+" - "+ex.Message);
        }
      }
    }
    private static bool Match(Patch patch,Role role)
    {
      if(patch.owner!=role.Owner || !Ordering(patch,noOrder))return false;
      lock(gate)return reviewed.TryGetValue(patch.PatchMethod,out var found) && found==role;
    }
    private static readonly MethodInfo materialTake = AccessTools.DeclaredMethod(typeof(Game.Components.UnstoredMatComp), "Take",
      new[] { typeof(Game.Constants.MatType), typeof(Game.Data.Being), typeof(int), typeof(object) });
    private static readonly object gate = new object();
    internal static bool Prepare(MethodBase target, MethodInfo own, string owner, Policy policy)
    {
      try
      {
        var info = Harmony.GetPatchInfo(target);
        if (info != null)
        {
          foreach (var patch in info.Prefixes) PrepareModule(patch.PatchMethod, policy);
          foreach (var patch in info.Postfixes) PrepareModule(patch.PatchMethod, policy);
        }
        return Check(target, own, owner, policy, false);
      }
      catch { return false; }
    }
    private static void PrepareModule(MethodInfo method, Policy policy)
    {
      if (method == null) return;
      if (method.Module.Assembly.GetName().Name=="GuestDeck.Local")
      {
        ReviewHospitality(method);
        return;
      }
      if (policy == Policy.Comparison) EquipmentPeer.Prepare(method);
    }
    internal static bool Check(MethodBase target, MethodInfo own, string owner, Policy policy, bool requireOwn = true)
    {
      try
      {
        if (!Target(target, policy) || own == null || !own.IsStatic || own.Module.Assembly != typeof(ReviewedPatchCompatibility).Assembly) return false;
        var info = Harmony.GetPatchInfo(target);
        if (info == null) return !requireOwn;
        if (info.Transpilers.Count != 0 || info.Finalizers.Count != 0) return false;
        int ownCount = 0, etCount = 0, taccCount = 0, spaCount = 0, introCount = 0;
        bool introduction = policy >= Policy.Stock;
        foreach (var patch in info.Prefixes)
        {
          if (introduction)
          {
            if (patch.owner == owner && patch.PatchMethod == own && Ordering(patch, new string[0])) { if (++ownCount != 1) return false; }
            else if ((policy == Policy.CanCraft && (Match(patch, bar))) || (policy == Policy.Craft && (Match(patch, bind)))) { if (++introCount != 1) return false; }
            else return false;
            continue;
          }
          if (policy != Policy.Comparison) return false;
          if (EquipmentPeer.Matches(patch, false)) { if (++etCount != 1) return false; }
          else if (EquipmentPeer.Matches(patch, true)) { if (++taccCount != 1) return false; }
          else return false;
        }
        foreach (var patch in info.Postfixes)
        {
          if (introduction) return false;
          if (patch.owner == owner && patch.PatchMethod == own && Ordering(patch, new string[0]))
          { if (++ownCount != 1) return false; }
          else if (policy == Policy.Headwear && Match(patch, spa)) { if (++spaCount != 1) return false; }
          else return false;
        }
        return ownCount == 1 || (!requireOwn && ownCount == 0);
      }
      catch { return false; }
    }
    internal static void PrepareMaterialTake(MethodBase target)
    {
      if (materialTake == null || target != materialTake) return;
      var info = Harmony.GetPatchInfo(target);
      if (info != null) foreach (var patch in info.Prefixes) PrepareModule(patch.PatchMethod, Policy.Stock);
    }
    internal static bool MaterialTakePrefix(MethodBase target, Patch patch) =>
      materialTake != null && target == materialTake && Match(patch, drink);
    // Prefix-only check; Habitat Compatible separately rejects unsupported kinds.
    internal static bool MaterialTakeMembership(MethodBase target, Patches info)
    {
      if (materialTake == null || target != materialTake || info == null) return true;
      int count = 0;
      foreach (var patch in info.Prefixes)
        if (!MaterialTakePrefix(target, patch) || ++count > 1) return false;
      return true;
    }
    internal static void PrepareSafety(MethodBase target)
    { var info=Harmony.GetPatchInfo(target); if(info!=null) foreach(var patch in info.Prefixes) PrepareModule(patch.PatchMethod,Policy.Stock); }
    internal static bool SafetyPrefix(MethodBase target, Patch patch)
    {
      if(target==RancorGuestPeer.TargetMethod) return Match(patch, guestTarget) || Match(patch, guestFilter);
      return target==RancorGuestPeer.StartMethod && (Match(patch, guestStart));
    }
    internal static bool SafetyPrefixMembership(MethodBase target, Patches info)
    {
      if(info==null || (target!=RancorGuestPeer.TargetMethod && target!=RancorGuestPeer.StartMethod)) return true;
      int targets=0,filters=0,starts=0;
      foreach(var patch in info.Prefixes)
      {
        if(patch.owner=="jleas.stardeus.starwarsoverhaul.rancor") continue;
        if(!SafetyPrefix(target,patch)) return false;
        if(Match(patch, guestTarget)) { if(++targets>1) return false; }
        else if(Match(patch, guestFilter)) { if(++filters>1) return false; }
        else if(Match(patch, guestStart)) { if(++starts>1) return false; }
        else return false;
      }
      return true;
    }
    private static bool Parameters(MethodBase method, string[] expected)
    {
      var actual = method.GetParameters();
      if (actual.Length != expected.Length) return false;
      for (int i = 0; i < actual.Length; i++) if (actual[i].ParameterType.FullName != expected[i]) return false;
      return true;
    }
    private static bool Ordering(Patch patch, string[] before) => patch.priority == 400 && Same(patch.before, before) && Same(patch.after, noOrder);
    private static bool Same(string[] actual, string[] expected)
    {
      if (actual == null || actual.Length != expected.Length) return false;
      for (int i = 0; i < actual.Length; i++) if (actual[i] != expected[i]) return false;
      return true;
    }
    private static bool EquipmentArguments(MethodInfo method, Type first, Type second, string firstName, string secondName)
    {
      var args = method.GetParameters();
      return args.Length == 2 && args[0].ParameterType == first && args[1].ParameterType == second &&
        args[0].Name == firstName && (secondName == null || args[1].Name == secondName);
    }
    private static bool Target(MethodBase target, Policy policy)
    {
      var method = target as MethodInfo;
      if (method == null || (method.IsStatic && policy != Policy.Stock && policy != Policy.Trade) || method.ContainsGenericParameters) return false;
      if (policy == Policy.Stock) return method.DeclaringType == typeof(Game.Systems.Trade.BeingTrade) && method.Name == "CanStock" && method.IsStatic && method.ReturnType == typeof(bool) && Parameters(method,new[]{"Game.Data.GameState","Game.Systems.Trade.Trader","Game.Systems.Creatures.Species"});
      if (policy == Policy.Trade) return method.DeclaringType == typeof(Game.Systems.Trade.BeingTrade) && method.Name == "CanTrade" && method.IsStatic && method.ReturnType == typeof(bool) && Parameters(method,new[]{"Game.Data.GameState","Game.Systems.Trade.Trader","Game.Systems.Creatures.Species","System.Boolean"});
      if (policy == Policy.Craft) return method.DeclaringType == typeof(Game.Systems.Crafting.CraftingOrder) && method.Name == "ShouldStopProducing" && method.ReturnType == typeof(bool) && Parameters(method,new[]{"Game.Data.GameState"});
      if (policy == Policy.CanCraft) return method.DeclaringType == typeof(Game.Systems.Crafting.MultiCrafterComp) && method.Name == "CanCraft" && method.ReturnType == typeof(bool) && Parameters(method,new[]{"Game.Systems.Crafting.Craftable"});
      if (policy == Policy.Legality) return method.DeclaringType == typeof(Game.Systems.Items.InventoryItemDef) && method.Name == "IsAllowedFor" && method.ReturnType == typeof(bool) &&
        EquipmentArguments(method,typeof(Game.Systems.Creatures.Species),typeof(Game.Data.Factions.FactionDef),"body",null);
      if (policy == Policy.Comparison) return method.DeclaringType == typeof(Game.Systems.Items.InventoryItemSlot) && method.Name == "BetterItem" && method.ReturnType == typeof(Game.Systems.Items.ObjData) &&
        EquipmentArguments(method,typeof(Game.Systems.Items.ObjData),typeof(Game.Systems.Items.ObjData),"a","b");
      return method.DeclaringType == typeof(Game.Components.BeingLooksComp) && method.Name == "BuildSpriteSetFor" && method.ReturnType == typeof(void) &&
        Parameters(method, new[] { "Game.Constants.Facing+Type", "System.Boolean" });
    }
  }
}

