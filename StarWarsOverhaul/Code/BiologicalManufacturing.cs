using System;
using System.Collections.Generic;

namespace Game.Systems.StarWarsOverhaul
{
  // Exact humanoid clone and species-specific product IDs only. A null family denotes a biological pet.
  // Leave use, recovery, trade and native research progress independent.
  internal static class BiologicalManufacturing
  {
    static readonly Dictionary<string,string> products = Build();
    internal static bool Applies(string id) => id != null && products.ContainsKey(id);

    internal static bool Allows(StartingProfile profile, string id)
    {
      if (profile == null || profile.IsDefault || id == null || !products.TryGetValue(id, out var family))
        return true;
      return family == null ? profile.PetsAllowed : !profile.DroidsOnly && profile.FamilyShare(family) > 0;
    }

    static Dictionary<string,string> Build()
    {
      var parts = new Dictionary<string,string>(StringComparer.Ordinal);
      var slots = new[] { "Arm", "Ear", "Eye", "Foot", "Hand", "Hip", "Jaw", "Leg", "Shoulder" };
      // Core Human products and SWO variants share the same population rule.
      // Generic organs, foreign definitions and research nodes stay outside it.
      parts.Add("Beings/Human01", "Human");
      foreach (var slot in slots)
        parts.Add("Obj/Parts/" + slot + "/" + slot + "Human", "Human");
      foreach (var family in new[] { "Bothan", "Chiss", "Ewok", "Geonosian", "Gungan", "Jawa", "Kaminoan", "KelDor", "Kyuzo", "Lasat", "Pantoran", "Pauan", "Trandoshan", "TwiLek", "Umbaran", "Wookiee", "Zabrak" })
      {
        if (family != "Gungan" && family != "Jawa" && family != "Kaminoan")
          parts.Add("Beings/" + family + "01", family);
        foreach (var slot in slots)
          parts.Add("Obj/Parts/" + slot + "/" + slot + family, family);
      }
      parts.Add("Beings/GunganOlive01", "Gungan");
      parts.Add("Beings/GunganTan01", "Gungan");
      parts.Add("Beings/JawaOffworld01", "Jawa");
      parts.Add("Beings/JawaTatooine01", "Jawa");
      parts.Add("Beings/KaminoanBlueGrey01", "Kaminoan");
      parts.Add("Beings/KaminoanPearl01", "Kaminoan");
      parts.Add("Obj/Parts/Arm/ArmKowakianMonkeyLizard", null);
      parts.Add("Obj/Parts/Arm/ArmRancor", null);
      parts.Add("Obj/Parts/Arm/ForearmTauntaun", null);
      parts.Add("Obj/Parts/Arm/LegFrontBantha", null);
      parts.Add("Obj/Parts/Arm/LegFrontCharhound", null);
      parts.Add("Obj/Parts/Arm/LegFrontEopie", null);
      parts.Add("Obj/Parts/Arm/LegFrontFalumpaset", null);
      parts.Add("Obj/Parts/Arm/LegFrontMassiff", null);
      parts.Add("Obj/Parts/Arm/LegFrontNexu", null);
      parts.Add("Obj/Parts/Arm/LegFrontPufferPig", null);
      parts.Add("Obj/Parts/Arm/LegFrontTookaLothCat", null);
      parts.Add("Obj/Parts/Arm/LegFrontVaractyl", null);
      parts.Add("Obj/Parts/Arm/LegFrontVulptex", null);
      parts.Add("Obj/Parts/Arm/WingConvor", null);
      parts.Add("Obj/Parts/Arm/WingPorg", null);
      parts.Add("Obj/Parts/Brain/BrainBantha", null);
      parts.Add("Obj/Parts/Brain/BrainBlurrg", null);
      parts.Add("Obj/Parts/Brain/BrainCharhound", null);
      parts.Add("Obj/Parts/Brain/BrainConvor", null);
      parts.Add("Obj/Parts/Brain/BrainEopie", null);
      parts.Add("Obj/Parts/Brain/BrainFalumpaset", null);
      parts.Add("Obj/Parts/Brain/BrainKaadu", null);
      parts.Add("Obj/Parts/Brain/BrainKowakianMonkeyLizard", null);
      parts.Add("Obj/Parts/Brain/BrainMassiff", null);
      parts.Add("Obj/Parts/Brain/BrainNexu", null);
      parts.Add("Obj/Parts/Brain/BrainPorg", null);
      parts.Add("Obj/Parts/Brain/BrainPufferPig", null);
      parts.Add("Obj/Parts/Brain/BrainRancor", null);
      parts.Add("Obj/Parts/Brain/BrainTauntaun", null);
      parts.Add("Obj/Parts/Brain/BrainTookaLothCat", null);
      parts.Add("Obj/Parts/Brain/BrainVaractyl", null);
      parts.Add("Obj/Parts/Brain/BrainVoorpak", null);
      parts.Add("Obj/Parts/Brain/BrainVulptex", null);
      parts.Add("Obj/Parts/Ear/AuditoryOrganPorg", null);
      parts.Add("Obj/Parts/Ear/EarBantha", null);
      parts.Add("Obj/Parts/Ear/EarBlurrg", null);
      parts.Add("Obj/Parts/Ear/EarCharhound", null);
      parts.Add("Obj/Parts/Ear/EarConvor", null);
      parts.Add("Obj/Parts/Ear/EarEopie", null);
      parts.Add("Obj/Parts/Ear/EarFalumpaset", null);
      parts.Add("Obj/Parts/Ear/EarKaadu", null);
      parts.Add("Obj/Parts/Ear/EarKowakianMonkeyLizard", null);
      parts.Add("Obj/Parts/Ear/EarMassiff", null);
      parts.Add("Obj/Parts/Ear/EarNexu", null);
      parts.Add("Obj/Parts/Ear/EarPufferPig", null);
      parts.Add("Obj/Parts/Ear/EarRancor", null);
      parts.Add("Obj/Parts/Ear/EarTauntaun", null);
      parts.Add("Obj/Parts/Ear/EarTookaLothCat", null);
      parts.Add("Obj/Parts/Ear/EarVaractyl", null);
      parts.Add("Obj/Parts/Ear/EarVoorpak", null);
      parts.Add("Obj/Parts/Ear/EarVulptex", null);
      parts.Add("Obj/Parts/Eye/EyeBantha", null);
      parts.Add("Obj/Parts/Eye/EyeBlurrg", null);
      parts.Add("Obj/Parts/Eye/EyeCharhound", null);
      parts.Add("Obj/Parts/Eye/EyeConvor", null);
      parts.Add("Obj/Parts/Eye/EyeEopie", null);
      parts.Add("Obj/Parts/Eye/EyeFalumpaset", null);
      parts.Add("Obj/Parts/Eye/EyeKaadu", null);
      parts.Add("Obj/Parts/Eye/EyeKowakianMonkeyLizard", null);
      parts.Add("Obj/Parts/Eye/EyeMassiff", null);
      parts.Add("Obj/Parts/Eye/EyeNexu", null);
      parts.Add("Obj/Parts/Eye/EyePorg", null);
      parts.Add("Obj/Parts/Eye/EyePufferPig", null);
      parts.Add("Obj/Parts/Eye/EyeRancor", null);
      parts.Add("Obj/Parts/Eye/EyeTauntaun", null);
      parts.Add("Obj/Parts/Eye/EyeTookaLothCat", null);
      parts.Add("Obj/Parts/Eye/EyeVaractyl", null);
      parts.Add("Obj/Parts/Eye/EyeVoorpak", null);
      parts.Add("Obj/Parts/Eye/EyeVulptex", null);
      parts.Add("Obj/Parts/Foot/FootConvor", null);
      parts.Add("Obj/Parts/Foot/FootKowakianMonkeyLizard", null);
      parts.Add("Obj/Parts/Foot/FootPorg", null);
      parts.Add("Obj/Parts/Foot/FootRancor", null);
      parts.Add("Obj/Parts/Foot/FootTauntaun", null);
      parts.Add("Obj/Parts/Foot/PawRearCharhound", null);
      parts.Add("Obj/Parts/Foot/PawRearKaadu", null);
      parts.Add("Obj/Parts/Foot/PawRearMassiff", null);
      parts.Add("Obj/Parts/Foot/PawRearNexu", null);
      parts.Add("Obj/Parts/Foot/PawRearTookaLothCat", null);
      parts.Add("Obj/Parts/Foot/PawRearVaractyl", null);
      parts.Add("Obj/Parts/Foot/PawRearVulptex", null);
      parts.Add("Obj/Parts/Foot/TrotterRearBantha", null);
      parts.Add("Obj/Parts/Foot/TrotterRearBlurrg", null);
      parts.Add("Obj/Parts/Foot/TrotterRearEopie", null);
      parts.Add("Obj/Parts/Foot/TrotterRearFalumpaset", null);
      parts.Add("Obj/Parts/Foot/TrotterRearPufferPig", null);
      parts.Add("Obj/Parts/Hand/HandKowakianMonkeyLizard", null);
      parts.Add("Obj/Parts/Hand/HandRancor", null);
      parts.Add("Obj/Parts/Hand/HandTauntaun", null);
      parts.Add("Obj/Parts/Hand/PawFrontCharhound", null);
      parts.Add("Obj/Parts/Hand/PawFrontMassiff", null);
      parts.Add("Obj/Parts/Hand/PawFrontNexu", null);
      parts.Add("Obj/Parts/Hand/PawFrontTookaLothCat", null);
      parts.Add("Obj/Parts/Hand/PawFrontVaractyl", null);
      parts.Add("Obj/Parts/Hand/PawFrontVulptex", null);
      parts.Add("Obj/Parts/Hand/TrotterFrontBantha", null);
      parts.Add("Obj/Parts/Hand/TrotterFrontEopie", null);
      parts.Add("Obj/Parts/Hand/TrotterFrontFalumpaset", null);
      parts.Add("Obj/Parts/Hand/TrotterFrontPufferPig", null);
      parts.Add("Obj/Parts/Hand/WingtipPorg", null);
      parts.Add("Obj/Parts/Hip/HipBantha", null);
      parts.Add("Obj/Parts/Hip/HipBlurrg", null);
      parts.Add("Obj/Parts/Hip/HipCharhound", null);
      parts.Add("Obj/Parts/Hip/HipConvor", null);
      parts.Add("Obj/Parts/Hip/HipEopie", null);
      parts.Add("Obj/Parts/Hip/HipFalumpaset", null);
      parts.Add("Obj/Parts/Hip/HipKaadu", null);
      parts.Add("Obj/Parts/Hip/HipKowakianMonkeyLizard", null);
      parts.Add("Obj/Parts/Hip/HipMassiff", null);
      parts.Add("Obj/Parts/Hip/HipNexu", null);
      parts.Add("Obj/Parts/Hip/HipPorg", null);
      parts.Add("Obj/Parts/Hip/HipPufferPig", null);
      parts.Add("Obj/Parts/Hip/HipRancor", null);
      parts.Add("Obj/Parts/Hip/HipTauntaun", null);
      parts.Add("Obj/Parts/Hip/HipTookaLothCat", null);
      parts.Add("Obj/Parts/Hip/HipVaractyl", null);
      parts.Add("Obj/Parts/Hip/HipVulptex", null);
      parts.Add("Obj/Parts/Jaw/BeakConvor", null);
      parts.Add("Obj/Parts/Jaw/BeakPorg", null);
      parts.Add("Obj/Parts/Jaw/JawBantha", null);
      parts.Add("Obj/Parts/Jaw/JawBlurrg", null);
      parts.Add("Obj/Parts/Jaw/JawCharhound", null);
      parts.Add("Obj/Parts/Jaw/JawEopie", null);
      parts.Add("Obj/Parts/Jaw/JawFalumpaset", null);
      parts.Add("Obj/Parts/Jaw/JawKaadu", null);
      parts.Add("Obj/Parts/Jaw/JawKowakianMonkeyLizard", null);
      parts.Add("Obj/Parts/Jaw/JawMassiff", null);
      parts.Add("Obj/Parts/Jaw/JawNexu", null);
      parts.Add("Obj/Parts/Jaw/JawPufferPig", null);
      parts.Add("Obj/Parts/Jaw/JawRancor", null);
      parts.Add("Obj/Parts/Jaw/JawTauntaun", null);
      parts.Add("Obj/Parts/Jaw/JawTookaLothCat", null);
      parts.Add("Obj/Parts/Jaw/JawVaractyl", null);
      parts.Add("Obj/Parts/Jaw/JawVoorpak", null);
      parts.Add("Obj/Parts/Jaw/JawVulptex", null);
      parts.Add("Obj/Parts/Leg/HindlegTauntaun", null);
      parts.Add("Obj/Parts/Leg/LegConvor", null);
      parts.Add("Obj/Parts/Leg/LegKowakianMonkeyLizard", null);
      parts.Add("Obj/Parts/Leg/LegPorg", null);
      parts.Add("Obj/Parts/Leg/LegRancor", null);
      parts.Add("Obj/Parts/Leg/LegRearBantha", null);
      parts.Add("Obj/Parts/Leg/LegRearBlurrg", null);
      parts.Add("Obj/Parts/Leg/LegRearCharhound", null);
      parts.Add("Obj/Parts/Leg/LegRearEopie", null);
      parts.Add("Obj/Parts/Leg/LegRearFalumpaset", null);
      parts.Add("Obj/Parts/Leg/LegRearKaadu", null);
      parts.Add("Obj/Parts/Leg/LegRearMassiff", null);
      parts.Add("Obj/Parts/Leg/LegRearNexu", null);
      parts.Add("Obj/Parts/Leg/LegRearPufferPig", null);
      parts.Add("Obj/Parts/Leg/LegRearTookaLothCat", null);
      parts.Add("Obj/Parts/Leg/LegRearVaractyl", null);
      parts.Add("Obj/Parts/Leg/LegRearVulptex", null);
      parts.Add("Obj/Parts/Leg/LegVoorpak", null);
      parts.Add("Obj/Parts/Shoulder/ShoulderBantha", null);
      parts.Add("Obj/Parts/Shoulder/ShoulderCharhound", null);
      parts.Add("Obj/Parts/Shoulder/ShoulderConvor", null);
      parts.Add("Obj/Parts/Shoulder/ShoulderEopie", null);
      parts.Add("Obj/Parts/Shoulder/ShoulderFalumpaset", null);
      parts.Add("Obj/Parts/Shoulder/ShoulderKowakianMonkeyLizard", null);
      parts.Add("Obj/Parts/Shoulder/ShoulderMassiff", null);
      parts.Add("Obj/Parts/Shoulder/ShoulderNexu", null);
      parts.Add("Obj/Parts/Shoulder/ShoulderPufferPig", null);
      parts.Add("Obj/Parts/Shoulder/ShoulderRancor", null);
      parts.Add("Obj/Parts/Shoulder/ShoulderTauntaun", null);
      parts.Add("Obj/Parts/Shoulder/ShoulderTookaLothCat", null);
      parts.Add("Obj/Parts/Shoulder/ShoulderVaractyl", null);
      parts.Add("Obj/Parts/Shoulder/ShoulderVulptex", null);
      parts.Add("Obj/Parts/Shoulder/WingJointPorg", null);
      parts.Add("Obj/Parts/Tail/TailBantha", null);
      parts.Add("Obj/Parts/Tail/TailBlurrg", null);
      parts.Add("Obj/Parts/Tail/TailCharhound", null);
      parts.Add("Obj/Parts/Tail/TailConvor", null);
      parts.Add("Obj/Parts/Tail/TailEopie", null);
      parts.Add("Obj/Parts/Tail/TailFalumpaset", null);
      parts.Add("Obj/Parts/Tail/TailFeathersPorg", null);
      parts.Add("Obj/Parts/Tail/TailKowakianMonkeyLizard", null);
      parts.Add("Obj/Parts/Tail/TailMassiff", null);
      parts.Add("Obj/Parts/Tail/TailNexu", null);
      parts.Add("Obj/Parts/Tail/TailPufferPig", null);
      parts.Add("Obj/Parts/Tail/TailRancor", null);
      parts.Add("Obj/Parts/Tail/TailTauntaun", null);
      parts.Add("Obj/Parts/Tail/TailTookaLothCat", null);
      parts.Add("Obj/Parts/Tail/TailVaractyl", null);
      parts.Add("Obj/Parts/Tail/TailVulptex", null);
      return parts;
    }
  }
}
