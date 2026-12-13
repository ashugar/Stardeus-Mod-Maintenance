using System;
using HarmonyLib;

static partial class NanoAdvisoryProgram
{
    static void ProcessLifetimeChecks()
    {
        var first = new World(); first.Relay(10); first.Build(); Enable(first);
        int patchCalls = Harmony.PatchCalls, unpatchCalls = Harmony.UnpatchCalls;
        var c = Game.Systems.QuantumStorage.Relays.NanobotCandidateQueries.EnterCandidate(first.State, false);
        var d = Game.Systems.QuantumStorage.Relays.NanobotCandidateQueries.EnterDecision(first.Inventory);
        Must(Game.Systems.QuantumStorage.Relays.NanobotCandidateQueries.IsAdvisory(first.Inventory), "first world arms before teardown");
        Game.Systems.QuantumStorage.Relays.NanobotCandidateQueries.Unload(first.State);
        Must(Harmony.Active.Count == 2 && !Game.Systems.QuantumStorage.Relays.NanobotCandidateQueries.IsAdvisory(first.Inventory),
            "last world unload retains passive hooks and invalidates outstanding advisory frames");
        Game.Systems.QuantumStorage.Relays.NanobotCandidateQueries.ExitDecision(d);
        Game.Systems.QuantumStorage.Relays.NanobotCandidateQueries.ExitCandidate(c);
        first.State.Current = false;
        var current = first;
        for (int i = 0; i < 10; i++)
        {
            var next = new World(); var storage = next.Relay(10); next.Build();
            var reservation = new Game.Components.Reservation { Type = "steel", Amount = 1 };
            storage.Storage.Reservations.Add(reservation);
            var stock = storage.Storage.Contents;
            current.State.Current = false;
            Game.Systems.QuantumStorage.Relays.NanobotCandidateQueries.WorldLoaded(next.State);
            using (var selected = new Selection(next))
            {
                Must(Game.Systems.QuantumStorage.Relays.NanobotCandidateQueries.IsAdvisory(next.Inventory), "next loaded world arms through retained hooks");
                Game.Systems.QuantumStorage.Relays.NanobotCandidateQueries.Unload(current.State);
                Must(Game.Systems.QuantumStorage.Relays.NanobotCandidateQueries.IsAdvisory(next.Inventory), "late old-world unload cannot disarm the new world's open selection");
                Must(next.Enough(9) && !next.Enough(10), "new world's native reservation remains effective after old-world unload");
                Must(ReferenceEquals(stock, storage.Storage.Contents) && ReferenceEquals(reservation, storage.Storage.Reservations[0]),
                    "physical stock and native reservation identity are unchanged");
            }
            current = next;
        }
        Must(Harmony.PatchCalls == patchCalls && Harmony.UnpatchCalls == unpatchCalls && Harmony.Active.Count == 2,
            "ten world transitions do not call Harmony patch or unpatch after successful installation");

        var target = AccessTools.DeclaredMethod(typeof(Game.Systems.Nanobots.NanobotHaulingController), "TryFindCandidate");
        var foreign = new Harmony("fixture.late-owner");
        foreign.Patch(target, prefix: new HarmonyMethod(typeof(NanoAdvisoryProgram), nameof(ForeignPrefix)));
        Game.Systems.QuantumStorage.Relays.NanobotCandidateQueries.WorldLoaded(current.State);
        using (var blocked = new Selection(current))
            Must(!Game.Systems.QuantumStorage.Relays.NanobotCandidateQueries.IsAdvisory(current.Inventory), "new foreign hook is refused at the next load compatibility census");
        Must(Harmony.GetPatchInfo(target).Prefixes.Count == 2 && Harmony.Active.Count == 2,
            "compatibility refusal preserves both passive Quantum hooks and the foreign owner's hook");
        foreign.UnpatchAll("fixture.late-owner");
        Game.Systems.QuantumStorage.Relays.NanobotCandidateQueries.WorldLoaded(current.State);
        using (var restored = new Selection(current))
            Must(Game.Systems.QuantumStorage.Relays.NanobotCandidateQueries.IsAdvisory(current.Inventory), "restored reviewed hook census may re-arm without reinstalling Quantum hooks");
        Game.Systems.QuantumStorage.Relays.NanobotCandidateQueries.Unload(current.State);
        Must(Harmony.Active.Count == 2, "final teardown leaves installed hooks passive");
    }
}
