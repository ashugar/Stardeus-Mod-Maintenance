// Controlled contracts for production callback and descriptor tests.
// The framework model records calls and simulates outcomes, without installing hooks.
using System.Reflection;
using Game.Data;
using Game.Components;
namespace AutoUtilitiesModFramework {
    public enum FrameworkHookKind { Postfix }
    public enum ProcessHookStatus { Installed, Retained, RejectedBeforeMutation, DriftedRestartRequired, FailedRestartRequiredCleanupUnconfirmed }
    public sealed class ProcessHookPatch {
        public readonly MethodBase Original;
        public readonly MethodInfo PatchMethod;
        public readonly FrameworkHookKind Kind;
        public ProcessHookPatch(MethodBase original, MethodInfo patch, FrameworkHookKind kind) {
            Original = original ?? throw new ArgumentNullException(nameof(original));
            PatchMethod = patch ?? throw new ArgumentNullException(nameof(patch));
            Kind = kind;
        }
    }
    public sealed class ProcessHookGroup {
        public readonly string ConsumerId, GroupId, HarmonyOwnerId;
        public readonly ProcessHookPatch[] Patches;
        public ProcessHookGroup(string consumerId, string groupId, string owner, IEnumerable<ProcessHookPatch> patches) {
            ConsumerId = consumerId; GroupId = groupId; HarmonyOwnerId = owner; Patches = patches.ToArray();
        }
    }
    public sealed class ProcessHookResult {
        public ProcessHookStatus Status;
        public string Message = "controlled result";
        public bool Success => Status is ProcessHookStatus.Installed or ProcessHookStatus.Retained;
    }
    public static class AutoUtilitiesApi {
        public static ProcessHookGroup LastGroup;
        public static ProcessHookStatus Status;
        public static int Calls;
        public static ProcessHookResult EnsureProcessHooks(ProcessHookGroup group) {
            LastGroup = group; Calls++;
            return new ProcessHookResult { Status = Status };
        }
    }
}
namespace HarmonyLib {
    public enum MethodType { Setter }
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
    public sealed class HarmonyPatch : Attribute {
        public HarmonyPatch() {}
        public HarmonyPatch(Type type, string name) {}
        public HarmonyPatch(Type type, string name, Type[] args) {}
        public HarmonyPatch(Type type, string name, MethodType kind) {}
    }
    public sealed class HarmonyPostfix : Attribute {}
    public static class AccessTools {
        public static FieldInfo Field(Type type, string name) => type.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
    }
}
namespace UnityEngine { public struct Vector2 {} }
namespace Game { public sealed class GameState {} }
namespace Game.Data {
    public class Entity { public Game.GameState S; public bool SetCarrier(Being c) => true; }
    public class Obj : Entity { public ObjData Data; }
    public class Being : Entity {}
    public class ObjData { public uint Id; }
    public class Def {}
    public class Objs {
        public Obj Create(UnityEngine.Vector2 point, ObjData data, bool flag) => null;
        public Obj Create(UnityEngine.Vector2 point, Def def, bool flag) => null;
    }
}
namespace Game.Components {
    public interface ICopyableComp {}
    public class Comp { public Game.GameState S; }
    public class DisposerComp : Comp, ICopyableComp {
        public float PartQualityThreshold { get; set; }
        public int SlotDesignation = 1;
        public bool CopyConfigTo(ICopyableComp target) => true;
    }
    public class StorageCapsuleComp : Comp { public void Open(Being being) {} }
    public class QuestPackageComp : Comp { public void Open(Being being) {} }
    public class HullpiercerComp : Comp { public void Open() {} }
    public class StasisPodComp : Comp { public void Open() {} }
    public class BreachCapsuleComp : Comp { private void StartRaid() {} }
    public class ShuttleComp : Comp { public bool IsLost; public void Hide(bool permanent) {} }
}
namespace Game.CodeGen {
    public static class SlotDesignationH { public const int Disposer_Organic = 1; }
}
namespace Game.Constants {}
namespace Game.Utils {
    public static class Units { public static string Percentage(float value) => value.ToString(); }
}
namespace Game.Systems.Items {}
namespace KL.Utils {
    public sealed class Lifetime {}
    public static class D {
        public static int Warnings, Errors;
        public static void Warn(string message) { Warnings++; }
        public static void LogEx(Exception ex, string message) { Errors++; }
    }
}
namespace Game.Systems.UIUX {
    public class BaseEntityTab { public KL.Utils.Lifetime lifetime = new(); }
    public class DisposerTab : BaseEntityTab {
        public DisposerComp disposer;
        public bool LoadContent(Game.UI.WGroup group) => true;
    }
    public static class IconId { public const int CCog = 1; }
    public static class UIUtils { public static void AddTip(KL.Utils.Lifetime lifetime, object widget, string text) {} }
}
namespace Game.UI {
    public class WGroup {}
    public class WContentBlock { public object Container = new(); }
    public class ItemView {
        public void Load(int icon, string text, string value) {}
        public void SetText2(string text) {}
    }
    public class SliderView {
        public Action<float> Changed;
        public void Load(float value, Action<float> changed) { Changed = changed; }
    }
    public class WSliderWithIconText2 { public ItemView Item = new(); public SliderView Slider = new(); }
    public static class UISpawn {
        public static WSliderWithIconText2 Last;
        public static WContentBlock Block(KL.Utils.Lifetime lifetime, WGroup group, int index) => new();
        public static T Widget<T>(KL.Utils.Lifetime lifetime, string id, object container, int index) where T : new() {
            T value = new();
            Last = value as WSliderWithIconText2;
            return value;
        }
    }
}
namespace Game.Systems.IntelligentRecycling {
    public sealed partial class IntelligentRecyclingSys {
        private const string ConsumerId = "IntelligentRecycling";
        private const string HarmonyId = "jleas.stardeus.intelligentrecycling.events";
        private static IntelligentRecyclingSys activeInstance;
        public Game.GameState S;
        private Game.GameState loadedState;
        public readonly HashSet<uint> RequestedIds = new();
        public int Scans, ThresholdChanges;
        private void RequestScan() { Scans++; }
        private void RequestObjectScan(Obj obj) { RequestedIds.Add(obj.Data.Id); }
        private void OnProcessorThresholdChanged(DisposerComp disposer) { ThresholdChanges++; }
        public void Bind(Game.GameState state, bool ready = true) {
            S = state; loadedState = state; eventHooksReady = ready; activeInstance = this;
        }
        public bool VerifyHooks() => EnsureEventHooks();
        public void DisarmForTest() { eventHooksReady = false; }
        public void RemoveSystemStateForTest() { S = null; }
        public void RemoveLoadedStateForTest() { loadedState = null; }
    }
}
