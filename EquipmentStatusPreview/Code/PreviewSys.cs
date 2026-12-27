using System.Text;
using Game.Constants;
using Game.Systems.Creatures;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using Game.CodeGen;
using Game.Data;
using Game.Systems.Items;
using Game.Systems.UIUX;
using Game.UI;
using Game.Utils;
using HarmonyLib;
using KL.Utils;
using UnityEngine;

namespace Game.Systems.EquipmentStatusPreview {
    public sealed partial class PreviewSys : GameSystem {
        const string Key = "EquipmentStatusPreviewSys";
        const string Owner = "jleas.stardeus.equipmentstatuspreview";
        public override string Id => Key;
        public override bool SkipInSandbox => false;
        Harmony patches;
        static bool warned;

        [SelfInit]
        static void Register() => GameSystems.Register(Key, () => new PreviewSys());

        protected override void OnInitialize() {
            try {
                var targets = Targets();
                patches = new Harmony(Owner);
                foreach (var target in targets)
                    patches.Patch(target, transpiler: new HarmonyMethod(typeof(PreviewSys), nameof(Insert)));
                D.Warn("Equipment Status Preview 1.0.0 initialized.");
            } catch (Exception e) {
                Unload();
                D.Warn("Equipment Status Preview disabled: " + e.Message);
            }
        }

        public override void Unload() {
            ComparisonPanel.Close();
            if (patches == null) return;
            try { patches.UnpatchAll(Owner); patches = null; }
            catch (Exception e) { D.Warn("Equipment Status Preview cleanup failed: " + e.Message); }
        }

        static void Require(bool ok, string reason) {
            if (!ok) throw new InvalidOperationException(reason);
        }

        // Follow the delegate constructed in the picker, independent of compiler numbering.
        internal static MethodInfo[] Targets() {
            var main = AccessTools.DeclaredMethod(typeof(BeingEquipmentSubTab), "SpawnItemOption",
                new[] { typeof(Lifetime), typeof(RectTransform), typeof(ObjData),
                    typeof(Dictionary<Color,List<ObjData>>), typeof(List<ObjData>), typeof(int) });
            Require(main != null && !main.IsStatic && main.ReturnType == typeof(void), "picker signature changed");
            var il = PatchProcessor.GetOriginalInstructions(main);
            var callbacks = il.Where(i => i.opcode == OpCodes.Ldftn).Select(i => (MethodInfo)i.operand)
                .Where(m => !m.IsStatic && m.DeclaringType.DeclaringType == main.DeclaringType &&
                    m.ReturnType == typeof(bool) && m.GetParameters().Select(p => p.ParameterType)
                    .SequenceEqual(new[]{typeof(Lifetime),typeof(RectTransform),typeof(bool),typeof(bool)})).ToArray();
            Require(callbacks.Length == 1, "expected one color toggle");
            var toggle = callbacks[0];
            var parent = Captures(toggle);
            Require(il.Count(x => x.StoresField(parent)) == 1, "color closure changed");
            foreach (var pair in new[]{("l", typeof(Lifetime), 1), ("item", typeof(ObjData), 3)}) {
                var field = AccessTools.DeclaredField(parent.FieldType, pair.Item1);
                Require(field != null && field.FieldType == pair.Item2 && !field.IsStatic &&
                    il.Where((x,i) => i > 0 && x.StoresField(field) && il[i-1].IsLdarg(pair.Item3)).Count() == 1,
                    "unexpected capture of " + pair.Item1);
            }
            var owner = typeof(BeingEquipmentSubTab);
            var equipped = AccessTools.DeclaredMethod(owner,"ToggleContent",
                new[]{typeof(Lifetime),typeof(RectTransform),typeof(bool),typeof(bool)});
            var choice = AccessTools.DeclaredMethod(owner,"ShowEquipQualityChoice",new[]{typeof(List<ObjData>)});
            Require(equipped != null && !equipped.IsStatic && equipped.ReturnType == typeof(bool)
                && choice != null && !choice.IsStatic && choice.ReturnType == typeof(void),"equipment methods changed");
            var origin = PatchProcessor.GetOriginalInstructions(equipped)
                .Where(x => x.opcode == OpCodes.Ldftn).Select(x => (MethodInfo)x.operand)
                .Single(m => m.DeclaringType.DeclaringType == owner && !m.IsStatic &&
                    m.ReturnType == typeof(string) && m.GetParameters().Length == 0 &&
                    PatchProcessor.GetOriginalInstructions(m).Count(x => x.Calls(Origin)) == 1);
            var option = AccessTools.DeclaredMethod(typeof(QuickChoiceWidget),"AddButtonOption",
                new[]{typeof(int),typeof(string),typeof(object)});
            Require(option != null && !option.IsStatic && option.ReturnType == typeof(WBase),"choice widget changed");
            return new[]{main,toggle,choice,origin,equipped,option};
        }

