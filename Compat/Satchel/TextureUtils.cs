using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Satchel {
/// <summary>
/// Shim for Satchel.TextureUtils.
/// </summary>
public static class TextureUtils {
  /// <summary>
  /// True when the texture is readable (has a CPU-side copy).
  /// </summary>
  public static bool IsReadable(this Texture2D texture) {
    if (texture == null) {
      return false;
    }

    try {
      texture.GetPixel(0, 0);
      return true;
    } catch (Exception) {
      return false;
    }
  }

  /// <summary>
  /// Returns a read/write copy of the texture, going through a RenderTexture
  /// when the source was created without a CPU-side copy.
  /// </summary>
  public static Texture2D duplicateTexture(Texture2D source) {
    if (source == null) {
      return null;
    }

    // Satchel v0.9.1 always goes through a RenderTexture; there is no readable
    // fast path. Keep that exactly: a direct GetPixels32 copy produces a
    // different texture (mip flags, colour-space round trip), and the translation must
    // hash/serve the same pixels the original did.
    var renderTexture = RenderTexture.GetTemporary(
        source.width, source.height, 0, RenderTextureFormat.Default, RenderTextureReadWrite.Linear);
    Graphics.Blit(source, renderTexture);

    var previous = RenderTexture.active;
    RenderTexture.active = renderTexture;
    var copy = new Texture2D(source.width, source.height);
    copy.ReadPixels(new Rect(0, 0, renderTexture.width, renderTexture.height), 0, 0);
    copy.Apply();
    RenderTexture.active = previous;
    RenderTexture.ReleaseTemporary(renderTexture);
    return copy;
  }

  /// <summary>
  /// Satchel's original overload: <c>createTextureOfColor(width, height, color)</c>.
  /// </summary>
  public static Texture2D createTextureOfColor(int width, int height, Color color) {
    var texture = new Texture2D(width, height);
    for (var i = 0; i < width; i++) {
      for (var j = 0; j < height; j++) {
        texture.SetPixel(i, j, color);
      }
    }

    texture.Apply();
    return texture;
  }

  /// <summary>
  /// Creates a solid colour texture.
  /// </summary>
  public static Texture2D createTextureOfColor(Color color, int width = 1, int height = 1) {
    var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
    var pixels = new Color32[width * height];
    var color32 = (Color32)color;
    for (var i = 0; i < pixels.Length; i++) {
      pixels[i] = color32;
    }

    texture.SetPixels32(pixels);
    texture.Apply(false, false);
    return texture;
  }

  /// <summary>
  /// Writes the texture to disk as a PNG.
  /// </summary>
  public static void WriteTextureToFile(Texture2D texture, string path) {
    if (texture == null) {
      return;
    }

    Texture2D readable = null;
    try {
      // Satchel v0.9.1 always round-trips through a RenderTexture here, even
      // for readable sources; keep that so the PNG pixels match the original
      // mod's output in every colour space.
      readable = duplicateTexture(texture);
      if (readable == null) {
        return;
      }

      var bytes = ImageConversion.EncodeToPNG(readable);
      System.IO.File.WriteAllBytes(path, bytes);
    } catch (Exception e) {
      Modding.Logger.Log($"[TextureUtils.WriteTextureToFile] '{path}': {e.Message}");
    } finally {
      if (readable != null) {
        UnityEngine.Object.DestroyImmediate(readable);
      }
    }
  }
}

/// <summary>
/// Shim for Satchel.SpriteUtils.
/// </summary>
public static class SpriteUtils {
  private static void saveTriangle(bool[][] triangle, string spriteName, int num) {
    var outTex = new Texture2D(triangle[0].Length, triangle.Length);
    for (var x = 0; x < triangle[0].Length; x++) {
      for (var y = 0; y < triangle.Length; y++) {
        outTex.SetPixel(x, y, triangle[y][x] ? Color.white : Color.black);
      }
    }

    outTex.Apply();
    TextureUtils.WriteTextureToFile(
        outTex, $"{AssemblyUtils.getCurrentDirectory()}/{spriteName}-{num}.png");
    Texture2D.DestroyImmediate(outTex);
  }

  private static float CalcTriangleArea(Vector2Int a, Vector2Int b, Vector2Int c) {
    return Mathf.Abs(((a.x * (b.y - c.y)) + (b.x * (c.y - a.y)) + (c.x * (a.y - b.y))) / 2f);
  }

  /// <summary>
  /// Extract a packed Sprite as a Texture2D from its Atlas. Satchel v0.9.1's
  /// ExtractTextureFromSprite delegates to the legacy implementation (its
  /// shader version is marked buggy there as well).
  /// </summary>
  public static Texture2D ExtractTextureFromSprite(Sprite originalSprite,
                                                   bool saveTriangles = false) {
    return ExtractTextureFromSpriteLegacy(originalSprite, saveTriangles);
  }

  /// <summary>
  /// Translation of Satchel v0.9.1 SpriteUtils.ExtractTextureFromSpriteLegacy: build
  /// the triangle mask from the sprite UVs, copy the masked pixels, apply the
  /// packing rotation and pad the texture so the pivot lands at its centre.
  /// The triangle mask is required: a plain rect copy samples the wrong pixels
  /// for tightly packed sprites and produces differently sized outputs, which
  /// changes saved HUD sheets and hash cache entries.
  /// </summary>
  public static Texture2D ExtractTextureFromSpriteLegacy(Sprite originalSprite,
                                                         bool saveTriangles = false) {
    var originalSpriteRect = (originalSprite.texture.width, originalSprite.texture.height);
    var texUVs = new List<Vector2Int>();
    var triangles = new List<(Vector2Int, Vector2Int, Vector2Int)>();
    int i;
    bool[][] contents;
    float triangleArea;
    float pab, pbc, pac;
    Vector2Int p;
    int x, y;
    int minX, maxX, minY, maxY;
    int width, height;
    Texture2D origTex, outTex;
    Vector2 pivot;

    foreach (var item in originalSprite.uv) {
      texUVs.Add(new Vector2Int(Mathf.RoundToInt(item.x * (originalSpriteRect.width - 1)),
                                Mathf.RoundToInt(item.y * (originalSpriteRect.height - 1))));
    }
    for (i = 0; i < originalSprite.triangles.Length; i += 3) {
      triangles.Add((texUVs[originalSprite.triangles[i]], texUVs[originalSprite.triangles[i + 1]],
                     texUVs[originalSprite.triangles[i + 2]]));
    }

    minX = texUVs.Select(uv => uv.x).ToList().Min();
    maxX = texUVs.Select(uv => uv.x).ToList().Max();
    minY = texUVs.Select(uv => uv.y).ToList().Min();
    maxY = texUVs.Select(uv => uv.y).ToList().Max();
    width = maxX - minX + 1;
    height = maxY - minY + 1;

    contents = new bool [height][];
    for (i = 0; i < contents.Length; i++) {
      contents[i] = new bool[width];
    }
    foreach (var item in triangles) {
      triangleArea = CalcTriangleArea(item.Item1, item.Item2, item.Item3);
      for (x = 0; x < width; x++) {
        for (y = 0; y < height; y++) {
          p = new Vector2Int(minX + x, minY + y);
          pab = CalcTriangleArea(item.Item1, item.Item2, p);
          pbc = CalcTriangleArea(p, item.Item2, item.Item3);
          pac = CalcTriangleArea(item.Item1, p, item.Item3);
          if ((pab + pbc + pac) == triangleArea) {
            contents[y][x] = true;
          }
        }
      }
    }
    if (saveTriangles) {
      saveTriangle(contents, originalSprite.name, 1000000);
    }

    // Get the current sprite texture.
    origTex = TextureUtils.duplicateTexture(originalSprite.texture);
    var currentSpriteTexture = new Texture2D(width, height);
    for (x = 0; x < width; x++) {
      for (y = 0; y < height; y++) {
        if (contents[y][x]) {
          currentSpriteTexture.SetPixel(x, y, origTex.GetPixel(minX + x, minY + y));
        } else {
          currentSpriteTexture.SetPixel(x, y, new Color(0, 0, 0, 0));
        }
      }
    }
    Texture2D.DestroyImmediate(origTex);
    currentSpriteTexture.Apply();

    // Take care of rotations.
    var horizontal = false;
    var vertical = false;
    if (originalSprite.packed) {
      horizontal = originalSprite.packingRotation == SpritePackingRotation.FlipHorizontal ||
                   originalSprite.packingRotation == SpritePackingRotation.Rotate180;
      vertical = originalSprite.packingRotation == SpritePackingRotation.FlipVertical ||
                 originalSprite.packingRotation == SpritePackingRotation.Rotate180;
    }
    origTex = horizontal || vertical ? currentSpriteTexture.Flip(horizontal, vertical)
                                     : currentSpriteTexture;

    // Render on a new texture such that the pivot is always at (50%, 50%).
    pivot = originalSprite.pivot;

    var newSize = new Vector2Int(width, height);
    var pivotRatio = new Vector2(0, 0);
    pivotRatio.x = pivot.x / (float)newSize.x;
    pivotRatio.y = pivot.y / (float)newSize.y;

    var offset = new Vector2Int(0, 0);

    var deltaX = 0.5f - pivotRatio.x;
    var deltaY = 0.5f - pivotRatio.y;

    // If delta is < 0, add 2x pixels at the end; if > 0, add 2x at the start.

    if (deltaX > 0) {
      // Add at start.
      offset.x = (int)(2f * Mathf.Abs(deltaX) * width);
      newSize.x = (int)(width + offset.x);
    } else {
      // Add at end.
      offset.x = 0;
      newSize.x = (int)(width + (int)(2f * Mathf.Abs(deltaX) * width));
    }

    if (deltaY < 0) {
      // Y starts from the bottom in Unity; add at start.
      offset.y = (int)(2f * Mathf.Abs(deltaY) * height);
      newSize.y = (int)(height + offset.y);
    } else {
      // Add at end.
      offset.y = 0;
      newSize.y = (int)(height + (int)(2f * Mathf.Abs(deltaY) * height));
    }

    outTex = TextureUtils.createTextureOfColor(newSize.x, newSize.y, new Color(0, 0, 0, 0));
    for (x = 0; x < width; x++) {
      for (y = 0; y < height; y++) {
        outTex.SetPixel(offset.x + x, offset.y + y, origTex.GetPixel(x, y));
      }
    }
    outTex.Apply();

    Texture2D.DestroyImmediate(origTex);
    return outTex;
  }
}
}
