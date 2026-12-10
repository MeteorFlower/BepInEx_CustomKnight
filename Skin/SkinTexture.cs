using System.Collections.Generic;
using UnityEngine;

namespace BepInEx_CustomKnight {
/// <summary>
/// Single entry point through which every skinable texture passes before it is
/// written to a material or sprite.
///
/// The current build repacked three tk2d collections, so a skin authored for
/// the older layout is re-laid out here. The skinable classes cannot do this
/// themselves: Skinable_Tk2d only writes material.mainTexture and does not
/// know which sprite collection the material belongs to.
/// </summary>
internal static class SkinTexture {
  private static readonly Dictionary<string, Texture2D> SwapTextures =
      new Dictionary<string, Texture2D>();

  /// <summary>
  /// Re-lays a swap texture onto the current packing of the collection it is
  /// applied to. Global swap files are named after old-layout hashes, so their
  /// atlases are old-layout as well; Dialogue Cln, HUD Cln and Compass Icon Cln
  /// were repacked in the current build. Returns the original texture when no
  /// relayout is needed. Cached per swap texture and collection; release with
  /// ClearSwapTextures.
  /// </summary>
  internal static Texture2D ResolveSwapFor(Texture2D swap, tk2dSpriteCollectionData collection) {
    if (swap == null || collection == null) {
      return swap;
    }

    var current = SkinManager.CurrentSkin as ISupportsConfig;
    if (current != null && current.GetConfig().isNewSprite) {
      return swap;
    }

    var key = swap.GetInstanceID() + "|" + collection.name;
    Texture2D cached;
    if (SwapTextures.TryGetValue(key, out cached) && cached != null) {
      return cached;
    }

    var readable = swap;
    Texture2D duplicate = null;
    if (!Satchel.TextureUtils.IsReadable(swap)) {
      duplicate = Satchel.TextureUtils.duplicateTexture(swap);
      if (duplicate == null) {
        return swap;
      }

      readable = duplicate;
    }

    var remapped = AtlasRemap.Relayout(readable, collection);
    if (duplicate != null) {
      UnityEngine.Object.Destroy(duplicate);
    }

    if (remapped == null) {
      return swap;
    }

    SwapTextures[key] = remapped;
    return remapped;
  }

  internal static void ClearSwapTextures() {
    foreach (var texture in SwapTextures.Values) {
      if (texture != null) {
        UnityEngine.Object.Destroy(texture);
      }
    }

    SwapTextures.Clear();
  }

  /// <summary>
  /// Re-lays <paramref name="skin"/> onto the current packing of
  /// <paramref name="collection"/>, or returns it unchanged when that
  /// collection did not change between game versions.
  /// </summary>
  internal static Texture2D ResolveFor(Texture2D skin, tk2dSpriteCollectionData collection) {
    if (skin == null || collection == null) {
      return skin;
    }

    var current = SkinManager.CurrentSkin as ISupportsConfig;
    if (current != null && current.GetConfig().isNewSprite) {
      return skin;
    }

    return AtlasRemap.Relayout(skin, collection) ?? skin;
  }

  /// <summary>
  /// Returns the tk2d collection whose sprites <paramref name="skinableName"/>
  /// feeds, or null when that skinable's collection never repacked.
  ///
  /// Only the skinables that write a whole collection-backed atlas need an
  /// entry here; everything else returns null and is applied untouched.
  /// </summary>
  internal static tk2dSpriteCollectionData CollectionFor(string skinableName) {
    switch (skinableName) {
      // Hud writes the "Health 1" material; that sprite lives in HUD Cln.
      case "Hud":
        return HealthSprite()?.Collection;
      // Compass draws through GameMap.compassIcon, from Compass Icon Cln.
      case "Compass":
        return GameManager.instance?.gameMap?.GetComponent<GameMap>()
            ?.compassIcon?.GetComponent<tk2dSprite>()
            ?.Collection;
      default:
        return null;
    }
  }

  private static tk2dSprite HealthSprite() {
    var canvas = GameCameras.instance?.hudCanvas;
    if (canvas == null) {
      return null;
    }

    foreach (var sprite in canvas.GetComponentsInChildren<tk2dSprite>()) {
      if (sprite.name == "Health 1") {
        return sprite;
      }
    }

    return null;
  }
}
}
