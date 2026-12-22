using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using Step = Game.Systems.ConstructionSections.TabNavigationGuard.Step;

namespace Game.Systems.ConstructionSections
{
  internal static class SearchGuard
  {
    private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.DeclaredOnly | BindingFlags.Public | BindingFlags.NonPublic;
    private static int Slot(Step step, bool store)
    {
      string prefix = store ? "stloc" : "ldloc";
      var name = step.Op.Name;
      if (name == prefix || name == prefix + ".s")
        return (int)step.Operand;
      return name.StartsWith(prefix + ".", StringComparison.Ordinal) &&
        int.TryParse(name.Substring(prefix.Length + 1), out int n) ? n : -1;
    }

    internal static bool Check(Type widget, Type def) => Validate(widget, def, null);

    internal static bool Validate(Type widget, Type def, Action<List<Step>, List<Step>, List<Step>> mutate)
    {
      try
      {
        var icon = widget.Assembly.GetType("Game.Systems.UIUX.WButtonIconText", true);
        var groups = widget.Assembly.GetType("Game.Systems.UIUX.BuildMenuGroups", true);
        var list = typeof(List<>).MakeGenericType(def);
        var read = typeof(IReadOnlyList<>).MakeGenericType(def);
        var field = widget.GetField("filter", Instance);
        MethodInfo Method(string name, Type result, params Type[] args)
        {
          var method = widget.GetMethod(name, Instance, null, args, null);
          if (method == null || method.ReturnType != result || method.IsGenericMethod ||
            !method.GetParameters().Select(p => p.ParameterType).SequenceEqual(args))
            throw new MissingMethodException(name);
          return method;
        }
        var filtered = Method("LoadFiltered", typeof(bool));
        var spawn = Method("SpawnEntries", typeof(void), icon, typeof(int).MakeByRefType(), read);
        var submit = Method("SubmitFilter", typeof(void), typeof(string));
        var collapse = groups.GetMethod("Collapse", BindingFlags.Public | BindingFlags.Static, null, new[] { read }, null);
        if (field?.FieldType != typeof(string) || collapse == null || collapse.IsGenericMethod ||
          collapse.ReturnType != typeof(List<>).MakeGenericType(groups.GetNestedType("Entry")))
          return false;

        var a = TabNavigationGuard.Read(filtered);
        var b = TabNavigationGuard.Read(spawn);
        var c = TabNavigationGuard.Read(submit);
        mutate?.Invoke(a, b, c);
        int Only(List<Step> body, MethodInfo method)
        {
          if (method == null)
            return -1;
          return body.Select((s, i) => (s, i)).Where(x => (x.s.Op == OpCodes.Call || x.s.Op == OpCodes.Callvirt) &&
            Equals(x.s.Operand, method)).Select(x => x.i).DefaultIfEmpty(-1).Single();
        }
        int Query(List<Step> body) => body.FindIndex(s => s.Op == OpCodes.Call && s.Operand is MethodInfo m &&
          m.Name == "ToSearchString" && m.DeclaringType.FullName == "KL.Utils.Strings" && m.ReturnType == typeof(string) &&
          m.GetParameters().Select(p => p.ParameterType).SequenceEqual(new[] { typeof(string), typeof(bool) }));
        int Match(List<Step> body, int query)
        {
          int contains = Only(body, typeof(string).GetMethod("Contains", new[] { typeof(string) }));
          int name = Only(body, def.GetProperty("SearchNameT")?.GetGetMethod());
          if (query < 2 || name <= query + 1 || contains != name + 2 || Slot(body[query + 1], true) < 0 ||
            Slot(body[query + 1], true) != Slot(body[contains - 1], false))
            return -1;
          var branch = body[contains + 1];
          return branch.Op == OpCodes.Brfalse || branch.Op == OpCodes.Brfalse_S ? contains : -1;
        }

        // Both the empty check and the search must use the widget's raw filter.
        int blank = Only(a, typeof(string).GetMethod("IsNullOrWhiteSpace"));
        int q = Query(a), match = Match(a, q);
        bool FilterAt(int i) => a[i - 1].Op == OpCodes.Ldarg_0 && a[i].Op == OpCodes.Ldfld && Equals(a[i].Operand, field);
        if (blank < 2 || q <= blank || match < 0 || !FilterAt(blank - 1) || !FilterAt(q - 2))
          return false;
        // Prove that the result list is freshly allocated and passed unchanged.
        int create = a.Select((s, i) => (s, i)).Where(x => x.s.Op == OpCodes.Newobj &&
          Equals(x.s.Operand, list.GetConstructor(Type.EmptyTypes))).Select(x => x.i).Single();
        int add = Only(a, list.GetMethod("Add", new[] { def })), render = Only(a, spawn);
        int slot = Slot(a[create + 1], true);
        if (create <= q || create >= match || slot < 0 || add != match + 4 || render <= add + 4 ||
          (int)a[match + 1].Operand <= a[add].Offset || Slot(a[add - 2], false) != slot ||
          Slot(a[add - 1], false) < 0 || Slot(a[add - 1], false) != Slot(a[match - 3], false) ||
          Slot(a[render - 1], false) != slot || a[render - 4].Op != OpCodes.Ldarg_0 ||
          (a[render - 2].Op != OpCodes.Ldloca && a[render - 2].Op != OpCodes.Ldloca_S) ||
          a.Skip(create + 2).Take(render - create - 2).Any(s => Slot(s, true) == slot))
          return false;

        int grouped = Only(b, collapse);
        if (grouped < 1 || b[grouped - 1].Op != OpCodes.Ldarg_3 ||
          Only(b, Method("SpawnButton", typeof(void), icon, typeof(int), def)) <= grouped ||
          Only(b, Method("SpawnGroupButton", typeof(void), typeof(int), typeof(string), list)) <= grouped)
          return false;

        // Submit is a second independent path to a build action.
        int sq = Query(c), sm = Match(c, sq);
        int clear = Only(c, Method("ClearFilter", typeof(void)));
        int pick = Only(c, Method("PickInTab", def, def, list));
        int start = Only(c, Method("StartBuilding", typeof(void), def));
        return clear >= 0 && sq > clear && sm > sq && c[sq - 2].Op == OpCodes.Ldarg_1 &&
          pick > sm && start == pick + 1 && (int)c[sm + 1].Operand > c[start].Offset;
      }
      catch (Exception) { return false; }
    }
  }
}
