using System;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using Game.Constants;
using Game.Data;
using Game.Data.Factions;
using Game.Input;
using Game.Utils;
using HarmonyLib;

namespace Game.Systems.StarWarsOverhaul
{
  public sealed class InlineHook : GameSystem
  {
    const string Key = "StarWarsOverhaulInlineFactions";
    const string Owner = "jleas.stardeus.starwarsoverhaul.inlinefactions";
    static object declaration;
    static volatile WorldHookBinding active;
    WorldHookBinding world;
    bool pending;

    public override string Id => Key;
    [SelfInit] static void Register() => GameSystems.Register(Key, () => new InlineHook());

    protected override void OnInitialize()
    {
      try {
        active?.Disarm();
        active = null;
        world = null;
        pending = true;
        S.Sig.OnLateUpdate.AddListener(StartOnce);
      } catch (Exception ex) { Stop(); Warn(ex); }
    }

    // Registration touches Unity assets. Wait for a main-thread world update.
    void StartOnce()
    {
      if (!pending) return;
      pending = false;
      try {
        // GameId can change during initial loading. Bind only the active system.
        if (IsDeactivated || S == null || !ReferenceEquals(S,A.S) || S.Sys == null ||
            !S.Sys.Known.TryGetValue(Id,out var owner) || !ReferenceEquals(this,owner) ||
            !S.Sys.Active.Contains(this)) return;
        world = new WorldHookBinding(S);
        var target = typeof(Texts).GetMethod(nameof(Texts.FactionTooltip),
          BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly,
          null, new[]{typeof(FactionDef)}, null);
        if (target == null || target.ReturnType != typeof(string) || target.IsGenericMethod ||
            target.GetParameters()[0].ParameterType != typeof(FactionDef) ||
            !Matches(PatchProcessor.GetOriginalInstructions(target).ToArray()))
          throw new InvalidOperationException("FactionTooltip standing-line contract changed");
        if (!ProcessHookLifecycle.Compatible(target, Owner))
          throw new InvalidOperationException("other FactionTooltip hook present");
        var patch = AccessTools.DeclaredMethod(typeof(InlineHook), nameof(AfterTooltip),
          new[]{typeof(FactionDef),typeof(string).MakeByRefType()});
        if (patch == null || !ProcessHookLifecycle.Ensure(ref declaration, "InlineFactions", Owner,
            new MethodBase[]{target}, new[]{patch}, new[]{false}))
          throw new InvalidOperationException("FactionTooltip postfix unavailable");
        if (!InlineSheet.Prepare()) throw new InvalidOperationException("sprite sheet unavailable");
        if (world.Matches(A.S)) active = world;
      } catch (Exception ex) { Stop(); Warn(ex); }
    }

    static void AfterTooltip(FactionDef __0, ref string __result)
    {
      var binding = active;
      if (binding == null) return;
      try {
        if (binding.Matches(A.S)) __result = InlineSheet.Replace(__0, __result);
      } catch (Exception ex) {
        binding.Disarm();
        if (ReferenceEquals(active, binding)) { active = null; Warn(ex); }
      }
    }

    static void Warn(Exception ex) => ProcessHookLifecycle.SafeWarn(
      "[StarWarsOverhaul] Inline faction icons disabled for this world: " + ex.GetBaseException().Message);

    public override void OnDeactivate() => Stop();
    public override void Unload() => Stop();
    void Stop()
    {
      pending = false;
      world?.Disarm();
      if (ReferenceEquals(active, world)) active = null;
    }

    static int Slot(CodeInstruction op)
    {
      if (op.operand is LocalBuilder b) return b.LocalIndex;
      var c = op.opcode;
      if (c == OpCodes.Ldloc_0 || c == OpCodes.Stloc_0) return 0;
      if (c == OpCodes.Ldloc_1 || c == OpCodes.Stloc_1) return 1;
      if (c == OpCodes.Ldloc_2 || c == OpCodes.Stloc_2) return 2;
      if (c == OpCodes.Ldloc_3 || c == OpCodes.Stloc_3) return 3;
      return op.operand is byte n ? n : -1;
    }

