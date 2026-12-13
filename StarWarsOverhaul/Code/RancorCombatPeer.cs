using System;
using System.Collections.Generic;
using System.Reflection;
using Game.Systems.AI.Combat;
using HarmonyLib;

namespace Game.Systems.StarWarsOverhaul
{
  internal static class RancorCombatPeer
  {
    private const string Owner="jleas.stardeus.locallogmod";
    private static readonly Dictionary<MethodInfo,bool> verdicts=new Dictionary<MethodInfo,bool>();
    private static readonly HashSet<string> warnings=new HashSet<string>();
    private static bool Reject(string reason)
    {
      lock(verdicts)
        if(warnings.Add(reason))
          ProcessHookLifecycle.SafeWarn("[StarWarsOverhaul] Rancor combat observer refused: "+reason);
      return false;
    }
    // Called only for foreign postfixes on the existing strict membership path.
    // A late observer is analyzed once. Never cache a world or invoke LocalLog.
    internal static bool Allows(MethodBase target,Patch patch,ref bool seen)
    {
      if(patch.owner!=Owner)return false;
      if(seen)return Reject("duplicate LocalLog postfix");
      seen=true;
      if(target!=RancorGuestPeer.StartMethod || target==null || !target.IsPrivate || target.IsStatic ||
         target is not MethodInfo native || native.ReturnType!=typeof(bool) ||
         native.GetParameters()[0].Name!="attacker" || native.GetParameters()[1].Name!="target")
        return Reject("unexpected combat target");
      if(patch.priority!=400 || (patch.before?.Length??0)!=0 || (patch.after?.Length??0)!=0)
        return Reject("LocalLog priority or order");
      var method=patch.PatchMethod;
      if(method==null)return Reject("missing LocalLog callback");
      lock(verdicts)
      {
        if(verdicts.TryGetValue(method,out var result))return result;
        try
        {
          LocalLogObserverContract.Verify(method);
          verdicts.Add(method,true);
          ProcessHookLifecycle.SafeInfo("[StarWarsOverhaul] LocalLog CombatStarted observer verified.");
          return true;
        }
        catch(Exception error)
        {
          verdicts[method]=false;
          return Reject("LocalLog CombatStarted: "+error.GetBaseException().Message);
        }
      }
    }
  }
}