        static FieldInfo Captures(MethodBase toggle) =>
            toggle.DeclaringType.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                .Single(f => f.FieldType.DeclaringType == typeof(BeingEquipmentSubTab) &&
                    AccessTools.DeclaredField(f.FieldType, "item") != null);

        static MethodInfo Origin => ((Func<ObjData,BeingData,string>)ItemOwnership.OriginLabel).Method;

        internal static IEnumerable<CodeInstruction> Insert(IEnumerable<CodeInstruction> instructions,
                MethodBase original, ILGenerator generator) {
            var code = instructions.ToList();
            if (original.DeclaringType == typeof(QuickChoiceWidget)) {
                Func<Lifetime,WBase,string,Tooltip> add = UIUtils.AddTip;
                var binding = code.Single(x => x.Calls(add.Method));
                binding.operand = AccessTools.DeclaredMethod(typeof(PreviewSys),nameof(BindChoice));
                return code;
            }
            if (((MethodInfo)original).ReturnType == typeof(string) || original.Name == "ShowEquipQualityChoice") {
                var call = code.Single(x => x.Calls(Origin));
                call.operand = AccessTools.DeclaredMethod(typeof(PreviewSys),original.Name == "ShowEquipQualityChoice" ? nameof(Choice) : nameof(Individual));
                return code;
            }

            bool direct = original.Name == "SpawnItemOption";
            bool equipped = original.Name == "ToggleContent";
            Action<Lifetime,GameObject,WBase,Def,bool,float,bool,bool> codex = UIUtils.AddCodexTooltip;
            Require(code.Count(x => x.Calls(codex.Method)) == (direct || equipped ? 1 : 0),
                "unexpected Codex bindings in " + original.Name);
            // The per-definition hover competes with the quality-aware tooltip.
            // Consume only its arguments, leaving the original widget and click handlers intact.
            if (direct || equipped) {
                var call = code.Single(x => x.Calls(codex.Method));
                call.operand = AccessTools.DeclaredMethod(typeof(PreviewSys),nameof(SkipDefinition));
            }
            if (equipped) {
                Require(code.Count(x => x.operand is MethodInfo m && m.DeclaringType == typeof(UIUtils)
                    && m.Name == "AddTipFunc") == 2, "equipped hover changed");
                return code;
            }

            Func<Lifetime,string,RectTransform,int,WButtonIconText2> button = UISpawn.Widget<WButtonIconText2>;
            Func<Lifetime,string,RectTransform,int,WContentListButton> header = UISpawn.Widget<WContentListButton>;
            var range = AccessTools.DeclaredMethod(typeof(BeingEquipmentSubTab),"QualityRangeLabel",new[]{typeof(List<ObjData>)});
            Require(range != null && range.IsStatic && range.ReturnType == typeof(string) &&
                code.Count(x => x.Calls(button.Method)) == (direct ? 2 : 1) &&
                code.Count(x => x.Calls(header.Method)) == (direct ? 1 : 0) &&
                code.Count(x => x.Calls(range)) == (direct ? 3 : 1), "equipment rows changed");
            var row = generator.DeclareLocal(typeof(WBase));
            var getBeing = AccessTools.PropertyGetter(typeof(BaseBeingSubTab),"being");
            Require(getBeing != null && getBeing.ReturnType == typeof(BeingData) &&
                code.Count(x => x.Calls(getBeing)) == (direct ? 3 : 1),"picker wearer changed");
            var wearer = generator.DeclareLocal(typeof(BeingData));
            bool hasWearer = false;
            var result = new List<CodeInstruction>();
            bool pending = false;
            foreach (var op in code) {
                if (op.Calls(range)) {
                    // The exact list Core is about to format is already on the stack.
                    Require(pending && hasWearer && op.labels.Count == 0, "unpaired equipment range");
                    result.Add(new CodeInstruction(OpCodes.Dup));
                    result.Add(new CodeInstruction(OpCodes.Ldloc,row));
                    if (direct) result.Add(new CodeInstruction(OpCodes.Ldarg_1));
                    else {
                        var parent = Captures(original);
                        result.Add(new CodeInstruction(OpCodes.Ldarg_0));
                        result.Add(new CodeInstruction(OpCodes.Ldfld,parent));
                        result.Add(new CodeInstruction(OpCodes.Ldfld,AccessTools.DeclaredField(parent.FieldType,"l")));
                    }
                    result.Add(new CodeInstruction(OpCodes.Ldloc,wearer));
                    hasWearer = false;
                    result.Add(CodeInstruction.Call(typeof(PreviewSys),nameof(Attach)));
                    pending = false;
                }
                result.Add(op);
                if (op.Calls(getBeing)) {
                    Require(pending && !hasWearer,"unexpected wearer lookup");
                    result.Add(new CodeInstruction(OpCodes.Dup));
                    result.Add(new CodeInstruction(OpCodes.Stloc,wearer));
                    hasWearer = true;
                }
                if (op.Calls(button.Method) || op.Calls(header.Method)) {
                    Require(!pending,"unpaired equipment button");
                    result.Add(new CodeInstruction(OpCodes.Dup));
                    result.Add(new CodeInstruction(OpCodes.Stloc,row));
                    pending = true;
                }
            }
            Require(!pending,"missing quality label");
            return result;
        }