    // Only the output seam matters. Core owns AboutT, attitude, colors and the
    // glyph getter. The actual token from the getter is checked in the result.
    internal static bool Matches(CodeInstruction[] source)
    {
      var player = AccessTools.DeclaredField(typeof(FactionDef), nameof(FactionDef.IsPlayer));
      var key = AccessTools.DeclaredField(typeof(T), nameof(T.FactionStandingTip_V2));
      var hr = AccessTools.DeclaredField(typeof(GlyphMap), "BRHR");
      var name = AccessTools.DeclaredPropertyGetter(typeof(FactionDef), nameof(FactionDef.NameWithGlyph));
      var format = AccessTools.DeclaredMethod(typeof(Translations), "F",
        new[]{typeof(string), typeof(object), typeof(object)});
      var concat = typeof(string).GetMethod("Concat", new[]{typeof(string),typeof(string),typeof(string)});
      if (player?.FieldType != typeof(bool) || player.IsStatic || key?.FieldType != typeof(string) ||
          !key.IsStatic || hr?.FieldType != typeof(string) || !hr.IsStatic ||
          name?.ReturnType != typeof(string) || name.IsStatic || name.GetParameters().Length != 0 ||
          format?.ReturnType != typeof(string) || !format.IsStatic || concat == null ||
          source.Any(i => i.blocks.Count != 0)) return false;

      var c = source.Where(i => i.opcode != OpCodes.Nop).ToArray();
      int p = Array.FindIndex(c, op => op.LoadsField(player));
      int k = Array.FindIndex(c, op => op.LoadsField(key));
      if (p < 1 || k <= p+1 || k+12 >= c.Length || c.Count(i => i.LoadsField(key)) != 1 ||
          c.Count(i => i.LoadsField(player)) != 1 || c.Count(i => i.Calls(name)) != 1 || c.Count(i => i.opcode == OpCodes.Ret) != 1 ||
          c[p-1].opcode != OpCodes.Ldarg_0 ||
          (c[p+1].opcode != OpCodes.Brtrue && c[p+1].opcode != OpCodes.Brtrue_S) ||
          !(c[p+1].operand is Label done) || !c[k+11].labels.Contains(done)) return false;
      for (int i = 0; i < c.Length; i++) {
        var flow = c[i].opcode.FlowControl;
        if (i != p+1 && (flow == FlowControl.Cond_Branch || flow == FlowControl.Branch ||
            flow == FlowControl.Throw)) return false;
      }
      bool pair(int store, int load) => c[k+store].IsStloc() && c[k+load].IsLdloc() &&
        Slot(c[k+store]) >= 0 && Slot(c[k+store]) == Slot(c[k+load]);
      var about = AccessTools.DeclaredPropertyGetter(typeof(FactionDef), nameof(FactionDef.AboutT));
      var percentage = AccessTools.DeclaredMethod(typeof(Units), "PercentageSigned",
        new[]{typeof(float),typeof(int),typeof(bool)});
      var current = AccessTools.DeclaredField(typeof(A),nameof(A.S));
      var query = AccessTools.DeclaredField(typeof(GameState),nameof(GameState.Query));
      var attitude = AccessTools.DeclaredField(typeof(GameQuery),nameof(GameQuery.FactionAttitude));
      var other = AccessTools.DeclaredField(typeof(FactionDef),nameof(FactionDef.Player));
      var ask = AccessTools.DeclaredMethod(typeof(KL.Signals.Query2<FactionDef,FactionDef,float>),
        "Ask",new[]{typeof(FactionDef),typeof(FactionDef)});
      if (current?.FieldType!=typeof(GameState) || !current.IsStatic || query?.FieldType!=typeof(GameQuery) ||
          query.IsStatic || attitude?.FieldType!=typeof(KL.Signals.Query2<FactionDef,FactionDef,float>) ||
          attitude.IsStatic || other?.FieldType!=typeof(FactionDef) || !other.IsStatic ||
          ask?.ReturnType!=typeof(float) || ask.IsStatic || k-p!=12 ||
          !c[p+2].LoadsField(current) || !c[p+3].LoadsField(query) || !c[p+4].LoadsField(attitude) ||
          c[p+5].opcode!=OpCodes.Ldarg_0 || !c[p+6].LoadsField(other) || !c[p+7].Calls(ask)) return false;
      if (about?.ReturnType != typeof(string) || percentage?.ReturnType != typeof(string) ||
          !percentage.IsStatic || p!=4 || c[0].opcode!=OpCodes.Ldarg_0 || !c[1].Calls(about) ||
          !pair(2-k,6) || !c[k-2].Calls(percentage) || !pair(-1,3) ||
          c[k-4].opcode!=OpCodes.Ldc_I4_0 || c[k-3].opcode!=OpCodes.Ldc_I4_1 ||
          Slot(c[k-1])==Slot(c[k+6])) return false;
      return c[k+1].opcode == OpCodes.Ldarg_0 && c[k+2].Calls(name) && c[k+3].IsLdloc() &&
        c[k+4].Calls(format) && pair(5,8) && c[k+7].LoadsField(hr) &&
        c[k+9].Calls(concat) && pair(10,6) && Slot(c[k+5]) != Slot(c[k+6]) &&
        pair(10,11) && c[k+12].opcode == OpCodes.Ret;
    }
  }
}
