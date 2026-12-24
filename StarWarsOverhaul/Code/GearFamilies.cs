using System;
using System.Collections.Generic;
namespace Game.Systems.StarWarsOverhaul
{
  // Authored associations, independent of the shared Human sprite folder and the wearer's species.
  internal static class GearFamilies
  {
    internal static readonly Dictionary<string,string> ByDefinition=Build();
    static Dictionary<string,string> Build()
    {
      var map=new Dictionary<string,string>(StringComparer.Ordinal);
      void Add(string family,params string[] names)
      {
        foreach(var name in names) map.Add("Obj/Equipment/StarWarsOverhaul/"+name,family);
      }
      Add("Ewok","EwokHunterHood","LograyHeaddress","EwokHuntingBow","EwokHuntingSpear","EwokStoneKnife");
      Add("Geonosian","GeonosianSonicBlaster");
      Add("Gungan","BossNassRobe","GunganBattleCap","GunganSoldierTunic","GunganBattleStaff","GunganEnergyShield");
      Add("Jawa","OffworldJawaCowl","OffworldJawaRobe","TatooineJawaCowl","TatooineJawaRobe");
      Add("Kaminoan","LamaSuFormalRobe","NalaSeClinicalGarment","TaunWeAdministrativeGown");
      Add("KelDor","KelDorGogglesBreathMask");
      Add("Kyuzo","EmboHat","EmboOutfit","EmboShield");
      Add("Lasat","LasanHonorGuardBattleWear","AB75BoRifle","AB75BoStaff");
      Add("Pantoran","RiyoChuchiCeremonialHeadpiece","RiyoChuchiSenatorialRobes");
      Add("Pauan","TionMedonAdministratorRobe");
      Add("Trandoshan","BosskFlightSuit","BosskHuntingRifle");
      Add("TwiLek","FreeRylothVest","HeraPilotCoveralls");
      Add("Umbaran","UmbaranHelmet","UmbaranPressureSuit","UmbaranBlasterRifle");
      Add("Wookiee","ChewbaccaBandolier","KrrsantanGladiatorArmor","TarffulWarriorHarness","WookieeBowcaster");
      Add("Zabrak","NightbrotherWarriorWraps","MaulDarkTunic","MaulDoubleLightsaber");
      map.Add("Obj/Equipment/Hats/JesterHat","TwiLek");
      map.Add("Obj/Equipment/Weapons/IonDisruptor01","Jawa");
      return map;
    }

