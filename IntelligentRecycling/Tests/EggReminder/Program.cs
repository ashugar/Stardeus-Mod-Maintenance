using Game.Components;
using Game.Data;
using Game.Systems.IntelligentRecycling;

IntelligentRecyclingSys.RunTests();

namespace Game.Systems.IntelligentRecycling {
    public sealed partial class IntelligentRecyclingSys {
        public bool RecycleAlienEggs = true;
        public bool Enabled = true;
        private GameState loadedState;
        private Panel panel = new();
        private bool scanRequested;
        private long nextScanTick;
        private List<uint> pendingObjectScanIds = new();
        private const long ScanIntervalTicks = 100;
        private const string DisplayName = "IR";
        private int revisions;
        private int scans;

        private void MarkApiRevision() => revisions++;
        private void RequestScan() => scans++;

        public static void RunTests() {
            int checks = 0;
            void Check(bool condition, string name) {
                checks++;
                if (!condition) {
                    throw new Exception(name);
                }
            }

            foreach (int value in new[] { 0, 1, 2, -1, 3 }) {
                var system = new IntelligentRecyclingSys();
                var data = new ComponentData();
                data.SetInt("AlienEggResearchReminder", value);
                system.LoadAlienEggReminder(data);
                var saved = new ComponentData();
                system.SaveAlienEggReminder(saved);
                int expectedValue = value == 1 || value == 2 ? value : 0;
                Check(saved.GetInt("AlienEggResearchReminder", -1) == expectedValue, "roundtrip");
#if STARDEUS_1_0_OR_NEWER
                Check(!system.IsAlienEggReminderBlocking && !system.IsAlienEggReminderAwaitingDecision,
                    "v1 never blocks");
                system.AttachAlienEggReminder(new());
                system.MarkAlienEggReminderDirty();
                system.TickAlienEggReminder(1000);
                system.KeepAlienEggDisposalAfterReminder();
                system.SaveAlienEggReminder(saved);
                Check(saved.GetInt("AlienEggResearchReminder", -1) == expectedValue,
                    "v1 no-op preserves decision");
#else
                Check(system.IsAlienEggReminderBlocking == (value != 2), "legacy initial hold");
                Check(system.IsAlienEggReminderAwaitingDecision == (value == 1), "legacy pending");
#endif
                system.ResetAlienEggReminder();
                system.SaveAlienEggReminder(saved);
                Check(saved.GetInt("AlienEggResearchReminder", -1) == 0, "reset for new world");
            }
#if !STARDEUS_1_0_OR_NEWER
            var legacySystem = new IntelligentRecyclingSys();
            var stateA = new GameState();
            legacySystem.loadedState = stateA;
            Game.A.S = stateA;
            GameState.Current = stateA;
            legacySystem.AttachAlienEggReminder(stateA);
            stateA.Research.Available.Add(new Def { IdH = 1, Researchable = new Researchable() });
            legacySystem.TickAlienEggReminder(0);
            Check(legacySystem.IsAlienEggReminderAwaitingDecision, "available research becomes pending");
            Check(legacySystem.IsAlienEggReminderBlocking, "pending blocks");

            var staleCallbacks = Game.Ready.Callbacks.ToArray();
            var stateB = new GameState();
            legacySystem.loadedState = stateB;
            Game.A.S = stateB;
            GameState.Current = stateB;
            legacySystem.AttachAlienEggReminder(stateB);
            foreach (var callback in staleCallbacks) {
                callback();
            }
            Check(Game.UI.WPopup.Created == 0, "stale queued popup refused");
            legacySystem.KeepAlienEggDisposalAfterReminder();
            Check(!legacySystem.IsAlienEggReminderAwaitingDecision && legacySystem.scans == 1,
                "current acknowledgment requests scan");

            legacySystem.ResetAlienEggReminder();
            legacySystem.loadedState = stateB;
            legacySystem.AttachAlienEggReminder(stateB);
            legacySystem.TickAlienEggReminder(0);
            Check(!legacySystem.IsAlienEggReminderBlocking, "no available research releases initial gate");
            stateB.Research.Available.Add(new Def { IdH = 2, Researchable = new Researchable() });
            legacySystem.OnAlienEggResearchChanged(null);
            legacySystem.TickAlienEggReminder(1);
            Check(legacySystem.IsAlienEggReminderAwaitingDecision, "research change invalidates gate");
            legacySystem.RecycleAlienEggs = false;
            legacySystem.MarkAlienEggReminderDirty();
            var result = new ComponentData();
            legacySystem.SaveAlienEggReminder(result);
            Check(result.GetInt("AlienEggResearchReminder", 0) == 2, "turning disposal off acknowledges");
#endif
            Console.WriteLine($"PASS {checks} production reminder checks; controlled Core models, no game execution.");
        }
    }

