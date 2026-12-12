using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using HarmonyLib;

namespace Game.Systems.StarWarsOverhaul
{
  // Reviewed binary pins are intentionally not refreshed automatically. File hashes
  // identify disk bytes; loaded MVID/token/signature checks bind that evidence to
  // the concrete loaded method, without claiming to attest loaded IL bytes.
  internal static class ReviewedPatchCompatibility
  {
    internal enum Policy { Legality, Comparison, Headwear, Stock, Trade, Craft, CanCraft }
    private sealed class Peer
    {
      internal string Owner, Assembly, Mvid, Hash, Type, Name, Return;
      internal int Token;
      internal string[] Parameters, Before = new string[0];
    }
    private static readonly Peer et = new Peer {
      Owner = "ExpandedTraitsMod.Runtime.Bootstrap", Assembly = "ExpandedTraitsMod, Version=0.1.7.0, Culture=neutral, PublicKeyToken=null",
      Mvid = "756b434c-ba8a-48ca-991f-218868e83f0c", Hash = "DA31900B50998BD06C9BACC9BDB61E93BD041E6FD7ADE408DE1E79B26C1CF67B",
      Type = "ExpandedTraitsMod.MinimalistEquipmentPatch", Name = "Prefix", Return = "System.Boolean", Token = 0x06000084,
      Parameters = new[] { "Game.Systems.Items.InventoryItemSlot", "Game.Systems.Items.ObjData", "Game.Systems.Items.ObjData", "Game.Systems.Items.ObjData&" } };
    private static readonly Peer tacc = new Peer {
      Owner = "TraitAndClothingCompatibility.Notifications", Assembly = "TraitAndClothingCompatibility, Version=1.1.8.0, Culture=neutral, PublicKeyToken=null",
      Mvid = "06d97258-12d4-43a3-834f-92f0677d8c7b", Hash = "D5466509813E28B5963A4F0B2F8C9DD137BDABE4D9F7A705D466471FD3E3DA09",
      Type = "TraitAndClothingCompatibility.MoodFirstEquipmentPatch", Name = "Prefix", Return = "System.Boolean", Token = 0x060000E3,
      Before = new[] { "ExpandedTraitsMod.Runtime.Bootstrap" }, Parameters = et.Parameters };
    private static readonly Peer spa = new Peer {
      Owner = "GuestDeckLocal.SpaAppearance", Assembly = "GuestDeck.Local, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null",
      Mvid = "7c3dab41-40fe-498a-af30-614fa4e4ea3a", Hash = "7A4EC40A4B4E943CD07865F2E7376FD110D5E82A21BB34605FDF78DA4BD191C0",
      Type = "GuestDeck.SpaAppearance", Name = "Position", Return = "System.Void", Token = 0x0600076F,
      Parameters = new[] { "Game.Components.BeingLooksComp", "Game.Constants.Facing+Type", "System.Boolean" } };
    private static readonly Peer guestTarget = new Peer {
      Owner = "GuestDeckLocal.GuestCombatSafety",
      Assembly = "GuestDeck.Local, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null",
      Mvid = "309db222-f0d8-48db-a36a-8600b998ab10",
      Hash = "944C8C2EDF49DD282C2D7D3B560DBC56692E778A476D204D52C2CBED5112F599",
      Type = "GuestDeck.GuestCombatSafety",
      Name = "Target",
      Return = "System.Void",
      Token = 100663894, Parameters = new[] { "Game.Systems.AI.Combat.CombatUnit", "Game.Systems.AI.Combat.CombatUnit&" } };
    private static readonly Peer bar = new Peer {
      Owner = "GuestDeckLocal.HotelBarBeverages",
      Assembly = "GuestDeck.Local, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null",
      Mvid = "309db222-f0d8-48db-a36a-8600b998ab10",
      Hash = "944C8C2EDF49DD282C2D7D3B560DBC56692E778A476D204D52C2CBED5112F599",
      Type = "GuestDeck.HotelBarBeverages",
      Name = "CanCraft",
      Return = "System.Boolean",
      Token = 100664382, Parameters = new[] { "Game.Systems.Crafting.MultiCrafterComp", "Game.Systems.Crafting.Craftable", "System.Boolean&" } };
    private static readonly Peer guestStart = new Peer {
      Owner = "GuestDeckLocal.RescueTruce",
      Assembly = "GuestDeck.Local, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null",
      Mvid = "309db222-f0d8-48db-a36a-8600b998ab10",
      Hash = "944C8C2EDF49DD282C2D7D3B560DBC56692E778A476D204D52C2CBED5112F599",
      Type = "GuestDeck.RescueTruce",
      Name = "BlockCrewFight",
      Return = "System.Boolean",
      Token = 100665043, Parameters = new[] { "Game.Systems.AI.Combat.CombatUnit", "Game.Systems.AI.Combat.CombatUnit", "System.Boolean&" } };
    private static readonly Peer guestFilter = new Peer {
      Owner = "GuestDeckLocal.RescueTruce",
      Assembly = "GuestDeck.Local, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null",
      Mvid = "309db222-f0d8-48db-a36a-8600b998ab10",
      Hash = "944C8C2EDF49DD282C2D7D3B560DBC56692E778A476D204D52C2CBED5112F599",
      Type = "GuestDeck.RescueTruce",
      Name = "FilterTarget",
      Return = "System.Void",
      Token = 100665046, Parameters = new[] { "Game.Systems.AI.Combat.CombatUnit", "Game.Systems.AI.Combat.CombatUnit&" } };
    private static readonly Peer bind = new Peer {
      Owner = "GuestDeckLocal.ServiceLocalStock",
      Assembly = "GuestDeck.Local, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null",
      Mvid = "309db222-f0d8-48db-a36a-8600b998ab10",
      Hash = "944C8C2EDF49DD282C2D7D3B560DBC56692E778A476D204D52C2CBED5112F599",
      Type = "GuestDeck.ServiceLocalStock",
      Name = "BindOrder",
      Return = "System.Void",
      Token = 100665269, Parameters = new[] { "Game.Systems.Crafting.CraftingOrder" } };
    private static readonly Peer currentSpa = new Peer {
      Owner = "GuestDeckLocal.SpaAppearance",
      Assembly = "GuestDeck.Local, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null",
      Mvid = "309db222-f0d8-48db-a36a-8600b998ab10",
      Hash = "944C8C2EDF49DD282C2D7D3B560DBC56692E778A476D204D52C2CBED5112F599",
      Type = "GuestDeck.SpaAppearance",
      Name = "Position",
      Return = "System.Void",
      Token = 100665319, Parameters = new[] { "Game.Components.BeingLooksComp", "Game.Constants.Facing+Type", "System.Boolean" } };
    // Exact H&H 1.0.260 spa identity for the cap-only isolation test.
    private static readonly Peer spa260 = new Peer {
      Owner = currentSpa.Owner, Assembly = currentSpa.Assembly,
      Mvid = "53ff04e0-e9bd-4304-86e4-87accbb44c52", Hash = "D0818385877E7D6447C5747FF4EA6303E9D4F01C25B820A15F4CC3C7D764D7A5",
      Type = currentSpa.Type, Name = currentSpa.Name, Return = currentSpa.Return,
      Token = 0x0600081D, Parameters = currentSpa.Parameters, Before = currentSpa.Before };
    // Item 2: exact H&H 1.0.260 local-stock binding identity.
    private static readonly Peer bind260 = new Peer {
      Owner = bind.Owner, Assembly = bind.Assembly,
      Mvid = "53ff04e0-e9bd-4304-86e4-87accbb44c52", Hash = "D0818385877E7D6447C5747FF4EA6303E9D4F01C25B820A15F4CC3C7D764D7A5",
      Type = bind.Type, Name = bind.Name, Return = bind.Return,
      Token = 0x060007EB, Parameters = bind.Parameters, Before = bind.Before };
    // Item 3: exact H&H 1.0.260 bar-crafting identity.
    private static readonly Peer bar260 = new Peer {
      Owner = bar.Owner, Assembly = bar.Assembly,
      Mvid = "53ff04e0-e9bd-4304-86e4-87accbb44c52", Hash = "D0818385877E7D6447C5747FF4EA6303E9D4F01C25B820A15F4CC3C7D764D7A5",
      Type = bar.Type, Name = bar.Name, Return = bar.Return,
      Token = 0x06000468, Parameters = bar.Parameters, Before = bar.Before };
    // Item 4: exact H&H 1.0.260 guest-combat target protection identity.
    private static readonly Peer guestTarget260 = new Peer {
      Owner = guestTarget.Owner, Assembly = guestTarget.Assembly,
      Mvid = "53ff04e0-e9bd-4304-86e4-87accbb44c52", Hash = "D0818385877E7D6447C5747FF4EA6303E9D4F01C25B820A15F4CC3C7D764D7A5",
      Type = guestTarget.Type, Name = guestTarget.Name, Return = guestTarget.Return,
      Token = 0x06000277, Parameters = guestTarget.Parameters, Before = guestTarget.Before };
    // Item 5: exact H&H 1.0.260 rescue-target protection identity.
    private static readonly Peer guestFilter260 = new Peer {
      Owner = guestFilter.Owner, Assembly = guestFilter.Assembly,
      Mvid = "53ff04e0-e9bd-4304-86e4-87accbb44c52", Hash = "D0818385877E7D6447C5747FF4EA6303E9D4F01C25B820A15F4CC3C7D764D7A5",
      Type = guestFilter.Type, Name = guestFilter.Name, Return = guestFilter.Return,
      Token = 0x06000701, Parameters = guestFilter.Parameters, Before = guestFilter.Before };
    // Item 6: exact H&H 1.0.260 rescue combat-start protection identity.
    private static readonly Peer guestStart260 = new Peer {
      Owner = guestStart.Owner, Assembly = guestStart.Assembly,
      Mvid = "53ff04e0-e9bd-4304-86e4-87accbb44c52", Hash = "D0818385877E7D6447C5747FF4EA6303E9D4F01C25B820A15F4CC3C7D764D7A5",
      Type = guestStart.Type, Name = guestStart.Name, Return = guestStart.Return,
      Token = 0x060006FE, Parameters = guestStart.Parameters, Before = guestStart.Before };
    // Item 7: Take-only drink protection; habitat wiring is deferred to Item 8.
    private static readonly Peer drink260 = new Peer {
      Owner = "GuestDeckLocal.ActiveDrinkProtection",
      Assembly = "GuestDeck.Local, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null",
      Mvid = "53ff04e0-e9bd-4304-86e4-87accbb44c52", Hash = "D0818385877E7D6447C5747FF4EA6303E9D4F01C25B820A15F4CC3C7D764D7A5",
      Type = "GuestDeck.ActiveDrinkProtection", Name = "Transfer", Return = "System.Boolean", Token = 0x06000005,
      Parameters = new[] { "Game.Components.UnstoredMatComp", "Game.Data.Being", "System.Object", "System.Int32&" } };
    private static readonly MethodInfo materialTake = AccessTools.DeclaredMethod(typeof(Game.Components.UnstoredMatComp), "Take",
      new[] { typeof(Game.Constants.MatType), typeof(Game.Data.Being), typeof(int), typeof(object) });
    // No world, sprite or foreign instance references. A failed observation stays
    // failed for this concrete module. Only Prepare may read a file.
    private static readonly Dictionary<Module, string> hashes = new Dictionary<Module, string>();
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
      if (!Identity(method, et) && !Identity(method, tacc) && !Identity(method, spa) && !Identity(method, currentSpa) && !Identity(method, bar) && !Identity(method, bind) && !Identity(method, guestTarget) && !Identity(method, guestFilter) && !Identity(method, guestStart) && !Identity(method, spa260) && !Identity(method, bind260) && !Identity(method, bar260) && !Identity(method, guestTarget260) && !Identity(method, guestFilter260) && !Identity(method, guestStart260) && !Identity(method, drink260)) return;
      lock (gate)
      {
        if (hashes.ContainsKey(method.Module)) return;
        string hash = null;
        try
        {
          using (var input = File.OpenRead(method.Module.FullyQualifiedName))
          using (var sha = SHA256.Create()) hash = BitConverter.ToString(sha.ComputeHash(input)).Replace("-", "");
        }
        catch { }
        hashes.Add(method.Module, hash);
      }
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
            else if ((policy == Policy.CanCraft && (Match(patch, bar) || Match(patch, bar260))) || (policy == Policy.Craft && (Match(patch, bind) || Match(patch, bind260)))) { if (++introCount != 1) return false; }
            else return false;
            continue;
          }
          if (policy != Policy.Comparison) return false;
          if (Match(patch, et)) { if (++etCount != 1) return false; }
          else if (Match(patch, tacc)) { if (++taccCount != 1) return false; }
          else return false;
        }
        foreach (var patch in info.Postfixes)
        {
          if (introduction) return false;
          if (patch.owner == owner && patch.PatchMethod == own && Ordering(patch, new string[0]))
          { if (++ownCount != 1) return false; }
          else if (policy == Policy.Headwear && (Match(patch, spa) || Match(patch, currentSpa) || Match(patch, spa260))) { if (++spaCount != 1) return false; }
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
      materialTake != null && target == materialTake && Match(patch, drink260);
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
      if(target==RancorGuestPeer.TargetMethod) return Match(patch,guestTarget) || Match(patch,guestTarget260) || Match(patch,guestFilter) || Match(patch,guestFilter260);
      return target==RancorGuestPeer.StartMethod && (Match(patch,guestStart) || Match(patch,guestStart260));
    }
    internal static bool SafetyPrefixMembership(MethodBase target, Patches info)
    {
      if(info==null || (target!=RancorGuestPeer.TargetMethod && target!=RancorGuestPeer.StartMethod)) return true;
      int targets=0,filters=0,starts=0;
      foreach(var patch in info.Prefixes)
      {
        if(patch.owner=="jleas.stardeus.starwarsoverhaul.rancor") continue;
        if(!SafetyPrefix(target,patch)) return false;
        if(Match(patch,guestTarget) || Match(patch,guestTarget260)) { if(++targets>1) return false; }
        else if(Match(patch,guestFilter) || Match(patch,guestFilter260)) { if(++filters>1) return false; }
        else if(Match(patch,guestStart) || Match(patch,guestStart260)) { if(++starts>1) return false; }
        else return false;
      }
      return true;
    }
    private static bool Match(Patch patch, Peer peer)
    {
      if (patch.owner != peer.Owner || !Ordering(patch, peer.Before) || !Identity(patch.PatchMethod, peer)) return false;
      lock (gate) return hashes.TryGetValue(patch.PatchMethod.Module, out var hash) && hash == peer.Hash;
    }
    private static bool Identity(MethodInfo method, Peer peer)
    {
      if (method == null || !method.IsStatic || method.DeclaringType?.FullName != peer.Type || method.Name != peer.Name ||
          method.ReturnType.FullName != peer.Return || method.ContainsGenericParameters || method.MetadataToken != peer.Token ||
          method.Module.ModuleVersionId.ToString() != peer.Mvid || method.Module.Assembly.FullName != peer.Assembly) return false;
      return Parameters(method, peer.Parameters);
    }
    private static bool Parameters(MethodBase method, string[] expected)
    {
      var actual = method.GetParameters();
      if (actual.Length != expected.Length) return false;
      for (int i = 0; i < actual.Length; i++) if (actual[i].ParameterType.FullName != expected[i]) return false;
      return true;
    }
    private static bool Ordering(Patch patch, string[] before) => patch.priority == 400 && Same(patch.before, before) && Same(patch.after, new string[0]);
    private static bool Same(string[] actual, string[] expected)
    {
      if (actual == null || actual.Length != expected.Length) return false;
      for (int i = 0; i < actual.Length; i++) if (actual[i] != expected[i]) return false;
      return true;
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
        Parameters(method, new[] { "Game.Systems.Creatures.Species", "Game.Data.Factions.FactionDef" });
      if (policy == Policy.Comparison) return method.DeclaringType == typeof(Game.Systems.Items.InventoryItemSlot) && method.Name == "BetterItem" && method.ReturnType == typeof(Game.Systems.Items.ObjData) &&
        Parameters(method, new[] { "Game.Systems.Items.ObjData", "Game.Systems.Items.ObjData" });
      return method.DeclaringType == typeof(Game.Components.BeingLooksComp) && method.Name == "BuildSpriteSetFor" && method.ReturnType == typeof(void) &&
        Parameters(method, new[] { "Game.Constants.Facing+Type", "System.Boolean" });
    }
  }
}
