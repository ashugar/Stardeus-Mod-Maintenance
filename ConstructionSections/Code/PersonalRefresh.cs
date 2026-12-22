using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using Step = Game.Systems.ConstructionSections.TabNavigationGuard.Step;

namespace Game.Systems.ConstructionSections
{
  // Apply depends on Core returning pooled tab buttons, clearing its cache,
  // and showing the menu again while active. Ignore unrelated logging and offsets.
  internal static class PersonalRefresh
  {
    private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
    internal static bool Check(Type widget)
    {
      var method = widget.GetMethod("Rebuild", Instance, null, Type.EmptyTypes, null);
      return method != null && method.IsPublic && !method.IsGenericMethod && method.ReturnType == typeof(void)
        && Flow(widget, TabNavigationGuard.Read(method));
    }

    internal static bool Flow(Type widget, List<Step> steps)
    {
      var field = widget.GetField("spawnedTabs", Instance);
      var show = widget.GetMethod("Show", Instance, null, Type.EmptyTypes, null);
      var map = field?.FieldType;
      if (map == null || !map.IsGenericType || map.GetGenericTypeDefinition() != typeof(Dictionary<,>) ||
        map.GetGenericArguments()[0] != typeof(string) || map.GetGenericArguments()[1].FullName != "Game.Systems.UIUX.WTabButton" ||
        show?.ReturnType != typeof(void) || show.IsGenericMethod)
        return false;
      int Call(Func<MethodInfo, bool> match)
      {
        int found = -1;
        for (int i = 0; i < steps.Count; i++)
          if ((steps[i].Op == OpCodes.Call || steps[i].Op == OpCodes.Callvirt) && steps[i].Operand is MethodInfo m && match(m))
          {
            if (found >= 0)
              return -1;
            found = i;
          }
        return found;
      }
      bool FromButtons(int i) => i >= 2 && steps[i - 2].Op == OpCodes.Ldarg_0 && steps[i - 1].Op == OpCodes.Ldfld &&
        Equals(steps[i - 1].Operand, field);
      int values = Call(m => Equals(m, map.GetProperty("Values").GetGetMethod()));
      int clear = Call(m => Equals(m, map.GetMethod("Clear", Type.EmptyTypes)));
      int current = Call(m => m.Name == "get_Current" && m.ReturnType == map.GetGenericArguments()[1] &&
        m.DeclaringType == map.GetProperty("Values").PropertyType.GetMethod("GetEnumerator", Type.EmptyTypes).ReturnType);
      int despawn = Call(m => m.DeclaringType?.FullName == "KL.Pool.PrefabPool" && m.Name == "Despawn" && m.IsStatic &&
        m.ReturnType == typeof(void) && m.GetParameters().Select(p => p.ParameterType.FullName)
          .SequenceEqual(new[] { "UnityEngine.GameObject", "System.Boolean" }));
      int active = Call(m => m.Name == "get_activeSelf" && m.DeclaringType?.FullName == "UnityEngine.GameObject" && m.ReturnType == typeof(bool));
      int reopen = Call(m => Equals(m, show));
      if (!FromButtons(values) || !FromButtons(clear) || current <= values || despawn != current + 3 ||
        clear <= despawn || active <= clear || reopen != active + 3 || reopen + 1 >= steps.Count)
        return false;
      var branch = steps[active + 1];
      return steps[current + 1].Operand is MethodInfo getter && getter.Name == "get_gameObject" &&
        getter.DeclaringType?.FullName == "UnityEngine.Component" && steps[despawn - 1].Op == OpCodes.Ldc_I4_0 &&
        (branch.Op == OpCodes.Brfalse || branch.Op == OpCodes.Brfalse_S) && branch.Operand is int skip &&
        skip == steps[reopen + 1].Offset && steps[reopen - 1].Op == OpCodes.Ldarg_0;
    }
  }
}
