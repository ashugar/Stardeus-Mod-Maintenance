using System;
using System.Collections.Generic;

namespace Game.Systems.StarWarsOverhaul
{
  // Pure rules shared by the actual hooks and isolated regression fixtures.
  public static class RancorHabitatPolicy
  {
    public static bool NativeDamage(bool restricted,bool targetIsPet,bool policyAllowed)=>!restricted || (!targetIsPet && policyAllowed);
    public static bool LargeEnough(int count)=>count>=64;
    public static bool Local(int x,int y,int currentX,int currentY,int anchorX,int anchorY,bool sameEnclosedArea)
      =>sameEnclosedArea && Math.Abs(x-anchorX)<=2 && Math.Abs(y-anchorY)<=2 && Math.Abs(currentX-anchorX)<=2 && Math.Abs(currentY-anchorY)<=2;
    public static bool Accepted(float before,float after,int stackBefore,int stackAfter,int taken,bool ambiguous,bool exception)
      =>!exception && !ambiguous && taken>0 && stackBefore-stackAfter==taken && Math.Abs(after-before-taken)<.001f;
    public static bool Peek(IList<int> path,int pathIdx,bool initial,int current,Func<int,int?> teleporter,Func<int,bool> allowed)
    {
      int i=initial?1:pathIdx;
      if(i>=path.Count) return true;
      int candidate=path[i],j=i+1; int? exit=null; bool teleport=false;
      if(initial) {
        exit=teleporter(current);
        if(exit.HasValue) { candidate=path[0]; j=1; teleport=path.Count>j && path[j]==exit.Value; }
        else if(teleporter(candidate).HasValue) { candidate=path[0]; j=1; }
      } else { exit=teleporter(candidate); teleport=exit.HasValue && path.Count>j && path[j]==exit.Value; }
      return allowed(current) && allowed(candidate) && (!teleport || allowed(exit.Value));
    }
  }
}