    // Only exact equipment IDs are classified. A mapped race must ALSO be eligible.
    static readonly Dictionary<string,string[]> Allegiance = BuildAllegiance();
    static Dictionary<string,string[]> BuildAllegiance()
    {
      var map=new Dictionary<string,string[]>(StringComparer.Ordinal);
      void Assign(string[] factions,params string[] ids)
      {
        foreach(var id in ids) map.Add("Obj/Equipment/"+id,factions);
      }
      Assign(new[]{"GalacticRepublic"},
        "StarWarsOverhaul/ARCTrooperArmor",
        "StarWarsOverhaul/ARCTrooperHelmet",
        "StarWarsOverhaul/AirborneArmor",
        "StarWarsOverhaul/AirborneHelmet",
        "StarWarsOverhaul/CloneARFArmor",
        "StarWarsOverhaul/CloneARFHelmet",
        "StarWarsOverhaul/CloneBARCArmor",
        "StarWarsOverhaul/CloneBARCHelmet",
        "StarWarsOverhaul/CloneCommandoArmor",
        "StarWarsOverhaul/CloneCommandoHelmet",
        "StarWarsOverhaul/CloneForce99CrosshairArmor",
        "StarWarsOverhaul/CloneForce99CrosshairHelmet",
        "StarWarsOverhaul/CloneForce99EchoArmor",
        "StarWarsOverhaul/CloneForce99EchoHelmet",
        "StarWarsOverhaul/CloneForce99HunterArmor",
        "StarWarsOverhaul/CloneForce99HunterHelmet",
        "StarWarsOverhaul/CloneForce99TechArmor",
        "StarWarsOverhaul/CloneForce99TechHelmet",
        "StarWarsOverhaul/CloneForce99WreckerArmor",
        "StarWarsOverhaul/CloneForce99WreckerHelmet",
        "StarWarsOverhaul/ColdAssaultArmor",
        "StarWarsOverhaul/ColdAssaultHelmet",
        "StarWarsOverhaul/DC17BlasterPistol",
        "StarWarsOverhaul/DC17mCommandoBlaster",
        "StarWarsOverhaul/GalacticMarineArmor",
        "StarWarsOverhaul/GalacticMarineHelmet",
        "StarWarsOverhaul/HighRepublicFieldRobes",
        "StarWarsOverhaul/HighRepublicLightsaberBlue",
        "StarWarsOverhaul/HighRepublicLightsaberGreen",
        "StarWarsOverhaul/HighRepublicLightsaberPurple",
        "StarWarsOverhaul/HighRepublicLightsaberRed",
        "StarWarsOverhaul/HighRepublicLightsaberWhite",
        "StarWarsOverhaul/HighRepublicLightsaberYellow",
        "StarWarsOverhaul/HighRepublicTempleRobes",
        "StarWarsOverhaul/PhaseICloneArmor",
        "StarWarsOverhaul/PhaseICloneHelmet",
        "StarWarsOverhaul/PilotEarlyHelmet",
        "StarWarsOverhaul/PilotGraySuit",
        "StarWarsOverhaul/PilotLateHelmet",
        "StarWarsOverhaul/PilotPhaseIISuit",
        "StarWarsOverhaul/PilotPhaseISuit",
        "StarWarsOverhaul/RepublicCloneCarbine",
        "StarWarsOverhaul/RepublicCloneLongBlaster",
        "StarWarsOverhaul/RepublicNavalUniform",
        "StarWarsOverhaul/RepublicOfficerCap",
        "StarWarsOverhaul/SWTORRepublicTrooperArmor",
        "StarWarsOverhaul/SWTORRepublicTrooperHelmet",
        "StarWarsOverhaul/ScubaHelmet",
        "StarWarsOverhaul/ScubaSuit",
        "StarWarsOverhaul/SenateGuardHelmet",
        "StarWarsOverhaul/SenateGuardRobes",
        "Weapons/SniperRifle01");
      Assign(new[]{"GalacticRepublic","HuttCartel"},
        "Clothing/SpaceSuit02",
        "Hats/SpaceHelmet02",
        "StarWarsOverhaul/JangoBlasterPistol");
      Assign(new[]{"HuttCartel"},
        "Hats/JesterHat",
        "StarWarsOverhaul/BlackSunNoble",
        "StarWarsOverhaul/BoushhDisguise",
        "StarWarsOverhaul/BoushhHelmet",
        "StarWarsOverhaul/CrimsonDawnFormal",
        "StarWarsOverhaul/DeathWatchArmor",
        "StarWarsOverhaul/DeathWatchHelmet",
        "StarWarsOverhaul/GreedoBlasterPistol",
        "StarWarsOverhaul/GreedoHunterVest",
        "StarWarsOverhaul/KrrsantanGladiatorArmor",
        "StarWarsOverhaul/PykeSentinelMask",
        "StarWarsOverhaul/PykeSentinelOutfit");
      Assign(new[]{"HuttCartel","SalvagersGuild"},
        "Clothing/PowerArmor01",
        "Hats/Hat01",
        "Hats/PowerHelmet01",
        "StarWarsOverhaul/AmbanRifle",
        "StarWarsOverhaul/ArmorerArmor",
        "StarWarsOverhaul/ArmorerGravityHammer",
        "StarWarsOverhaul/ArmorerHelmet",
        "StarWarsOverhaul/BeskarSpear",
        "StarWarsOverhaul/BobaClassicArmor",
        "StarWarsOverhaul/BobaClassicHelmet",
        "StarWarsOverhaul/BobaFettCarbine",
        "StarWarsOverhaul/BobaRestoredArmor",
        "StarWarsOverhaul/BobaRestoredHelmet",
        "StarWarsOverhaul/BosskFlightSuit",
        "StarWarsOverhaul/BosskHuntingRifle",
        "StarWarsOverhaul/CadBaneBlaster",
        "StarWarsOverhaul/CadBaneLongcoat",
        "StarWarsOverhaul/DengarArmor",
        "StarWarsOverhaul/DengarHeadwrap",
        "StarWarsOverhaul/DinBeskarArmor",
        "StarWarsOverhaul/DinBeskarHelmet",
        "StarWarsOverhaul/DinBlasterPistol",
        "StarWarsOverhaul/DinEarlyArmor",
        "StarWarsOverhaul/EmboHat",
        "StarWarsOverhaul/EmboOutfit",
        "StarWarsOverhaul/EmboShield",
        "StarWarsOverhaul/FennecShandHelmet",
        "StarWarsOverhaul/FennecShandOutfit",
        "StarWarsOverhaul/FennecShandRifle",
        "StarWarsOverhaul/HeavyMandalorianBlaster",
        "StarWarsOverhaul/ZuckussRespirator",
        "StarWarsOverhaul/ZuckussRobe");
      Assign(new[]{"ImperialRemnant"},
        "Clothing/AssaultArmor01",
        "Clothing/CombatSuit01",
        "Clothing/Uniform01",
        "Hats/AssaultHelmet01",
        "Hats/BaseballCap01",
        "Hats/CombatHelmet01",
        "StarWarsOverhaul/ATDPDriverHelmet",
        "StarWarsOverhaul/ATDPDriverSuit",
        "StarWarsOverhaul/AplekMask",
        "StarWarsOverhaul/AplekSuit",
        "StarWarsOverhaul/AplekVibroaxe",
        "StarWarsOverhaul/ArtilleryStormtrooperArmor",
        "StarWarsOverhaul/ArtilleryStormtrooperHelmet",
        "StarWarsOverhaul/DLT19Blaster",
        "StarWarsOverhaul/DeathStarGunnerCoveralls",
        "StarWarsOverhaul/DeathStarGunnerHeadgear",
        "StarWarsOverhaul/DookuCapeTunic",
        "StarWarsOverhaul/DookuCurvedLightsaberRed",
        "StarWarsOverhaul/DriverHelmet",
        "StarWarsOverhaul/DriverSuit",
        "StarWarsOverhaul/E11DBlaster",
        "StarWarsOverhaul/EC17Blaster",
        "StarWarsOverhaul/ElitePraetorianGuardArmor",
        "StarWarsOverhaul/ElitePraetorianGuardHelmetAngular",
        "StarWarsOverhaul/ElitePraetorianGuardHelmetBroad",
        "StarWarsOverhaul/ElitePraetorianGuardHelmetFlared",
        "StarWarsOverhaul/ElitePraetorianGuardStaff",
        "StarWarsOverhaul/FirstOrderBL155LaserAx",
        "StarWarsOverhaul/FirstOrderCrewCoveralls",
        "StarWarsOverhaul/FirstOrderExecutionerArmor",
        "StarWarsOverhaul/FirstOrderExecutionerHelmet",
        "StarWarsOverhaul/FirstOrderF11DServiceBlaster",
        "StarWarsOverhaul/FirstOrderFlametrooperArmor",
        "StarWarsOverhaul/FirstOrderFlametrooperHelmet",
        "StarWarsOverhaul/FirstOrderJetTrooperArmor",
        "StarWarsOverhaul/FirstOrderJetTrooperHelmet",
        "StarWarsOverhaul/FirstOrderOfficerBlackCap",
        "StarWarsOverhaul/FirstOrderOfficerBlackCoat",
        "StarWarsOverhaul/FirstOrderOfficerBlackTunic",
        "StarWarsOverhaul/FirstOrderOfficerGrayCap",
        "StarWarsOverhaul/FirstOrderOfficerGrayCoat",
        "StarWarsOverhaul/FirstOrderOfficerGrayTunic",
        "StarWarsOverhaul/FirstOrderPhasmaArmor",
        "StarWarsOverhaul/FirstOrderPhasmaHelmet",
        "StarWarsOverhaul/FirstOrderSE44CBlasterPistol",
        "StarWarsOverhaul/FirstOrderSnowtrooperArmor",
        "StarWarsOverhaul/FirstOrderSnowtrooperHelmet",
        "StarWarsOverhaul/FirstOrderSpecialForcesTIEPilotHelmet",
        "StarWarsOverhaul/FirstOrderSpecialForcesTIEPilotSuit",
        "StarWarsOverhaul/FirstOrderStormtrooperArmor",
        "StarWarsOverhaul/FirstOrderStormtrooperArmorPauldronBlack",
        "StarWarsOverhaul/FirstOrderStormtrooperArmorPauldronOrange",
        "StarWarsOverhaul/FirstOrderStormtrooperArmorPauldronWhite",
        "StarWarsOverhaul/FirstOrderStormtrooperHelmet",
        "StarWarsOverhaul/FirstOrderTIEPilotHelmet",
        "StarWarsOverhaul/FirstOrderTIEPilotSuit",
        "StarWarsOverhaul/GrandInquisitorArmor",
        "StarWarsOverhaul/ImperialGroundCrewCoveralls",
        "StarWarsOverhaul/ImperialGroundCrewHeadgear",
        "StarWarsOverhaul/ImperialNavyHeadgear",
        "StarWarsOverhaul/ImperialNavyUniform",
        "StarWarsOverhaul/InfernoArmor",
        "StarWarsOverhaul/InfernoHelmet",
        "StarWarsOverhaul/InquisitorRingLightsaber",
        "StarWarsOverhaul/JumptrooperArmor",
        "StarWarsOverhaul/JumptrooperHelmet",
        "StarWarsOverhaul/KurukSniperRifle",
        "StarWarsOverhaul/KyloRenCrossguardLightsaber",
        "StarWarsOverhaul/KyloRenMask",
        "StarWarsOverhaul/KyloRenRepairedMask",
        "StarWarsOverhaul/KyloRenRobes",
        "StarWarsOverhaul/MaulDarkTunic",
        "StarWarsOverhaul/MaulDoubleLightsaber",
        "StarWarsOverhaul/MaulSuperCommandoArmor",
        "StarWarsOverhaul/MaulSuperCommandoHelmet",
        "StarWarsOverhaul/MudtrooperArmor",
        "StarWarsOverhaul/MudtrooperHelmet",
        "StarWarsOverhaul/NightTrooperArmor",
        "StarWarsOverhaul/NightTrooperHelmet",
        "StarWarsOverhaul/NightsisterCurvedBlade",
        "StarWarsOverhaul/NightsisterEnergyBow",
        "StarWarsOverhaul/NightsisterRobes",
        "StarWarsOverhaul/OfficerBlackCap",
        "StarWarsOverhaul/OfficerBlackUniform",
        "StarWarsOverhaul/OfficerOliveCap",
        "StarWarsOverhaul/OfficerOliveUniform",
        "StarWarsOverhaul/OfficerWhiteCap",
        "StarWarsOverhaul/OfficerWhiteUniform",
        "StarWarsOverhaul/PhasmaBaton",
        "StarWarsOverhaul/PhasmaChromiumBlasterRifle",
        "StarWarsOverhaul/PurgeTrooperArmor",
        "StarWarsOverhaul/PurgeTrooperHelmet",
        "StarWarsOverhaul/RangeTrooperArmor",
        "StarWarsOverhaul/RangeTrooperHelmet",
        "StarWarsOverhaul/RevaArmor",
        "StarWarsOverhaul/RevanArmoredRobes",
        "StarWarsOverhaul/RevanMask",
        "StarWarsOverhaul/RoyalGuardForcePike",
        "StarWarsOverhaul/RoyalGuardRobe",
        "StarWarsOverhaul/STW48BlasterRifle",
        "StarWarsOverhaul/SWTORImperialIntelligenceCap",
        "StarWarsOverhaul/SWTORImperialIntelligenceUniform",
        "StarWarsOverhaul/SWTORSithWarriorHeavyArmor",
        "StarWarsOverhaul/SWTORSithWarriorHelmet",
        "StarWarsOverhaul/SandtrooperArmor",
        "StarWarsOverhaul/SandtrooperHelmet",
        "StarWarsOverhaul/ScoutTrooperArmor",
        "StarWarsOverhaul/ScoutTrooperHelmet",
        "StarWarsOverhaul/SecondSisterArmor",
        "StarWarsOverhaul/SecondSisterHelmet",
        "StarWarsOverhaul/ShoretrooperArmor",
        "StarWarsOverhaul/ShoretrooperHelmet",
        "StarWarsOverhaul/SidiousDarkRobes",
        "StarWarsOverhaul/SithClothHood",
        "StarWarsOverhaul/SithJetTrooperArmor",
        "StarWarsOverhaul/SithJetTrooperHelmet",
        "StarWarsOverhaul/SithTrooperArmor",
        "StarWarsOverhaul/SithTrooperHelmet",
        "StarWarsOverhaul/SnowtrooperArmor",
        "StarWarsOverhaul/SnowtrooperHelmet",
        "StarWarsOverhaul/T7IonDisruptor",
        "StarWarsOverhaul/TalzinHeaddress",
        "StarWarsOverhaul/TankCommanderArmor",
        "StarWarsOverhaul/TankCommanderHelmet",
        "StarWarsOverhaul/TankPilotArmor",
        "StarWarsOverhaul/TankPilotHelmet",
        "StarWarsOverhaul/TrudgenMask",
        "StarWarsOverhaul/TrudgenSuit",
        "StarWarsOverhaul/TrudgenVibrocleaver",
        "StarWarsOverhaul/VaderInspiredArmor",
        "StarWarsOverhaul/VaderInspiredHelmet",
        "Weapons/RiotShield01",
        "Weapons/SMG01",
        "Weapons/StunBaton01");
      Assign(new[]{"RebelAlliance"},
        "Clothing/Tracksuit01",
        "Clothing/Tracksuit02",
        "Clothing/Uniform02",
        "StarWarsOverhaul/AB75BoRifle",
        "StarWarsOverhaul/AB75BoStaff",
        "StarWarsOverhaul/AWingPilotHelmet",
        "StarWarsOverhaul/AWingPilotSuit",
        "StarWarsOverhaul/AckbarCommandUniform",
        "StarWarsOverhaul/AmidalaThroneGown",
        "StarWarsOverhaul/AmidalaThroneHeaddress",
        "StarWarsOverhaul/BWingPilotHelmet",
        "StarWarsOverhaul/BWingPilotSuit",
        "StarWarsOverhaul/BoKatanArmor",
        "StarWarsOverhaul/BoKatanBlasterPistol",
        "StarWarsOverhaul/BoKatanHelmet",
        "StarWarsOverhaul/BoKeevilPilotSuit",
        "StarWarsOverhaul/ChewbaccaBandolier",
        "StarWarsOverhaul/ClanWrenArmor",
        "StarWarsOverhaul/ClanWrenHelmet",
        "StarWarsOverhaul/CloudRiderElectroripper",
        "StarWarsOverhaul/DH17BlasterPistol",
        "StarWarsOverhaul/Darksaber",
        "StarWarsOverhaul/E17dSniperRifle",
        "StarWarsOverhaul/EL16BlasterRifle",
        "StarWarsOverhaul/EndorFatigues",
        "StarWarsOverhaul/EndorHeadgear",
        "StarWarsOverhaul/EnfysNestArmor",
        "StarWarsOverhaul/EnfysNestHelmet",
        "StarWarsOverhaul/FleetOfficerUniform",
        "StarWarsOverhaul/FleetTrooperHeadgear",
        "StarWarsOverhaul/FreeRylothVest",
        "StarWarsOverhaul/Glie44Blaster",
        "StarWarsOverhaul/HeraPilotCoveralls",
        "StarWarsOverhaul/HothHeadgear",
        "StarWarsOverhaul/HothParka",
        "StarWarsOverhaul/LasanHonorGuardBattleWear",
        "StarWarsOverhaul/LukeBlackJediOutfit",
        "StarWarsOverhaul/LukeInspiredLightsaberBlue",
        "StarWarsOverhaul/LukeInspiredLightsaberGreen",
        "StarWarsOverhaul/LukeInspiredLightsaberPurple",
        "StarWarsOverhaul/LukeInspiredLightsaberRed",
        "StarWarsOverhaul/LukeInspiredLightsaberWhite",
        "StarWarsOverhaul/LukeInspiredLightsaberYellow",
        "StarWarsOverhaul/MonCalamariGuardUniform",
        "StarWarsOverhaul/NabooHandmaidenGown",
        "StarWarsOverhaul/NabooHandmaidenHood",
        "StarWarsOverhaul/NabooPalaceHelmet",
        "StarWarsOverhaul/NabooPalaceUniform",
        "StarWarsOverhaul/NabooPilotHelmet",
        "StarWarsOverhaul/NabooPilotSuit",
        "StarWarsOverhaul/NabooSecurityCap",
        "StarWarsOverhaul/NabooSecurityPistol",
        "StarWarsOverhaul/NabooSecurityRifle",
        "StarWarsOverhaul/NabooSecurityUniform",
        "StarWarsOverhaul/NewRepublicPilotHelmet",
        "StarWarsOverhaul/NewRepublicPilotSuit",
        "StarWarsOverhaul/NienNunbFlightOutfit",
        "StarWarsOverhaul/OrangePilotHelmet",
        "StarWarsOverhaul/OrangePilotSuit",
        "StarWarsOverhaul/PathfinderFieldOutfit",
        "StarWarsOverhaul/ResistanceCommandUniform",
        "StarWarsOverhaul/ResistanceElectroShockProd",
        "StarWarsOverhaul/ResistanceFieldJacket",
        "StarWarsOverhaul/ResistanceGroundTrooperOutfit",
        "StarWarsOverhaul/ResistancePilotHelmet",
        "StarWarsOverhaul/ResistancePilotPressureSuit",
        "StarWarsOverhaul/ResistanceTrooperHeadgear",
        "StarWarsOverhaul/SabineArmor",
        "StarWarsOverhaul/SabineBlasterPistol",
        "StarWarsOverhaul/SabineHelmet",
        "StarWarsOverhaul/TarffulWarriorHarness",
        "Weapons/EnergyRifle01");
      Assign(new[]{"RebelAlliance","GalacticRepublic"},
        "Clothing/Uniform03",
        "StarWarsOverhaul/AhsokaCloneWarsFieldOutfit",
        "StarWarsOverhaul/AhsokaInspiredLightsaberBlue",
        "StarWarsOverhaul/AhsokaInspiredLightsaberGreen",
        "StarWarsOverhaul/AhsokaInspiredLightsaberPurple",
        "StarWarsOverhaul/AhsokaInspiredLightsaberRed",
        "StarWarsOverhaul/AhsokaInspiredLightsaberWhite",
        "StarWarsOverhaul/AhsokaInspiredLightsaberYellow",
        "StarWarsOverhaul/AhsokaTravelingRobes",
        "StarWarsOverhaul/JediOuterRobeBrown",
        "StarWarsOverhaul/JediOuterRobeDark",
        "StarWarsOverhaul/JediOuterRobeTan",
        "StarWarsOverhaul/JediTempleGuardLightsaberPike",
        "StarWarsOverhaul/JediTempleGuardMaskHood",
        "StarWarsOverhaul/JediTempleGuardRobes",
        "StarWarsOverhaul/MaceInspiredLightsaberBlue",
        "StarWarsOverhaul/MaceInspiredLightsaberGreen",
        "StarWarsOverhaul/MaceInspiredLightsaberPurple",
        "StarWarsOverhaul/MaceInspiredLightsaberRed",
        "StarWarsOverhaul/MaceInspiredLightsaberWhite",
        "StarWarsOverhaul/MaceInspiredLightsaberYellow",
        "StarWarsOverhaul/ObiWanInspiredLightsaberBlue",
        "StarWarsOverhaul/ObiWanInspiredLightsaberGreen",
        "StarWarsOverhaul/ObiWanInspiredLightsaberPurple",
        "StarWarsOverhaul/ObiWanInspiredLightsaberRed",
        "StarWarsOverhaul/ObiWanInspiredLightsaberWhite",
        "StarWarsOverhaul/ObiWanInspiredLightsaberYellow",
        "StarWarsOverhaul/QuiGonInspiredLightsaberBlue",
        "StarWarsOverhaul/QuiGonInspiredLightsaberGreen",
        "StarWarsOverhaul/QuiGonInspiredLightsaberPurple",
        "StarWarsOverhaul/QuiGonInspiredLightsaberRed",
        "StarWarsOverhaul/QuiGonInspiredLightsaberWhite",
        "StarWarsOverhaul/QuiGonInspiredLightsaberYellow",
        "StarWarsOverhaul/ShaakTiPatternedJediRobes",
        "StarWarsOverhaul/YodaInspiredLightsaberBlue",
        "StarWarsOverhaul/YodaInspiredLightsaberGreen",
        "StarWarsOverhaul/YodaInspiredLightsaberPurple",
        "StarWarsOverhaul/YodaInspiredLightsaberRed",
        "StarWarsOverhaul/YodaInspiredLightsaberWhite",
        "StarWarsOverhaul/YodaInspiredLightsaberYellow");
      Assign(new[]{"SalvagersGuild"},
        "Clothing/ClownCostume01",
        "StarWarsOverhaul/GaderffiiStick",
        "StarWarsOverhaul/TuskenBlackWarriorRobe",
        "StarWarsOverhaul/TuskenDesertRobe",
        "StarWarsOverhaul/TuskenLongRifle",
        "StarWarsOverhaul/TuskenWrappedMask");
      Assign(new[]{"SeparatistDroidArmy","TradeFederation"},
        "StarWarsOverhaul/B1SeparatistBlasterRifle");
      Assign(new[]{"TradeFederation"},
        "StarWarsOverhaul/NossorRiChieftainRobe",
        "StarWarsOverhaul/NuteGunrayHeaddress",
        "StarWarsOverhaul/NuteGunrayRobe");
      return map;
    }

