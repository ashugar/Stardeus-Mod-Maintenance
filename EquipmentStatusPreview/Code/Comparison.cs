using System;
using System.Runtime.CompilerServices;
using Game.Constants;
using Game.Systems.Creatures;
using Game.Systems.Items;
using Game.Systems.UIUX;
using Game.UI;
using Game.Utils;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Systems.EquipmentStatusPreview {
    public sealed partial class PreviewSys {
        // Only this exact string instance, never another button with the same text.
        sealed class Selection {
            public ObjData Item;
            public BeingData Wearer;
        }
        static readonly ConditionalWeakTable<string,Selection> choices = new();

        static string Choice(ObjData item, BeingData wearer) {
            var text = Individual(item,wearer);
            if (string.IsNullOrEmpty(text)) return text;
            var key = new string(text.ToCharArray());
            choices.Add(key,new Selection { Item=item, Wearer=wearer });
            return key;
        }

        static Tooltip BindChoice(Lifetime life, WBase owner, string text) {
            if (text == null || !choices.TryGetValue(text,out var s)) return UIUtils.AddTip(life,owner,text);
            return Bind(life,owner,s.Item,s.Wearer,() => Individual(s.Item,s.Wearer));
        }

        static ObjData Current(BeingData wearer, ObjData item) {
            var type = item?.Item?.SlotType;
            if (type == null || wearer?.Inventory?.Equipment == null ||
                !wearer.Inventory.Equipment.TryGetValue(type.IdH,out var slot)) return null;
            return ReferenceEquals(slot?.ObjData,item) ? null : slot?.ObjData;
        }

        static Tooltip Bind(Lifetime life, WBase owner, ObjData item, BeingData wearer, Func<string> candidate, System.Collections.Generic.List<ObjData> group = null) {
            if (Current(wearer,item) == null) return UIUtils.AddTipFunc(life,owner,candidate);
            var tip = Tooltip.CreateFor(life,owner,owner.Rect,(string)null);
            life.OnDispose(() => ComparisonPanel.Close(tip));
            tip.HoverFun = on => {
                if (!on) { ComparisonPanel.Close(tip); return; }
                string right = null;
                try {
                    The.SysSig.HideTooltip.Send();
                    var current = Current(wearer,item);
                    if (current != null) {
                        string left;
                        try {
                            (left,right) = Differences.Compare(current,item,wearer,group);
                        } catch (Exception e) {
                            Warn(e);
                            left = Individual(current,wearer);
                            right = candidate();
                        }

                        if (!string.IsNullOrEmpty(left)) {
                            ComparisonPanel.Open(tip,left,right);
                            return;
                        }
                    }
                } catch (Exception e) { Warn(e); ComparisonPanel.Close(tip); }
                right ??= candidate();
                if (!string.IsNullOrEmpty(right)) The.SysSig.ShowTooltip.Send(right,true);
            };
            return tip;
        }

        public sealed class ComparisonPanel : MonoBehaviour {
            static ComparisonPanel active;
            Tooltip tip;
            RectTransform root, panel;
            TMP_Text source;
            string left, right;
            float showAt;
            bool visible;
            Vector2 bounds;

            public static void Close(Tooltip owner = null) {
                if (active == null || (owner != null && !ReferenceEquals(owner,active.tip))) return;
                var go = active.gameObject;
                active = null;
                go.SetActive(false);
                Destroy(go);
            }

            public static void Open(Tooltip tip, string left, string right) {
                Close();
                var canvas = tip.Owner.GetComponentInParent<Canvas>().rootCanvas;
                var source = tip.Owner.GetComponentInChildren<TMP_Text>(true);
                if (!source || !source.font) throw new InvalidOperationException("No equipment font");
                var go = new GameObject("Equipment comparison",typeof(RectTransform),typeof(CanvasGroup));
                try {
                    var group = go.GetComponent<CanvasGroup>();
                    group.blocksRaycasts = group.interactable = false;
                    var p = go.AddComponent<ComparisonPanel>();
                    p.tip = tip;
                    p.root = (RectTransform)canvas.transform;
                    p.panel = (RectTransform)go.transform;
                    p.panel.SetParent(p.root,false);
                    p.panel.anchorMin = p.panel.anchorMax = p.root.pivot;
                    p.panel.pivot = new Vector2(0,1);
                    p.source = source;
                    p.left = left;
                    p.right = right;
                    p.showAt = Time.unscaledTime + Tooltip.DelaySeconds;
                    active = p;
                } catch { Destroy(go); throw; }
            }

            void LateUpdate() {
                try {
                    if (tip.IsDisposed || !tip.Target || !tip.Target.gameObject.activeInHierarchy) {
                        Close(tip); return;
                    }
                    if (Time.unscaledTime < showAt) return;
                    if (!visible) Draw();
                    if (bounds != root.rect.size) { Close(tip); return; }
                } catch (Exception e) {
                    Close(tip);
                    Warn(e);
                    The.SysSig.ShowTooltip.Send(right,true);
                }
            }

            RectTransform Child(string name) {
                var rect = (RectTransform)new GameObject(name,typeof(RectTransform)).transform;
                rect.SetParent(panel,false);
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0,1);
                return rect;
            }

            TextMeshProUGUI Column(string heading,string body,string tint,float x,float width) {
                var rect = Child(heading);
                rect.anchoredPosition = new Vector2(x,-12);
                rect.sizeDelta = new Vector2(width,1000);
                var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
                label.raycastTarget = false;
                label.font = source.font;
                label.spriteAsset = source.spriteAsset;
                label.color = new Color(.94f,.94f,.96f);
                label.fontSize = 14;
                label.alignment = TextAlignmentOptions.TopLeft;
                label.richText = true;
                label.text = $"<color={tint}><b>{heading}</b></color>\n{body}";
                return label;
            }

            internal static Vector2 Position(Rect screen, Rect row, float width, float height) {
                float x = row.xMax + 8;
                if (x + width > screen.xMax - 8) x = row.xMin - width - 8;
                float y = row.center.y + height / 2;
                if (x < screen.xMin + 8) {
                    x = row.center.x - width / 2;
                    y = row.center.y > screen.center.y ? row.yMin - 8 : row.yMax + height + 8;
                }
                return new Vector2(Mathf.Clamp(x,screen.xMin + 8,screen.xMax - width - 8),
                    Mathf.Clamp(y,screen.yMin + height + 8,screen.yMax - 8));
            }

            void Draw() {
                var screen = root.rect;
                bounds = screen.size;
                var local = tip.Target.rect;
                var a = root.InverseTransformPoint(tip.Target.TransformPoint(local.min));
                var b = root.InverseTransformPoint(tip.Target.TransformPoint(local.max));
                var row = Rect.MinMaxRect(a.x,a.y,b.x,b.y);
                float width = Mathf.Min(690,screen.width - 24);
                float col = width / 2 - 28;
                var bg = gameObject.AddComponent<Image>();
                bg.color = new Color(.105f,.09f,.145f,.985f);
                bg.raycastTarget = false;
                var l = Column(T.ItemStateEquipped,left,"#BFC3FF",14,col);
                var r = Column(T.Selected,right,"#FFDB63",width / 2 + 14,col);
                float height = Mathf.Ceil(Mathf.Max(l.preferredHeight,r.preferredHeight)) + 30;
                float scale = Mathf.Min(1,(screen.height - 24) / height);
                panel.sizeDelta = new Vector2(width,height);
                panel.localScale = new Vector3(scale,scale,1);
                l.rectTransform.sizeDelta = r.rectTransform.sizeDelta = new Vector2(col,height - 20);
                var line = Child("Divider");
                line.anchoredPosition = new Vector2(width / 2,-12);
                line.sizeDelta = new Vector2(1,height - 24);
                var image = line.gameObject.AddComponent<Image>();
                image.raycastTarget = false;
                image.color = new Color(1,1,1,.22f);
                panel.anchoredPosition = Position(screen,row,width*scale,height*scale);
                visible = true;
            }
        }
    }
}
