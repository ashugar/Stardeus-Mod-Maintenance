#if STARDEUS_1_0_OR_NEWER
using Game;
using Game.Data;
using Game.Components;

namespace Game.Systems.IntelligentRecycling {
    public sealed partial class IntelligentRecyclingSys {
        // v1.0 removed Alien Datoids and their egg-based recipe. Preserve the
        // legacy saved decision without holding disposal for retired research.
        private const string AlienEggReminderKey = "AlienEggResearchReminder";
        private int alienEggReminderStatus;

        public bool IsAlienEggReminderAwaitingDecision => false;
        internal bool IsAlienEggReminderBlocking => false;

        private void AttachAlienEggReminder(GameState state) { }
        private void ResetAlienEggReminder() => alienEggReminderStatus = 0;

        private void LoadAlienEggReminder(ComponentData data) {
            int value = data.GetInt(AlienEggReminderKey, 0);
            alienEggReminderStatus = value == 1 || value == 2 ? value : 0;
        }

        private void SaveAlienEggReminder(ComponentData data) =>
            data.SetInt(AlienEggReminderKey, alienEggReminderStatus);

        private void MarkAlienEggReminderDirty() { }
        private void TickAlienEggReminder(long ticks) { }
        public void KeepAlienEggDisposalAfterReminder() { }
    }
}
#endif