    // Bypass the primary-family test only for these approved item/profile pairs.
    static readonly Dictionary<string,string> FamilyExceptions = new Dictionary<string,string>(StringComparer.Ordinal)
    {
      {"Obj/Equipment/StarWarsOverhaul/EwokHunterHood","RebelAlliance"},
      {"Obj/Equipment/StarWarsOverhaul/EwokHuntingBow","RebelAlliance"},
      {"Obj/Equipment/StarWarsOverhaul/EwokHuntingSpear","RebelAlliance"},
      {"Obj/Equipment/StarWarsOverhaul/EwokStoneKnife","RebelAlliance"},
      {"Obj/Equipment/StarWarsOverhaul/LograyHeaddress","RebelAlliance"},
      {"Obj/Equipment/StarWarsOverhaul/TionMedonAdministratorRobe","ImperialRemnant"},
      {"Obj/Equipment/StarWarsOverhaul/UmbaranBlasterRifle","ImperialRemnant"},
      {"Obj/Equipment/StarWarsOverhaul/UmbaranHelmet","ImperialRemnant"},
      {"Obj/Equipment/StarWarsOverhaul/UmbaranPressureSuit","ImperialRemnant"},
      {"Obj/Equipment/StarWarsOverhaul/MaulDarkTunic","ImperialRemnant"},
      {"Obj/Equipment/StarWarsOverhaul/MaulDoubleLightsaber","ImperialRemnant"},
      {"Obj/Equipment/StarWarsOverhaul/KrrsantanGladiatorArmor","HuttCartel"}
    };

