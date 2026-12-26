using System;

namespace Game.Systems.StarWarsOverhaul
{
  // Reference identity matters for pooled icons and refreshed map tooltips.
  internal sealed class HoverDelay
  {
    object image, sprite, context;
    double since;
    internal void Clear() { image=sprite=context=null; }
    internal bool Ready(object next, object art, object scope, double now)
    {
      if(next==null || art==null || scope==null || double.IsNaN(now) || double.IsInfinity(now))
      { Clear(); return false; }
      if(!ReferenceEquals(image,next) || !ReferenceEquals(sprite,art) ||
         !ReferenceEquals(context,scope) || now<since)
      { image=next; sprite=art; context=scope; since=now; return false; }
      return now-since>=0.25;
    }
  }

  internal static class HoverLayout
  {
    internal const int Size=128, Width=168, Height=184, Gap=8;
    internal static readonly string[] Ids={"Adventurer","Capitalist","OldEarth","Pirate","Scavenger","Sentinel","Virus"};
    internal static readonly string[] Paths=Array.ConvertAll(Ids,id=>"Icons/Faction/"+id);
    internal static bool Matches(string id,string path)
    {
      for(int i=0;i<Ids.Length;i++) if(Ids[i]==id) return path==Paths[i];
      return false;
    }
    static float Limit(float v,float max) => Math.Max(Gap,Math.Min(v,max-Gap));

    // All coordinates in root canvas units, origin bottom left. Never cover
    // the hovered icon or the live tooltip, even when it changes size.
    internal static bool Place(float w,float h,float left,float bottom,float right,float top,
      float mouseX,float mouseY,out float x,out float y)
    {
      x=y=0;
      if(!(w>=Width+2*Gap && h>=Height+2*Gap && right>=left && top>=bottom &&
          mouseX>=0 && mouseX<=w && mouseY>=0 && mouseY<=h)) return false;
      x=Limit(mouseX-Width/2,w-Width);
      y=Limit(mouseY-Height/2,h-Height);
      if(right+Width+2*Gap<=w) x=right+Gap;
      else if(left>=Width+2*Gap) x=left-Width-Gap;
      else if(top+Height+2*Gap<=h) y=top+Gap;
      else if(bottom>=Height+2*Gap) y=bottom-Height-Gap;
      else return false;
      return true;
    }
  }
}
