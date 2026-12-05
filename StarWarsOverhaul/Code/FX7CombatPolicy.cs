namespace Game.Systems.StarWarsOverhaul
{
  // Medical programming follows the native mind species, including a detached mind.
  // This policy never writes job flags, priorities or training progress.
  internal static class FX7CombatPolicy
  {
    internal const string SpeciesId = "MedicalAssistantFX7";

    internal static bool IsRestricted(string mindSpeciesId, string jobId) =>
      mindSpeciesId == SpeciesId && (jobId == "Melee" || jobId == "Shooting");

    internal static bool Incapable(bool native, string mindSpeciesId, string jobId) =>
      native || IsRestricted(mindSpeciesId, jobId);
  }
}