        static void SkipDefinition(Lifetime life, GameObject target, WBase caller, Def def,
            bool optional, float delay, bool chart, bool top) {}

        static void Attach(List<ObjData> items, WBase row, Lifetime life, BeingData wearer) {
            try { Bind(life,row is WContentListButton h ? h.Button : row,items[0],wearer,() => Group(items),items); }
            catch (Exception e) { Warn(e); }
        }

        internal static (ObjData low, ObjData high) Endpoints(List<ObjData> items) {
            ObjData low = null, high = null;
            foreach (var item in items) {
                if (item == null) continue;
                if (low == null || item.Quality < low.Quality) low = item;
                if (high == null || item.Quality > high.Quality) high = item;
            }
            return (low, high);
        }

        internal static string Group(List<ObjData> items) {
            try {
                var (low, high) = Endpoints(items);
                if (high == null) return null;
                var sb = new StringBuilder(high.Item.ItemName);
                Append(sb,high,null);
                if (low.Quality != high.Quality) {
                    sb.AppendLine();
                    Append(sb,low,null);
                }
                return sb.ToString();
            } catch (Exception e) { Warn(e); return null; }
        }

        static string Individual(ObjData item, BeingData wearer) {
            if (item == null) return null;
            var origin = ItemOwnership.OriginLabel(item,wearer);
            try {
                var sb = new StringBuilder(item.Item.ItemName);
                Append(sb,item,origin);
                return sb.ToString();
            } catch (Exception e) { Warn(e); return origin; }
        }

        static void Append(StringBuilder sb, ObjData item, string origin) {
            sb.AppendLine().Append(T.NounQuality).Append(": ").Append(Units.PercentageColored(item.Quality,clamp:false));
            if (!string.IsNullOrEmpty(origin)) sb.AppendLine().Append(origin);
            item.Item.AddInfo(sb,item.Quality,false);
        }

        static void Warn(Exception e) {
            if (warned) return;
            warned = true;
            D.Warn("Equipment Status Preview skipped a row: " + e.Message);
        }
    }
}
