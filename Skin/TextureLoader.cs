using System;
using UnityEngine;

namespace BepInEx_CustomKnight {
internal static class TextureLoader {
  internal static Texture2D Load(byte[] bytes, string name) {
    try {
      var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
      if (!LoadImage(texture, bytes)) {
        // Original StaticSkin/Satchel ignore LoadImage's return value and keep
        // the (uninitialized) 2×2 texture; keep that so a corrupt PNG behaves
        // exactly like the original rather than turning into a null texture.
        Plugin.Log.LogError($"[TextureLoader] LoadImage failed for '{name}'");
      }

      texture.name = "CKS_" + name;
      // Original StaticSkin.GetTexture creates the texture and calls
      // LoadImage without touching wrapMode/filterMode; keep the same
      // defaults so sampling matches the original mod.
      return texture;
    } catch (Exception e) {
      Plugin.Log.LogError($"[TextureLoader] '{name}': {e}");
      return null;
    }
  }

  /// <summary>
  /// Loads a Swap texture the way the original SwapManager does:
  ///   var texture = new Texture2D(2, 2);
  ///   texture.LoadImage(buffer.ToArray(), true);
  /// i.e. markNonReadable = true and the two-argument constructor's default
  /// mip-chain. Skin textures go through Load() instead, which mirrors
  /// StaticSkin.GetTexture's readable RGBA32/no-mip construction.
  /// </summary>
  internal static Texture2D LoadSwap(byte[] bytes) {
    try {
      var texture = new Texture2D(2, 2);
      if (!LoadImage(texture, bytes, markNonReadable: true)) {
        Plugin.Log.LogError("[TextureLoader] swap LoadImage failed");
      }

      return texture;
    } catch (Exception e) {
      Plugin.Log.LogError("[TextureLoader.LoadSwap] " + e);
      return null;
    }
  }

  internal static Sprite CreateSprite(Texture2D texture, Sprite template) {
    if (texture == null) {
      return null;
    }

    var pixelsPerUnit = template != null ? template.pixelsPerUnit : 100f;
    return Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height),
                         new Vector2(0.5f, 0.5f), pixelsPerUnit);
  }

  private static bool LoadImage(Texture2D texture, byte[] bytes, bool markNonReadable = false) {
    try {
      // The byte[] overload of ImageConversion.LoadImage exists, but calling
      // the extension directly makes the compiler resolve a ReadOnlySpan
      // overload that net48 does not define. Invoke the byte[] overload
      // through reflection instead.
      var type = Type.GetType("UnityEngine.ImageConversion, UnityEngine.ImageConversionModule");
      if (type == null) {
        try {
          type = System.Reflection.Assembly.Load("UnityEngine.ImageConversionModule")
                     ?.GetType("UnityEngine.ImageConversion");
        } catch (Exception e) {
          Plugin.Log.LogWarning("[TextureLoader] Assembly.Load(ImageConversionModule) failed: " +
                                e.Message);
        }
      }

      if (type == null) {
        Plugin.Log.LogError("[TextureLoader] UnityEngine.ImageConversion type not found");
        return false;
      }

      var method = markNonReadable
                       ? type.GetMethod("LoadImage",
                                        new[] { typeof(Texture2D), typeof(byte[]), typeof(bool) })
                       : null;
      if (method == null) {
        // Fall back to the readable overload when the 3-argument one is absent.
        if (markNonReadable) {
          Plugin.Log.LogWarning("[TextureLoader] LoadImage(Texture2D, byte[], bool) not found; " +
                                "falling back to the readable overload");
        }

        method = type.GetMethod("LoadImage", new[] { typeof(Texture2D), typeof(byte[]) });
        markNonReadable = false;
      }

      if (method == null) {
        Plugin.Log.LogError("[TextureLoader] LoadImage overload not found");
        return false;
      }

      return (bool)method.Invoke(null, markNonReadable ? new object[] { texture, bytes, true }
                                                       : new object[] { texture, bytes });
    } catch (Exception e) {
      Plugin.Log.LogError("[TextureLoader.LoadImage] " + e);
      return false;
    }
  }
}
}
