using System;
using System.IO;
using System.Threading;
using Game.Data.Factions;
using Game.Input;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore;
using Object=UnityEngine.Object;

namespace Game.Systems.StarWarsOverhaul
{
  // TMP retains named assets until process exit. Never reference a world atlas,
  // faction instance or UI object from this asset.
  internal static class InlineSheet
  {
    const int Size=128, Pitch=160, Pad=16;
    const HideFlags Lifetime=HideFlags.HideAndDontSave;
    static TMP_SpriteAsset sheet;
    static Material material;
    static Texture2D texture;
    static int key, thread;
    static bool attempted,ready,reported;

    static bool Stop(string reason)
    {
      ready=false;
      if(!reported) {
        reported=true;
        ProcessHookLifecycle.SafeWarn("[StarWarsOverhaul] Inline faction sprites unavailable, keeping native symbols: "+reason);
      }
      return false;
    }

    static bool Registered() =>
      sheet!=null && material!=null && texture!=null && sheet.material==material &&
      sheet.spriteSheet==texture && material.mainTexture==texture &&
      MaterialReferenceManager.TryGetSpriteAsset(key,out var s) && s==sheet &&
      MaterialReferenceManager.TryGetMaterial(key,out var m) && m==material;

    static bool Resolved(int i)
    {
      string name="Faction_"+HoverLayout.Ids[i];
      return sheet.GetSpriteIndexFromName(name)==i && sheet.spriteCharacterTable[i].name==name &&
        sheet.spriteCharacterTable[i].glyph==sheet.spriteGlyphTable[i];
    }

    internal static bool Prepare()
    {
      if(attempted && !ready) return false;
      try {
        if(attempted) {
          if(thread!=Thread.CurrentThread.ManagedThreadId || !Registered()) return Stop("registration lost");
          for(int i=0;i<HoverLayout.Ids.Length;i++) if(!Resolved(i)) return Stop("invalid glyph");
          return true;
        }
        attempted=true;
        thread=Thread.CurrentThread.ManagedThreadId;
        key=TMP_TextUtilities.GetHashCode(InlineTags.Asset);
        if(MaterialReferenceManager.TryGetSpriteAsset(key,out _) ||
           MaterialReferenceManager.TryGetMaterial(key,out _)) return Stop("name collision");
        var template=Resources.Load<TMP_SpriteAsset>("Sprite Assets/Glyphs_IconsColor");
        if(template==null || template.material==null) return Stop("missing TMP template");
        // Cloning inherits Core's face metrics, shader and TMP serialization version.
        sheet=Object.Instantiate(template);
        sheet.hideFlags=Lifetime;
        sheet.name=InlineTags.Asset;
        sheet.hashCode=key;
        sheet.spriteGlyphTable.Clear();
        sheet.spriteCharacterTable.Clear();
        sheet.fallbackSpriteAssets=null;
        texture=new Texture2D(Pitch*4,Pitch*2,TextureFormat.RGBA32,true) {
          name=InlineTags.Asset, hideFlags=Lifetime, wrapMode=TextureWrapMode.Clamp,
          filterMode=FilterMode.Trilinear
        };
        texture.SetPixels32(new Color32[texture.width*texture.height]);
        for(int i=0;i<HoverLayout.Ids.Length;i++) Add(i);
        texture.Apply(true,true);
        sheet.spriteSheet=texture;
        material=new Material(template.material) {name=InlineTags.Asset,hideFlags=Lifetime,mainTexture=texture};
        sheet.material=material;
        sheet.materialHashCode=key;
        sheet.UpdateLookupTables();
        for(int i=0;i<HoverLayout.Ids.Length;i++)
          if(!Resolved(i)) throw new InvalidDataException(HoverLayout.Ids[i]);
        // The manager has no removal API. Treat even partial registration as retained.
        MaterialReferenceManager.AddSpriteAsset(key,sheet);
        if(!Registered()) return Stop("registration mismatch");
        ready=true;
        ProcessHookLifecycle.SafeInfo("[StarWarsOverhaul] Seven inline faction sprites registered.");
        return true;
      } catch(Exception e) {
        if(sheet!=null && (!MaterialReferenceManager.TryGetSpriteAsset(key,out var owner) || owner!=sheet)) {
          Object.Destroy(sheet);
          if(material!=null) Object.Destroy(material);
          if(texture!=null) Object.Destroy(texture);
        }
        return Stop(e.GetBaseException().Message);
      }
    }

    static void Add(int i)
    {
      string id=HoverLayout.Ids[i];
      int x=Pitch*(i%4)+Pad,y=Pitch*(i/4)+Pad;
      using(var file=typeof(InlineSheet).Assembly.GetManifestResourceStream("SWO.Inline."+id+".png"))
      {
        if(file==null) throw new InvalidDataException("missing "+id);
        using(var reader=new BinaryReader(file)) {
          var tile=new Texture2D(2,2,TextureFormat.RGBA32,false);
          try {
            if(!ImageConversion.LoadImage(tile,reader.ReadBytes(checked((int)file.Length)),false) ||
              tile.width!=Size || tile.height!=Size) throw new InvalidDataException("invalid "+id);
            texture.SetPixels32(x,y,Size,Size,tile.GetPixels32());
          } finally { Object.Destroy(tile); }
        }
      }
      var glyph=new TMP_SpriteGlyph((uint)i,new GlyphMetrics(Size,Size,0,112,152),
        new GlyphRect(x,y,Size,Size),1f,0);
      sheet.spriteGlyphTable.Add(glyph);
      sheet.spriteCharacterTable.Add(new TMP_SpriteCharacter(0xFFFE,sheet,glyph) {name="Faction_"+id});
    }

    internal static string Replace(FactionDef faction,string original)
    {
      if(Thread.CurrentThread.ManagedThreadId!=thread || !ready || faction==null ||
         faction.IsPlayer || faction.IsInternal) return original;
      int i=Array.IndexOf(HoverLayout.Ids,faction.Id);
      if(i<0) return original;
      try {
        if(!Registered() || !Resolved(i)) { Stop("sprite lookup lost"); return original; }
        // Read Core's existing separator only. Do not use it to construct new UI.
#pragma warning disable CS0618
        return InlineTags.Apply(faction.Id,original,GlyphMap.BRHR,true);
#pragma warning restore CS0618
      } catch(Exception e) { Stop(e.GetBaseException().Message); return original; }
    }
  }
}