    public class Panel {
        public void Refresh() { }
        public void ShowSettings() { }
    }
}

namespace Game.Components {
    public class ComponentData {
        private Dictionary<string, int> values = new();
        public int GetInt(string key, int defaultValue) =>
            values.TryGetValue(key, out var value) ? value : defaultValue;
        public void SetInt(string key, int value) => values[key] = value;
    }
}

namespace Game.Data {
    public class GameState {
        public static GameState Current;
        public static bool IsCurrent(GameState state) => ReferenceEquals(state, Current);
        public Signals Sig = new();
        public Research Research = new();
        public int Difficulty;
    }

    public class Signals {
        public Signal ResearchChanged = new();
    }

    public class Signal {
        public void AddListener(Action<Def> listener) { }
        public void RemoveListener(Action<Def> listener) { }
    }

    public class Research {
        public List<Def> Available = new();
        public bool IsDiscovered(int id) => true;
    }

    public class Def {
        public Researchable Researchable;
        public bool IsInSeason = true;
        public int IdH;
    }

    public class Researchable {
        public object DatoidCosts = new();
        public IEnumerable<Cost> AdjustedDatoidCosts(int difficulty) => new[] { new Cost() };
    }

    public class Cost {
        public int StackSize = 1;
        public Def Type = new() { IdH = 7 };
    }
}

namespace Game {
    public static class A {
        public static GameState S;
    }

    public static class G {
        public static bool HasEnteredGame = true;
    }

    public static class Ready {
        public static bool Game = true;
        public static bool Gen = true;
        public static bool Input = true;
        public static bool Rendering = true;
        public static bool Save = true;
        public static List<Action> Callbacks = new();
        public static void WhenMainThread(object owner, string description, Action callback) =>
            Callbacks.Add(callback);
    }
}

namespace Game.CodeGen { }

namespace Game.Constants {
    public static class MatIdH {
        public const int DatoidAlien = 7;
    }

    public static class IconId {
        public const int CRecycling = 1;
    }
}

namespace Game.Systems.UIUX {
    public static class UIShowing {
        public static bool LoadingScreen;
        public static bool FullScreenWidget;
        public static bool PanelModal;
        public static bool Dialog;
        public static bool ScreenBlock;
        public static bool QuickChoice;
        public static bool TutorialPopup;
    }
}

namespace Game.UI {
    public class WPopupData {
        public Widget Widget;
        public WPopupData WithAction(string text, Action action) => this;
        public WPopupData WithAction2(string text, Action action) => this;
        public WPopupData WithValidateAction(Func<bool> validate) => this;
        public WPopupData WithValidateAction2(Func<bool> validate) => this;
        public void Spawn(bool modal) { }
        public void Despawn() { }
    }

    public class Widget {
        public WPopupData Data;
        public GameObject gameObject = new();
    }

    public class GameObject {
        public bool activeInHierarchy = true;
    }

    public static class WPopup {
        public static List<object> Spawned = new();
        public static int Created;
        public static WPopupData Create(bool dismissible, int icon, string title,
                string subtitle, string description) {
            Created++;
            return new();
        }
    }
}

namespace KL.Utils {
    public static class Coroutines {
        public static void OnNextFrame(Action callback) => Game.Ready.Callbacks.Add(callback);
    }
}
