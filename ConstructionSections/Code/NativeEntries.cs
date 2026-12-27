#if STARDEUS_1_0_OR_NEWER
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using Game.Data;
using Game.Systems.UIUX;
using Game.Utils;

namespace Game.Systems.ConstructionSections
{
  public sealed partial class BuildMenuSectionsSys
  {
    // Core owns the news state and badge drawing. It normally forgets entries
    // on tab changes, but our rows can return pooled buttons earlier.
    private sealed class NativeEntries
    {
      private static readonly FieldInfo entries, defs, hover;
      private static readonly MethodInfo refresh;
      private readonly BuildMenuWidget menu;
      private readonly IList list;
      private readonly List<object> owned = new();

      static NativeEntries()
      {
        var widget = typeof(BuildMenuWidget);
        var entry = widget.GetNestedType("Entry", BindingFlags.NonPublic);
        if (entry == null || !entry.IsSealed || !entry.IsClass)
          throw new InvalidOperationException("Unknown construction badge entry");
        var type = typeof(List<>).MakeGenericType(entry);
        entries = RequireField(widget, "entries", type);
        defs = RequireField(entry, "Defs", typeof(IReadOnlyList<Def>));
        RequireField(entry, "Button", typeof(WButtonIconText));
        hover = RequireField(widget, "hoveredNew", typeof(Def));
        refresh = RequireMethod(widget, "RefreshNews");
        var add = RequireMethod(widget, "AddEntry", typeof(WButtonIconText), typeof(IReadOnlyList<Def>));
        bool CallsOnce(MethodInfo source, MethodInfo target) =>
          TabNavigationGuard.Read(source).Count(s => (s.Op == OpCodes.Call || s.Op == OpCodes.Callvirt) &&
            Equals(s.Operand, target)) == 1;
        if (!entries.IsInitOnly || !CallsOnce(add, type.GetMethod("Add", new[] { entry })) ||
            !CallsOnce(spawnButton, add) || !CallsOnce(spawnGroup, add))
          throw new InvalidOperationException("Unknown construction badge registration");
      }

      internal NativeEntries(BuildMenuWidget menu, Lifetime life)
      {
        this.menu = menu;
        list = (IList)entries.GetValue(menu);
        life.OnDispose(Release);
      }

      internal static void Refresh(BuildMenuWidget menu) => refresh.Invoke(menu, null);

      // Capture even when a group spawn fails after AddEntry. Never claim an
      // unrelated append, or match a pooled button by its old instance ID.
      internal readonly struct Capture : IDisposable
      {
        private readonly NativeEntries row;
        private readonly BuildMenuGroups.Entry item;
        private readonly int start;

        internal Capture(NativeEntries row, BuildMenuGroups.Entry item)
        {
          this.row = row;
          this.item = item;
          start = row.list.Count;
        }

        public void Dispose()
        {
          if (row.list.Count == start + 1)
          {
            var entry = row.list[start];
            var members = (IReadOnlyList<Def>)defs.GetValue(entry);
            if (item.Group == null ? members.Count == 1 && ReferenceEquals(item.Def, members[0]) :
                ReferenceEquals(item.Members, members))
            {
              row.owned.Add(entry);
              return;
            }
          }
          throw new InvalidOperationException("Unexpected construction badge append");
        }
      }

      private void Release()
      {
        // Core only appends or clears. A reverse pass preserves other rows,
        // including pinned copies, and tolerates a list already cleared by Core.
        var hovered = (Def)hover.GetValue(menu);
        bool removed = false, retained = false;
        int last = owned.Count - 1;
        for (int i = list.Count - 1; i >= 0; i--)
        {
          var entry = list[i];
          bool matches = hovered != null &&
            ((IReadOnlyList<Def>)defs.GetValue(entry)).Any(d => ReferenceEquals(d, hovered));
          if (last >= 0 && ReferenceEquals(owned[last], entry))
          {
            list.RemoveAt(i);
            last--;
            removed |= matches;
          }
          else
            retained |= matches;
          if (last < 0 && (!removed || retained))
            break;
        }
        if (removed && !retained)
          hover.SetValue(menu, null);
        owned.Clear();
      }
    }
  }
}
#endif
