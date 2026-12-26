using System;

namespace Game.Systems.StarWarsOverhaul
{
  internal static class InlineTags
  {
    internal const string Asset="SWO_Factions_3847884315";
    static readonly string[] native=Array.ConvertAll(HoverLayout.Ids,
      id=>"<sprite=\"Glyphs_IconsColor\" name=\"Faction_"+id+"\">");
    static readonly string[] custom=Array.ConvertAll(HoverLayout.Ids,
      id=>"<sprite=\""+Asset+"\" name=\"Faction_"+id+"\">");

    internal static string Apply(string id,string text,string separator,bool ready)
    {
      if(!ready || string.IsNullOrEmpty(text) || string.IsNullOrEmpty(separator)) return text;
      int index=Array.IndexOf(HoverLayout.Ids,id);
      if(index<0) return text;
      int split=text.LastIndexOf(separator,StringComparison.Ordinal);
      if(split<0) return text;
      int start=split+separator.Length;
      int at=text.IndexOf(native[index],start,StringComparison.Ordinal);
      if(at<0 || text.IndexOf("<sprite",start,StringComparison.OrdinalIgnoreCase)!=at ||
         text.IndexOf("<sprite",at+native[index].Length,StringComparison.OrdinalIgnoreCase)>=0) return text;
      return text.Substring(0,at)+custom[index]+text.Substring(at+native[index].Length);
    }
  }
}
