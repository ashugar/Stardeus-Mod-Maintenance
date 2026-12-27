using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;

namespace Game.Systems.ConstructionSections
{
  internal static class TabNavigationGuard
  {
    internal sealed class Step
    {
      internal OpCode Op;
      internal object Operand;
      internal int Offset;
    }

    internal static int Local(Step step, bool store)
    {
      string name = step.Op.Name, prefix = store ? "stloc" : "ldloc";
      if (name == prefix || name == prefix + ".s")
        return (int)step.Operand;
      return name.StartsWith(prefix + ".", StringComparison.Ordinal) && int.TryParse(name.Substring(prefix.Length + 1), out var n) ? n : -1;
    }
    internal static bool Check(Type widget, Type def, Type tool)
    {
      const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly;
      MethodInfo Method(string name, params Type[] args) => widget.GetMethod(name, flags, null, args, null);
      var show = Method("Show");
      var open = Method("ShowFor", def);
#if STARDEUS_1_0_OR_NEWER
      var toggle = Method("Toggle", typeof(bool), typeof(string));
      if (toggle?.IsPrivate != true)
        return false;
#else
      var toggle = Method("Toggle", typeof(bool));
#endif
      var filter = Method("LoadFiltered");
      var load = Method("LoadTab", typeof(string), typeof(List<>).MakeGenericType(def));
      var current = widget.GetField("currentTab", flags);
      var category = tool.GetMethod("MenuTabOf", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.DeclaredOnly, null, new[] { def }, null);
      if (new[] { show, open, toggle, load }.Any(m => m?.ReturnType != typeof(void) || m.IsGenericMethod) ||
         filter?.ReturnType != typeof(bool) || current?.FieldType != typeof(string) || category?.ReturnType != typeof(string))
        return false;
      var a = Read(open);
      var t = Read(toggle);
      var s = Read(show);
      return Flow(a, t, s, current, category, show, toggle, filter, load);
    }

    internal static bool Flow(List<Step> a, List<Step> t, List<Step> s, FieldInfo current, MethodInfo category,
      MethodInfo show, MethodInfo toggle, MethodInfo filter, MethodInfo load)
    {
      int Only(List<Step> steps, MethodInfo target) => steps.FindIndex(i => Equals(i.Operand, target) &&
        (i.Op == OpCodes.Call || i.Op == OpCodes.Callvirt)) is int index &&
        steps.Count(i => Equals(i.Operand, target)) == 1 ? index : -1;
      bool FalseJump(Step i) => i.Op == OpCodes.Brfalse || i.Op == OpCodes.Brfalse_S;
      bool BranchInto(List<Step> steps, int start, int end) => steps.Any(i =>
        (i.Op.OperandType == OperandType.InlineBrTarget || i.Op.OperandType == OperandType.ShortInlineBrTarget)
        && (int)i.Operand > steps[start].Offset && (int)i.Operand <= steps[end].Offset);
      int pick = Only(a, category), click = Only(a, toggle.GetBaseDefinition()), enter = Only(t, show), search = Only(s, filter), render = Only(s, load);
      if (pick < 1 || click < pick + 7 || enter < 3 || search < 7 || search + 2 >= s.Count || render <= search + 2)
        return false;
      int slot = Local(a[pick + 1], true);
#if STARDEUS_1_0_OR_NEWER
      // Core marks the Codex tab before the HUD reveal can rebuild an open menu.
      // The same category must reach both currentTab and the private Toggle(true, tabId).
      var codex = current.DeclaringType.GetField("codexTab", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly);
      if (codex?.FieldType != typeof(string) || slot < 0 || click < pick + 17 ||
        a[pick - 1].Op != OpCodes.Ldarg_1 || a[pick].Op != OpCodes.Call ||
        a[pick + 2].Op != OpCodes.Ldarg_0 || Local(a[pick + 3], false) != slot ||
        a[pick + 4].Op != OpCodes.Stfld || !Equals(a[pick + 4].Operand, codex) ||
        a[pick + 7].Op != OpCodes.Ldfld || !(a[pick + 7].Operand is FieldInfo reveal) ||
        reveal.Name != "RevealHudKey" || reveal.DeclaringType?.FullName != "Game.Systems.UIUX.UIQuery" ||
        Local(a[pick + 8], false) != slot || a[pick + 9].Op != OpCodes.Call ||
        !(a[pick + 9].Operand is MethodInfo key) || key.Name != "TabKey" ||
        key.DeclaringType?.FullName != "Game.Systems.UIUX.HudRevealRules" || key.ReturnType != typeof(string) ||
        a[pick + 10].Op != OpCodes.Callvirt || !(a[pick + 10].Operand is MethodInfo ask) ||
        ask.DeclaringType != reveal.FieldType || ask.Name != "Ask" ||
        BranchInto(a, pick - 1, pick + 10) || a.Skip(pick + 2).Take(click - pick - 8).Any(i => Local(i, true) == slot) ||
        a[click - 6].Op != OpCodes.Ldarg_0 || Local(a[click - 5], false) != slot ||
        a[click - 4].Op != OpCodes.Stfld || !Equals(a[click - 4].Operand, current) ||
        a[click - 3].Op != OpCodes.Ldarg_0 || a[click - 2].Op != OpCodes.Ldc_I4_1 ||
        Local(a[click - 1], false) != slot || a[click].Op != OpCodes.Call || BranchInto(a, click - 6, click) ||
        t[enter].Op != OpCodes.Call || BranchInto(t, enter - 3, enter))
        return false;
#else
      // ShowFor passes the requested definition's category to currentTab before Toggle(true).
      if (a[click].Op != OpCodes.Callvirt || a[pick - 1].Op != OpCodes.Ldarg_1 || slot < 0 || a[click - 5].Op != OpCodes.Ldarg_0 ||
        Local(a[click - 4], false) != slot || a[click - 3].Op != OpCodes.Stfld || !Equals(a[click - 3].Operand, current) ||
        a[click - 2].Op != OpCodes.Ldarg_0 || a[click - 1].Op != OpCodes.Ldc_I4_1 ||
        BranchInto(a, click - 5, click) || a.Skip(pick + 2).Take(click - pick - 6).Any(i => Local(i, true) == slot))
        return false;
#endif
      if (t[enter - 3].Op != OpCodes.Ldarg_1 || !FalseJump(t[enter - 2]) || (int)t[enter - 2].Operand <= t[enter].Offset ||
        t[enter - 1].Op != OpCodes.Ldarg_0)
        return false;
      // Preserve explicit selection and the early return on a successful Core search.
      var jump = s[search - 5];
      return s[search - 6].Op == OpCodes.Ldfld && Equals(s[search - 6].Operand, current) &&
        (jump.Op == OpCodes.Brtrue || jump.Op == OpCodes.Brtrue_S) && Equals(jump.Operand, s[search - 1].Offset) &&
        s[search - 4].Op == OpCodes.Ldarg_0 && Equals(s[search - 3].Operand, "Floors") &&
        s[search - 2].Op == OpCodes.Stfld && Equals(s[search - 2].Operand, current) &&
        s[search - 1].Op == OpCodes.Ldarg_0 && FalseJump(s[search + 1]) &&
        (int)s[search + 1].Operand > s[search + 2].Offset && s[search + 2].Op == OpCodes.Ret &&
        s[render - 2].Op == OpCodes.Ldfld && Equals(s[render - 2].Operand, current);
    }

