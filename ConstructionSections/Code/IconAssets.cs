using System;
using System.Collections.Generic;
using Game.Data;
using UnityEngine;

namespace Game.Systems.ConstructionSections
{
  internal sealed class IconAssets
  {
    private readonly Dictionary<(string, string), Texture2D> cache = new();
    private bool full;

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

    private Texture2D Get(IconSpec spec)
    {
      var key = (spec.Owner, spec.Path);
      if (cache.TryGetValue(key, out var found))
        return found;
      if (cache.Count >= 128)
      {
        if (!full)
          ProcessHookLifecycle.Event("Icons", "World icon limit reached. Using text.", true);
        full = true;
        return null;
      }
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
      ProcessHookLifecycle.Event("Icons", "Unavailable icon #" + cache.Count + ". Using text.", true);
      return null;
    }

    internal void Clear()
    {
      foreach (var texture in cache.Values)
        if (texture != null)
          UnityEngine.Object.Destroy(texture);
      cache.Clear();
      full = false;
    }
  }
}
