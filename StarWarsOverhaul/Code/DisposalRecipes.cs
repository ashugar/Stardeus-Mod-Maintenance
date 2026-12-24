using System;
using System.Collections.Generic;
using Game.Data;
using Game.Systems.Crafting;
using Game.Utils;

namespace Game.Systems.StarWarsOverhaul
{
  internal static class DisposalRecipes
  {
    // Exact IDs only. An actual product recipe, including a future one, always wins.
    private static readonly Dictionary<string,string> peers = Build();

    private static Dictionary<string,string> Build()
    {
      var map = new Dictionary<string,string>(StringComparer.Ordinal);
      string[] families = { "Bothan","Chiss","Ewok","Geonosian","Gungan","Jawa","Kaminoan","KelDor",
        "Kyuzo","Lasat","Pantoran","Pauan","Trandoshan","TwiLek","Umbaran","Wookiee","Zabrak" };
      string[] slots = { "Arm","Brain","Ear","Eye","Foot","Hand","Hip","Jaw","Leg","Shoulder" };
      foreach (var family in families)
      {
        foreach (var slot in slots)
        {
          var stem = "Obj/Parts/" + slot + "/" + slot;
          map.Add(stem + family, stem + "Human");
        }
        if (family!="Gungan" && family!="Jawa" && family!="Kaminoan")
          map.Add("Beings/" + family + "01", "Beings/Human01");
      }
      foreach (var variant in new[]{ "GunganOlive","GunganTan","JawaOffworld","JawaTatooine",
                                      "KaminoanBlueGrey","KaminoanPearl" })
        map.Add("Beings/" + variant + "01", "Beings/Human01");

      // Porg uses Dog anatomy. Tooka uses Cat anatomy. The wing and beak use their native slots.
      void Pet(string slot, string porg, string native)
      {
        var prefix = "Obj/Parts/" + slot + "/";
        map.Add(prefix + porg + "Porg", prefix + native + "Dog");
        map.Add(prefix + native + "TookaLothCat", prefix + native + "Cat");
      }
      Pet("Arm","Wing","LegFront");
      Pet("Brain","Brain","Brain");
      Pet("Ear","AuditoryOrgan","Ear");
      Pet("Eye","Eye","Eye");
      Pet("Foot","Foot","PawRear");
      Pet("Hand","Wingtip","PawFront");
      Pet("Hip","Hip","Hip");
      Pet("Jaw","Beak","Jaw");
      Pet("Leg","Leg","LegRear");
      Pet("Shoulder","WingJoint","Shoulder");
      Pet("Tail","TailFeathers","Tail");
      return map;
    }

    internal static List<Craftable> Find(Def def)
    {
      var direct = Craftable.FindForDef(def);
      if (direct?.Count > 0 || def?.Id == null || ProcessHookLifecycle.RestartRequired ||
          (def.ModId != "StarWarsOverhaul_3847884315" && def.ModId != "StarWarsOverhaul") ||
          !peers.TryGetValue(def.Id,out var id)) return direct;
      var peer = The.Defs.TryGet(id);
      if (peer == null || peer.Id != id || !peer.IsCoreMod) return direct;
      var found = Craftable.FindForDef(peer);
      return found?.Count > 0 ? found : direct;
    }
  }
}
