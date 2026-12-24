using Game.Utils;
using KL.Utils;
using System.Linq;
namespace Game.Systems.StarWarsOverhaul
{
  internal static class FactionSummary
  {
    static string Display(string s) => s == "Geonosian" ? ("species.Geonosian".TOrNull() ?? s) : s == "TwiLek" ? "Twi'lek" : s == "Pauan" ? "Pau'an" : s == "KelDor" ? "Kel Dor" : s;
    static readonly string[] Sets = {"Unaligned", "Imperial", "Gungan", "Sith Order", "Kaminoan", "Naboo", "Geonosian"};
    internal static string[] Lines(StartingProfile p) => new[] {
      "Crew and stasis",
      p.IsDefault ? "All races and factions" : p.DroidsOnly ? "Droids only, including dormant droids in place of organic sleepers" :
        string.Join(", ",p.Families.Select(Display)),
      "Hull and construction",
      p.IsDefault ? "All building sets" : string.Join(", ",Sets.Where((s,i)=>p.AllowsSection(i)).Select(s=>s=="Geonosian" ? SourceSections.HullLabel("Genosian") : s)),
      "Equipment",
      p.IsDefault ? "All equipment" : p.DroidsOnly ? "Weapons only" : "Shared and faction gear, plus gear for " + string.Join(", ",p.EquipmentFamilies.Select(Display)),
      "Pets", p.PetsAllowed ? "Allowed" : "No pets, including K-9"
    };
  }
}
