using AutoUtilitiesModFramework;
using Game.Data;
using Game.Input;
using Game.Systems.UIUX;
using Game.UI;
using Game.Utils;
using KL.UI;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace AutoFactory
{
    internal sealed partial class AutoFactoryUi
    {
        private void RefreshPanel()
        {
            StopGoalViewport(true);
            panel?.Refresh();
        }

        private void StopGoalViewport(bool commitEdits)
        {
            var current = goalViewport;
            goalViewport = null;
            current?.Shutdown(commitEdits);
        }

        private void ReleaseGoalInput(WInputWithIcon input, bool commitEdits)
        {
            var field = input.Input.InputField;
            if (!goalInputBindings.TryGetValue(field, out var binding)) return;
            // A teardown can occur after the hierarchy was disabled, when TMP
            // no longer reports focus. Compare the text instead of losing an
            // edit merely because OnDisable happened first.
            if (commitEdits && binding.Product != null)
            {
                var current = binding.Role == GoalInputRole.Priority
                    ? system.GetProductionPriority(binding.Product)
                    : system.GetProductionTarget(binding.Product);
                if (field.text != current.ToString()) binding.Commit(field.text);
            }
            field.onEndEdit.RemoveListener(binding.Commit);
            field.onValueChanged.RemoveListener(binding.CommitClearedInput);
            binding.Input?.SetOnSubmit(null);
            binding.Input = null;
            binding.Product = null;
            binding.CustomCommit = null;
            goalInputBindings.Remove(field);
            ReleaseInputFocus(field);
        }

        private static void ReleaseInputFocus(TMP_InputField field)
        {
            if (field == null) return;
            if (field.isFocused) UIActivator.EnsureDeselected(field.gameObject);
            if (Game.Ready.TextInputFocusField == field)
                Game.Ready.SetTextInputFocus(true, field,
                    "Auto Factory virtual goal row retirement");
        }

        private sealed class GoalSlot
        {
            internal Def Product;
            internal RectTransform Rect;
        }

        private sealed class MountedGoalRow
        {
            internal readonly Lifetime Lifetime;
            internal readonly WInputWithIcon Target;
            internal readonly WInputWithIcon Priority;
            internal GoalInputFocusBridge TargetFocus;
            internal GoalInputFocusBridge PriorityFocus;

            internal MountedGoalRow(Lifetime lifetime, WInputWithIcon target,
                WInputWithIcon priority)
            {
                Lifetime = lifetime;
                Target = target;
                Priority = priority;
            }
        }

        // Empty fixed-height slots preserve native category/layout/scroll
        // behavior. Only intersecting slots own native widgets or inputs.
        private sealed class GoalViewport : MonoBehaviour
        {
            private AutoFactoryUi owner;
            private Lifetime lifetime;
            private VerticalScrollViewResult view;
            private readonly List<GoalSlot> slots = new();
            private readonly Dictionary<int, MountedGoalRow> mounted = new();
            private float[] tops;
            private float[] bottoms;
            private Vector2 previousViewportSize;
            private Vector2 previousContentSize;
            private Vector2 previousContentPosition;
            private bool geometryReady;
            private bool stopped;
            private GoalInputFocusBridge nameFocus;
            private GoalInputFocusBridge searchFocus;
            private int queuedNavigation = -1;
            private bool queuedReverse;
            private int navigationFrame = -1;

            internal void Initialize(AutoFactoryUi owner, Lifetime lifetime,
                VerticalScrollViewResult view, WInputWithIcon name,
                WInputWithIcon search)
            {
                this.owner = owner;
                this.lifetime = lifetime;
                this.view = view;
                nameFocus = GoalInputFocusBridge.Create(name.Input, this, 0);
                searchFocus = GoalInputFocusBridge.Create(search.Input, this, 1);
            }

            internal void AddSlot(Def product, RectTransform rect)
            {
                slots.Add(new GoalSlot { Product = product, Rect = rect });
            }

            private void LateUpdate()
            {
                if (stopped || lifetime.IsDisposed || view.Scroll == null)
                    return;
                var viewport = view.Scroll.viewport;
                var viewportSize = viewport.rect.size;
                var contentSize = view.Content.rect.size;
                var position = view.Content.anchoredPosition;
                var geometryChanged = !geometryReady
                    || viewportSize != previousViewportSize
                    || contentSize != previousContentSize;
                if (geometryChanged)
                {
                    CacheGeometry();
                    previousViewportSize = viewportSize;
                    previousContentSize = contentSize;
                }
                if (geometryChanged || position != previousContentPosition)
                {
                    previousContentPosition = position;
                    Reconcile();
                }
                if (queuedNavigation >= 0)
                {
                    var from = queuedNavigation;
                    queuedNavigation = -1;
                    Navigate(from, queuedReverse);
                }
            }

            private void CacheGeometry()
            {
                tops = new float[slots.Count];
                bottoms = new float[slots.Count];
                for (var i = 0; i < slots.Count; i++)
                {
                    Measure(slots[i].Rect, out tops[i], out bottoms[i]);
                }
                geometryReady = true;
            }

            private void Reconcile()
            {
                if (stopped || !geometryReady) return;
                Measure(view.Scroll.viewport, out var top, out var bottom);
                GoalViewportRange.Find(tops, bottoms, top, bottom,
                    out var first, out var end);
                // Retire before mounting, allowing Core's pool to reuse the
                // same small set of native widgets with fresh bindings.
                foreach (var index in mounted.Keys.ToArray())
                    if (index < first || index >= end) Retire(index, true);
                for (var index = first; index < end; index++)
                {
                    if (mounted.ContainsKey(index)) continue;
                    var life = lifetime.CreateChild("AutoFactory.VisibleGoal");
                    try
                    {
                        var row = owner.MountGoalProductRow(slots[index], life);
                        mounted.Add(index, row);
                        row.TargetFocus = GoalInputFocusBridge.Create(
                            row.Target.Input, this, 2 + index * 2);
                        row.PriorityFocus = GoalInputFocusBridge.Create(
                            row.Priority.Input, this, 3 + index * 2);
                    }
                    catch
                    {
                        if (mounted.ContainsKey(index)) Retire(index, false);
                        else
                        {
                            // A failed row builder may have installed only its
                            // first binding. Invalidate it before pool return.
                            foreach (var input in slots[index].Rect
                                .GetComponentsInChildren<WInputWithIcon>(true))
                                owner.ReleaseGoalInput(input, false);
                            owner.inventoryRows.Remove(slots[index].Product);
                            life.Dispose();
                        }
                        throw;
                    }
                }
            }

            private void Retire(int index, bool commitEdits)
            {
                var row = mounted[index];
                mounted.Remove(index);
                owner.ReleaseGoalInput(row.Target, commitEdits);
                owner.ReleaseGoalInput(row.Priority, commitEdits);
                row.TargetFocus?.Release();
                row.PriorityFocus?.Release();
                owner.inventoryRows.Remove(slots[index].Product);
                row.Lifetime.Dispose();
            }

            internal void QueueNavigation(int from, bool reverse)
            {
                // The next field is focused in LateUpdate, after all native
                // input Update methods have observed this key press.
                if (stopped || navigationFrame == Time.frameCount) return;
                navigationFrame = Time.frameCount;
                queuedNavigation = from;
                queuedReverse = reverse;
            }

            private void Measure(RectTransform rect, out float top,
                out float bottom)
            {
                // Framework rows and viewport have no local rotation. Express
                // both edges in content space without allocating corner arrays.
                top = -view.Content.InverseTransformPoint(rect.TransformPoint(
                    new Vector3(0f, rect.rect.yMax, 0f))).y;
                bottom = -view.Content.InverseTransformPoint(rect.TransformPoint(
                    new Vector3(0f, rect.rect.yMin, 0f))).y;
            }

            private void Navigate(int from, bool reverse)
            {
                if (stopped) return;
                var count = 2 + slots.Count * 2;
                var next = (from + (reverse ? count - 1 : 1)) % count;
                if (next < 2)
                {
                    (next == 0 ? nameFocus : searchFocus)?.Focus();
                    return;
                }
                var index = (next - 2) / 2;
                Measure(view.Scroll.viewport, out var top, out var bottom);
                var delta = tops[index] < top ? tops[index] - top
                    : bottoms[index] > bottom ? bottoms[index] - bottom : 0f;
                if (delta != 0f)
                {
                    view.Scroll.StopMovement();
                    var position = view.Content.anchoredPosition;
                    position.y += delta;
                    view.Content.anchoredPosition = position;
                    previousContentPosition = position;
                    Reconcile();
                }
                if (mounted.TryGetValue(index, out var row))
                    ((next - 2) % 2 == 0 ? row.TargetFocus : row.PriorityFocus)
                        ?.Focus();
            }

            internal void Shutdown(bool commitEdits)
            {
                if (stopped) return;
                stopped = true;
                queuedNavigation = -1;
                foreach (var index in mounted.Keys.ToArray())
                    Retire(index, commitEdits);
                nameFocus?.Release();
                searchFocus?.Release();
                nameFocus = searchFocus = null;
                slots.Clear();
                owner = null;
            }

            // AUMF disables its custom scroll roots before returning native
            // lifetime-owned widgets to the global pool. This also covers the
            // popup's own close button and framework-initiated rebuilds.
            private void OnDisable() => Shutdown(true);
            private void OnDestroy() => Shutdown(false);
        }

        // Native UITextInputFocus discovers only mounted fields for Tab. Keep
        // its event listeners/clear/gamepad behavior, replacing just its Update
        // focus bookkeeping and Tab traversal while this row is mounted.
        private sealed class GoalInputFocusBridge : MonoBehaviour,
            IPointerClickHandler
        {
            private UITextInputFocus native;
            private TMP_InputField field;
            private GoalViewport viewport;
            private int logicalIndex;
            private bool nativeEnabled;
            private bool wasFocused;
            private bool released;

            internal static GoalInputFocusBridge Create(WInput input,
                GoalViewport viewport, int logicalIndex)
            {
                var native = input.GetComponentInChildren<UITextInputFocus>();
                if (native == null)
                    throw new System.InvalidOperationException(
                        "Auto Factory goal input lacks native focus behavior.");
                var bridge = native.gameObject.AddComponent<GoalInputFocusBridge>();
                bridge.native = native;
                bridge.field = input.InputField;
                bridge.viewport = viewport;
                bridge.logicalIndex = logicalIndex;
                bridge.nativeEnabled = native.enabled;
                native.enabled = false;
                bridge.field.onSelect.AddListener(bridge.OnSelected);
                return bridge;
            }

            private void OnSelected(string text)
            {
                if (released) return;
                Game.Ready.SetTextInputFocus(false, field,
                    "Auto Factory virtual goal input selected");
                wasFocused = true;
            }

            private void Update()
            {
                if (released) return;
                var focused = field.isFocused;
                if (focused)
                {
                    var keyboard = Keyboard.current;
                    if (keyboard != null && keyboard.tabKey.wasPressedThisFrame
                        && !keyboard.ctrlKey.isPressed
                        && !keyboard.altKey.isPressed)
                        viewport.QueueNavigation(logicalIndex,
                            keyboard.shiftKey.isPressed);
                }
                if (wasFocused && !focused
                    && Game.Ready.TextInputFocusField == field)
                    Game.Ready.SetTextInputFocus(true, field,
                        "Auto Factory virtual goal input deselected");
                else if (!wasFocused && focused)
                    Game.Ready.SetTextInputFocus(false, field,
                        "Auto Factory virtual goal input focused");
                wasFocused = focused;
            }

            public void OnPointerClick(PointerEventData eventData)
            {
                if (!released) native.OnPointerClick(eventData);
            }

            internal void Focus()
            {
                if (!released) Game.UI.UIUtils.FocusInput(field);
            }

            internal void Release()
            {
                if (released) return;
                released = true;
                ReleaseInputFocus(field);
                field.onSelect.RemoveListener(OnSelected);
                native.enabled = nativeEnabled;
                viewport = null;
                // DestroyImmediate prevents a disabled bridge from following
                // a widget that is reused again later in this same frame.
                DestroyImmediate(this);
            }

            private void OnDisable()
            {
                if (!released && field != null
                    && Game.Ready.TextInputFocusField == field)
                    Game.Ready.SetTextInputFocus(true, field,
                        "Auto Factory virtual goal input disabled");
                wasFocused = false;
            }
        }
    }
}
