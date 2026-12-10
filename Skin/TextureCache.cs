using System.Collections.Generic;
using UnityEngine;

namespace BepInEx_CustomKnight {
/// <summary>
/// Translation of Skin\Base\TextureCache.cs: reduces disk reads when switching skins
/// back and forth. Also gives the translation the texture lifetime management that
/// SpriteLoader.DestroyObjects provided.
/// </summary>
internal class TextureCache {
  internal static Dictionary<string, Dictionary<string, CustomKnightTexture>> skinTextureCache =
      new Dictionary<string, Dictionary<string, CustomKnightTexture>>();

  internal static List<string> recentSkins = new List<string>();

  internal static void setSkinTextureCache(string skin, string filename,
                                           CustomKnightTexture texture) {
    if (!skinTextureCache.ContainsKey(skin)) {
      skinTextureCache[skin] = new Dictionary<string, CustomKnightTexture>();
    }

    skinTextureCache[skin][filename] = texture;
  }

  internal static void clearSkinTextureCache(string skin) {
    Dictionary<string, CustomKnightTexture> cached;
    if (!skinTextureCache.TryGetValue(skin, out cached)) {
      return;
    }

    foreach (var kvp in cached) {
      if (kvp.Value?.tex != null) {
        Object.Destroy(kvp.Value.tex);
      }
    }

    skinTextureCache.Remove(skin);
  }

  internal static void trimTextureCache() {
    var max = CustomKnightHost.GlobalSettings.MaxSkinCache;
    if (recentSkins.Count > max) {
      recentSkins = recentSkins.GetRange(recentSkins.Count - max, max);
    }

    var toClear = new List<string>();
    foreach (var kvp in skinTextureCache) {
      if (!recentSkins.Contains(kvp.Key)) {
        toClear.Add(kvp.Key);
      }
    }

    foreach (var x in toClear) {
      clearSkinTextureCache(x);
    }
  }

  internal static void clearAllTextureCache() {
    var toClear = new List<string>();
    foreach (var kvp in skinTextureCache) {
      toClear.Add(kvp.Key);
    }

    foreach (var x in toClear) {
      clearSkinTextureCache(x);
    }
  }
}
}
