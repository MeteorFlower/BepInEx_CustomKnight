using System;
using UnityEngine;

namespace BepInEx_CustomKnight {
internal sealed class Tk2dSurface {
  internal tk2dSpriteCollectionData Collection;
  internal tk2dSpriteDefinition Definition;
  // The single material the original mod writes: definition.material.
  internal Material Material;
}

internal static class MaterialUtil {
  /// <summary>
  /// Mirrors the original Knight/Sprint/Unn/Shade lookups:
  /// frames[0].spriteCollection.spriteDefinitions[0].material.
  /// </summary>
  internal static Tk2dSurface FromClip(tk2dSpriteAnimator animator, string clipName) {
    if (animator == null) {
      return null;
    }

    var clip = animator.GetClipByName(clipName);
    if (clip == null || clip.frames == null || clip.frames.Length == 0) {
      return null;
    }

    var frame = clip.frames[0];
    var collection = frame.spriteCollection;
    if (collection == null || collection.spriteDefinitions == null ||
        collection.spriteDefinitions.Length == 0) {
      return null;
    }

    var definition = collection.spriteDefinitions[0];
    if (definition == null) {
      return null;
    }

    return new Tk2dSurface { Collection = collection, Definition = definition,
                             Material = definition.material };
  }

  /// <summary>
  /// Mirrors the original GetCurrentSpriteDef().material used by Hud, Liquid,
  /// Compass, Baldur, and the spell-focus skinables.
  /// </summary>
  internal static Tk2dSurface FromSprite(tk2dSprite sprite) {
    if (sprite == null) {
      return null;
    }

    try {
      var definition = sprite.GetCurrentSpriteDef();
      if (definition != null && definition.material != null) {
        return new Tk2dSurface { Collection = sprite.Collection, Definition = definition,
                                 Material = definition.material };
      }
    } catch (Exception e) {
      Plugin.Log.LogError("[MaterialUtil.FromSprite] " + e);
    }

    return null;
  }

  /// <summary>
  /// Original semantics: a skinable holds exactly one material and writes
  /// only its mainTexture.
  /// </summary>
  internal static void Apply(Tk2dSurface surface, Texture texture) {
    if (surface?.Material == null || texture == null) {
      return;
    }

    surface.Material.mainTexture = texture;
  }

  internal static void Restore(Tk2dSurface surface, Texture defaultTexture) {
    if (surface?.Material == null) {
      return;
    }

    surface.Material.mainTexture = defaultTexture;
  }

  internal static string Describe(Tk2dSurface surface) {
    if (surface == null) {
      return "null";
    }

    var collection = surface.Collection != null ? surface.Collection.name : "null";
    var material = surface.Material != null ? surface.Material.name : "null";
    var texture = surface.Material != null ? surface.Material.mainTexture : null;
    var textureInfo = texture != null ? $"{texture.name} {texture.width}x{texture.height}" : "null";
    return $"collection='{collection}' material='{material}' tex={textureInfo}";
  }
}
}
