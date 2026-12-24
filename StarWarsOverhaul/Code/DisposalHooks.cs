using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Game.Components;
using Game.Data;
using Game.Systems.Crafting;
using Game.Utils;
using HarmonyLib;
using KL.Utils;
using Kind = AutoUtilitiesModFramework.FrameworkHookKind;

namespace Game.Systems.StarWarsOverhaul
{
  internal static class DisposalHooks
  {
    private static object hooks;
    private static MethodInfo lookup;

    [SelfInit(SelfInit.Stage.CoreDefs, 13)]
    private static void Register()
    {
      try
      {
        var dispose = AccessTools.DeclaredMethod(typeof(DisposerComp),"DisposeDef",
          new[]{typeof(Def),typeof(Func<Mat,Mat>)});
        var tip = AccessTools.DeclaredMethod(typeof(DisposableComp),"OutputTip",Type.EmptyTypes);
        lookup = AccessTools.DeclaredMethod(typeof(Craftable),"FindForDef",new[]{typeof(Def)});
        if (lookup == null || !lookup.IsStatic || lookup.ReturnType!=typeof(List<Craftable>) ||
            dispose?.ReturnType!=typeof(void) || dispose.IsStatic ||
            tip?.ReturnType!=typeof(string) || tip.IsStatic ||
            !SingleLookup(PatchProcessor.GetOriginalInstructions(dispose)) ||
            !SingleLookup(PatchProcessor.GetOriginalInstructions(tip)))
          throw new InvalidOperationException("Unexpected Core disposal contract");
        var patch = AccessTools.DeclaredMethod(typeof(DisposalHooks),nameof(ReplaceLookup));
        ProcessHookLifecycle.Ensure(ref hooks,"OrganicDisposal","jleas.stardeus.starwarsoverhaul.organicdisposal",
          new MethodBase[]{dispose,tip},new[]{patch,patch},new[]{Kind.Transpiler,Kind.Transpiler});
      }
      catch (Exception ex) { ProcessHookLifecycle.SafeWarn("[StarWarsOverhaul] Organic disposal unavailable "+ex.Message); }
    }

    private static bool SingleLookup(IEnumerable<CodeInstruction> code) => code.Count(i=>i.Calls(lookup))==1;

    // Only the two local reads are redirected. Keep Core's original reduction and spawn logic.
    private static IEnumerable<CodeInstruction> ReplaceLookup(IEnumerable<CodeInstruction> instructions)
    {
      var code = instructions.ToList();
      if (!SingleLookup(code))
      {
        ProcessHookLifecycle.SafeWarn("[StarWarsOverhaul] Changed disposal lookup, retaining original instructions.");
        return code;
      }
      code.Single(i=>i.Calls(lookup)).operand =
        AccessTools.DeclaredMethod(typeof(DisposalRecipes),nameof(DisposalRecipes.Find));
      return code;
    }
  }
}
