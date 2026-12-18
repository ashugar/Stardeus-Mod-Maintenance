using Game.Constants;

namespace ProstheticsAndroidsExpanded.Systems
{
    // Actual part IDs, never the recipient's species, tier number or generic mechanical flag.
    internal static class OrganDiseasePolicy
    {
        internal static float Exposure(string part) => part switch
        {
            "Stomach/DegeneracyReactor" or "Intestines/AfterBurner" => 0f,
            "Stomach/BionicsStomach" or "Intestines/BionicsIntestines" => 0.5f,
            _ => 1f
        };

        internal static Severity Wound(string part, Severity severity)
        {
            switch (part)
            {
                case "Stomach/DegeneracyReactor":
                case "Intestines/AfterBurner":
                case "Kidney/NanitesHive":
                case "Liver/MuonInjector":
                case "Heart/PowerNexus":
                case "Lung/EntropyExchanger":
                case "Brain/QuantumNexus":
                    return Severity.Irrelevant;
                case "Stomach/BionicsStomach":
                case "Intestines/BionicsIntestines":
                case "Kidney/BionicsKidney":
                case "Liver/BionicsLiver":
                case "Heart/BionicsHeart":
                case "Lung/BionicsLung":
                    // Fatal and Irreparable are the two labels for destruction.
                    if (severity >= Severity.Irreparable) return Severity.Critical;
                    return severity <= Severity.Mild ? Severity.Irrelevant : severity - 1;
                default:
                    return severity;
            }
        }
    }
}