    // Decode only the symbols and branch destinations needed for this observer.
    internal static List<Step> Read(MethodInfo method)
    {
      var codes = typeof(OpCodes).GetFields(BindingFlags.Static | BindingFlags.Public)
        .Select(f => (OpCode)f.GetValue(null)).ToDictionary(op => op.Value);
      var bytes = method.GetMethodBody().GetILAsByteArray();
      var result = new List<Step>();
      for (int p = 0; p < bytes.Length;)
      {
        int start = p;
        int code = bytes[p++];
        if (code == 254)
          code = 0xfe00 | bytes[p++];
        var op = codes[unchecked((short)code)];
        object symbol = null;
        switch (op.OperandType)
        {
          case OperandType.InlineNone:
            break;
          case OperandType.ShortInlineVar:
          case OperandType.ShortInlineI:
            symbol = (int)bytes[p++];
            break;
          case OperandType.InlineVar:
            symbol = (int)BitConverter.ToUInt16(bytes, p);
            p += 2;
            break;
          case OperandType.ShortInlineBrTarget:
            symbol = p + 1 + unchecked((sbyte)bytes[p]);
            p++;
            break;
          case OperandType.InlineBrTarget:
            symbol = p + 4 + BitConverter.ToInt32(bytes, p);
            p += 4;
            break;
          case OperandType.InlineString:
            symbol = method.Module.ResolveString(BitConverter.ToInt32(bytes, p));
            p += 4;
            break;
          case OperandType.InlineField:
          case OperandType.InlineMethod:
            symbol = method.Module.ResolveMember(BitConverter.ToInt32(bytes, p));
            p += 4;
            break;
          case OperandType.InlineI:
          case OperandType.InlineType:
          case OperandType.InlineTok:
          case OperandType.ShortInlineR:
            p += 4;
            break;
          case OperandType.InlineR:
          case OperandType.InlineI8:
            p += 8;
            break;
          default:
            throw new NotSupportedException("Unrecognized menu control flow");
        }
        if (p > bytes.Length)
          throw new InvalidOperationException();
        if (op != OpCodes.Nop)
          result.Add(new Step { Op = op, Operand = symbol, Offset = start });
      }
      return result;
    }
  }
}
