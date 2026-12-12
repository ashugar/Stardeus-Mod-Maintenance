using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using HarmonyLib;

namespace Game.Systems.StarWarsOverhaul
{
  internal static class RancorCombatPeer
  {
    // Current installed LocalLog passive observer only. No framework API or peer edit.
    static readonly Dictionary<Module,bool> observations=new Dictionary<Module,bool>();
    static bool Identity(MethodInfo m)=>m!=null && m.IsStatic && m.IsPrivate && m.MetadataToken==100663512 &&
      m.Module.ModuleVersionId==new Guid("efa8b3bd-9737-478b-afd3-9ee42f0e3584") &&
      m.Module.Assembly.FullName=="LocalLogMod, Version=0.1.11.0, Culture=neutral, PublicKeyToken=null" &&
      m.DeclaringType.FullName=="LocalLogMod.Beings.BeingHooks" && m.Name=="CombatStarted" && m.ReturnType==typeof(void) &&
      m.GetParameters().Select(p=>p.ParameterType.FullName).SequenceEqual(new[]{"Game.Systems.AI.Combat.CombatSys","Game.Systems.AI.Combat.CombatUnit","Game.Systems.AI.Combat.CombatUnit","System.Boolean"});
    internal static void Prepare(MethodBase target)
    {
      var info=Harmony.GetPatchInfo(target); if(info==null) return;
      foreach(var p in info.Postfixes)
      {
        var m=p.PatchMethod; if(!Identity(m) || observations.ContainsKey(m.Module)) continue;
        bool valid=false;
        try { using(var stream=File.OpenRead(m.Module.FullyQualifiedName)) using(var sha=SHA256.Create()) valid=BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","")=="508BB6FAD0505FF375E4D88192F446674FFAFFF3A3C1DD2DFB80D8353A594514"; } catch { }
        observations[m.Module]=valid;
      }
    }
    internal static bool Allows(MethodBase target,Patch patch)=>target?.DeclaringType==typeof(Game.Systems.AI.Combat.CombatSys) && target.Name=="OnStartCombatBetween" &&
      patch.owner=="jleas.stardeus.locallogmod" && patch.priority==400 && (patch.before==null || patch.before.Length==0) && (patch.after==null || patch.after.Length==0) &&
      Identity(patch.PatchMethod) && observations.TryGetValue(patch.PatchMethod.Module,out var valid) && valid;
  }
}