    // Approved only for empty Core/SWO research categories. Regression checks
    // flag redundant grants as the catalog grows. Never infer by label or prefix.
    internal static readonly Dictionary<string,string[]> Fallbacks = BuildFallbacks();
    static Dictionary<string,string[]> BuildFallbacks()
    {
      const string trade="TradeFederation", rebel="RebelAlliance", guild="SalvagersGuild",
        republic="GalacticRepublic", cartel="HuttCartel";
      var map=new Dictionary<string,string[]>(StringComparer.Ordinal);
      void Grant(string[] profiles,params string[] items)
      {
        foreach(var item in items) map.Add("Obj/Equipment/"+item,profiles);
      }
      Grant(new[]{trade},"StarWarsOverhaul/ImperialGroundCrewCoveralls","StarWarsOverhaul/ImperialGroundCrewHeadgear");
      Grant(new[]{trade},"StarWarsOverhaul/JumptrooperArmor","StarWarsOverhaul/JumptrooperHelmet");
      Grant(new[]{trade},"Clothing/CombatSuit01","Hats/CombatHelmet01");
      Grant(new[]{trade,rebel,guild},"Clothing/AssaultArmor01","Hats/AssaultHelmet01");
      Grant(new[]{trade,rebel,republic},"StarWarsOverhaul/RangeTrooperArmor","StarWarsOverhaul/RangeTrooperHelmet");
      Grant(new[]{rebel},"Weapons/SMG01");
      Grant(new[]{trade,rebel,guild},"Weapons/RiotShield01");
      Grant(new[]{trade},"Weapons/StunBaton01","StarWarsOverhaul/KurukSniperRifle");
      Grant(new[]{trade,rebel,republic,cartel},"StarWarsOverhaul/T7IonDisruptor");
      return map;
    }

    internal static bool Allows(StartingProfile profile,string id,string slot)
    {
      if(AllowsWithoutFallback(profile,id,slot)) return true;
      return !profile.DroidsOnly && !ByDefinition.ContainsKey(id)
        && Fallbacks.TryGetValue(id,out var profiles) && Array.IndexOf(profiles,profile.Id)>=0;
    }

    internal static bool AllowsWithoutFallback(StartingProfile profile,string id,string slot)
    {
      if(profile==null || profile.IsDefault || id==null || string.IsNullOrEmpty(slot)) return true;
      if(profile.DroidsOnly) return slot=="Weapon";
      if(Allegiance.TryGetValue(id,out var factions) && Array.IndexOf(factions,profile.Id)<0)
        return false;
      if(FamilyExceptions.TryGetValue(id,out var owner) && owner==profile.Id) return true;
      ByDefinition.TryGetValue(id,out var family);
      return profile.AllowsEquipment(slot=="Weapon",family);
    }
  }
}
