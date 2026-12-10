using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Satchel {
/// <summary>
/// Texture2D extension methods the original mod calls from Satchel: Flip,
/// GetCropped, isReadable, and the (width, height, colour) overload of
/// createTextureOfColor.
/// </summary>
internal static class TextureExtensions {
  /// <summary>True when the texture has a CPU-side copy.</summary>
  internal static bool isReadable(this Texture2D texture) {
    if (texture == null) {
      return false;
    }

    try {
      texture.GetPixel(0, 0);
      return true;
    } catch (System.Exception) {
      return false;
    }
  }

  /// <summary>
  /// Mirrors the texture like Satchel v0.9.1 does. Note the original's second
  /// (vertical) loop overwrites the whole destination texture and samples the
  /// ORIGINAL, so Flip(true, true) is effectively vertical-only; SaveHud's crop
  /// constants were calibrated against exactly that behaviour, so this must not
  /// be "fixed" into a real 180° rotation.
  /// </summary>
  internal static Texture2D Flip(this Texture2D source, bool flipH, bool flipV) {
    if (source == null || (!flipH && !flipV)) {
      return source;
    }

    var readable = source.isReadable() ? source : TextureUtils.duplicateTexture(source);
    if (readable == null) {
      return source;
    }

    var width = readable.width;
    var height = readable.height;
    var pixels = readable.GetPixels32();
    var flipped = new Color32[pixels.Length];
    if (flipH) {
      for (var y = 0; y < height; y++) {
        for (var x = 0; x < width; x++) {
          flipped[y * width + (width - 1 - x)] = pixels[y * width + x];
        }
      }
    }

    if (flipV) {
      for (var y = 0; y < height; y++) {
        for (var x = 0; x < width; x++) {
          flipped[(height - 1 - y) * width + x] = pixels[y * width + x];
        }
      }
    }

    var result = new Texture2D(width, height, TextureFormat.RGBA32, false);
    result.SetPixels32(flipped);
    result.Apply(false, false);
    return result;
  }

  /// <summary>Returns the pixels inside <paramref name="rect"/> as a new texture.</summary>
  internal static Texture2D GetCropped(this Texture2D source, Rect rect) {
    if (source == null) {
      return null;
    }

    var readable = source.isReadable() ? source : TextureUtils.duplicateTexture(source);
    if (readable == null) {
      return null;
    }

    var x = Mathf.FloorToInt(rect.x);
    var y = Mathf.FloorToInt(rect.y);
    var width = Mathf.FloorToInt(rect.width);
    var height = Mathf.FloorToInt(rect.height);
    if (width <= 0 || height <= 0) {
      return null;
    }

    var pixels = readable.GetPixels(x, y, width, height);
    var result = new Texture2D(width, height, TextureFormat.RGBA32, false);
    result.SetPixels(pixels);
    result.Apply(false, false);
    return result;
  }
}

/// <summary>
/// Additional TextureUtils overloads used by the morph subsystem.
/// </summary>
internal static class TextureUtilsExtras {
  /// <summary>Creates a solid-colour texture of the given size.</summary>
  internal static Texture2D createTextureOfColor(int width, int height, Color32 color) {
    var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
    var pixels = new Color32[width * height];
    for (var i = 0; i < pixels.Length; i++) {
      pixels[i] = color;
    }

    texture.SetPixels32(pixels);
    texture.Apply(false, false);
    return texture;
  }
}
}
