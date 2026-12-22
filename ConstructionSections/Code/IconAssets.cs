using System;
using System.Collections.Generic;
using Game.Data;
using UnityEngine;

namespace Game.Systems.ConstructionSections
{
  internal sealed class IconAssets
  {
    private readonly Dictionary<(string, string), Texture2D> cache = new();
    private int artRequests;
    private bool full, artFull;

    internal static Texture2D Resolve(GameState state, IconSpec spec) =>
      spec == null ? null : BuildMenuSectionsSys.AssetsFor(state)?.Get(spec);

    private static string Root(string owner)
    {
      string root = null;
      foreach (var mod in The.ModLoader.LoadedMods)
      {
        if (mod == null || !mod.IsEnabled || mod.IsDevDisabled || mod.IsRuntimeBroken ||
            string.IsNullOrEmpty(mod.Id) || mod.Id == "Core")
          continue;
        if (mod.Id != owner && (mod.SteamWorkshopId <= 0 || mod.Id != owner + "_" + mod.SteamWorkshopId))
          continue;
        if (root != null)
          return null;
        root = mod.FullPath;
      }
      return root;
    }

    internal Texture2D Get(IconSpec spec, bool artwork = false)
    {
      var key = (spec.Owner, spec.Path);
      if (cache.TryGetValue(key, out var found))
        return found;
      // One shared object per owner/path, with a separate allowance for artwork.
      if (!HeaderArtLayout.CanCache(artwork, cache.Count, artRequests))
      {
        if (artwork && !artFull)
          ProcessHookLifecycle.Event("Artwork", "World artwork limit reached. Using plain headings.", true);
        if (!artwork && !full)
          ProcessHookLifecycle.Event("Icons", "World icon limit reached. Using text.", true);
        if (artwork)
          artFull = true;
        else
          full = true;
        return null;
      }
      if (artwork)
        artRequests++;
      cache.Add(key, null);
      Texture2D texture = null;
      try
      {
        var data = spec.Read(Root(spec.Owner));
        if (data != null)
        {
          texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
          if (ImageConversion.LoadImage(texture, data, true))
          {
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            cache[key] = texture;
            return texture;
          }
        }
      }
      catch (Exception) { /* Do not expose local file paths in diagnostics. */ }
      if (texture != null)
        UnityEngine.Object.Destroy(texture);
      if (artwork)
        ProcessHookLifecycle.Event("Artwork", "Unavailable background #" + artRequests + ". Using a plain heading.", true);
      else
        ProcessHookLifecycle.Event("Icons", "Unavailable icon #" + cache.Count + ". Using text.", true);
      return null;
    }

    internal void Clear()
    {
      foreach (var texture in cache.Values)
        if (texture != null)
          UnityEngine.Object.Destroy(texture);
      cache.Clear();
      artRequests = 0;
      full = artFull = false;
    }
  }
}
