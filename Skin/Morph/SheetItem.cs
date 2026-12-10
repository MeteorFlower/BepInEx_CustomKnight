using System;
using System.Collections.Generic;
using System.IO;
using Satchel;
using UnityEngine;

namespace BepInEx_CustomKnight {
/// <summary>
/// Translation of Skin\Morph\SheetItem.cs: one generated sheet (save-slot HUD pieces,
/// area backgrounds) with the texture operations the morph subsystem needs.
/// </summary>
internal class SheetItem {
  public string path;
  public Rect size;
  public Sprite sprite;
  public Texture2D texture;
  public Vector2 pivot = new Vector2(0.5f, 0.5f);
  private Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
  private static List<SheetItem> instances = new List<SheetItem>();

  public static Texture2D ScaleTexture(Texture2D source, int targetWidth, int targetHeight) {
    var result = new Texture2D(targetWidth, targetHeight, source.format, true);
    var rpixels = result.GetPixels(0);
    var incX = 1.0f / targetWidth;
    var incY = 1.0f / targetHeight;
    for (var px = 0; px < rpixels.Length; px++) {
      rpixels[px] = source.GetPixelBilinear(incX * (px % targetWidth),
                                            incY * Mathf.Floor((float)px / targetWidth));
    }

    result.SetPixels(rpixels, 0);
    result.Apply();
    return result;
  }

  public Texture2D GetRegion(Texture2D original, Rect region) {
    var maxW = (int)Math.Max(size.width, region.width);
    var maxH = (int)Math.Max(size.height, region.height);
    var outTex = TextureUtilsExtras.createTextureOfColor(maxW, maxH, new Color32(0, 0, 0, 0));

    var xPadding = (int)((maxW - region.width) * pivot.x);
    var yPadding = (int)((maxH - region.height) * pivot.y);
    original.Apply();

    for (var i = (int)region.xMin; i < (int)region.xMax; i++) {
      for (var j = (int)region.yMin; j < (int)region.yMax; j++) {
        var c = original.GetPixel(i, j);
        var fx = xPadding + i - (int)region.xMin;
        var fy = yPadding + j - (int)region.yMin;
        outTex.SetPixel(fx, fy, c);
      }
    }

    outTex.Apply();
    return outTex;
  }

  public void rotateTexture(bool clockwise) {
    var original = texture.GetPixels32();
    var rotated = new Color32[original.Length];
    var w = texture.width;
    var h = texture.height;

    for (var j = 0; j < h; ++j) {
      for (var i = 0; i < w; ++i) {
        var iRotated = (i + 1) * h - j - 1;
        var iOriginal = clockwise ? original.Length - 1 - (j * w + i) : j * w + i;
        rotated[iRotated] = original[iOriginal];
      }
    }

    var rotatedTexture = new Texture2D(h, w);
    rotatedTexture.SetPixels32(rotated);
    rotatedTexture.Apply();
    texture = rotatedTexture;
  }

  public SheetItem(string path, float width, float height) {
    this.path = path;
    size = new Rect(new Vector2(0, 0), new Vector2(width, height));
    instances.Add(this);
  }

  public static void PreloadForSkin(ISelectableSkin skin) {
    foreach (var i in instances) {
      i.GetSpriteForSkin(skin);
    }
  }

  public void useImage(Texture2D origTex, float x, float y, float width, float height,
                       bool flipH = false, bool flipV = false) {
    var region = new Rect(new Vector2(x, y), new Vector2(width, height));
    if (flipH || flipV) {
      texture = origTex.Flip(flipH, flipV);
    } else {
      texture = origTex;
    }

    texture = GetRegion(texture, region);
    sprite = Sprite.Create(texture, size, pivot);
  }

  public void CorrectScale(float scale = 1f, int removePad = 0) {
    if (size.width != texture.width || size.height != texture.height || scale != 1f) {
      var aspectRatio = texture.width / (float)texture.height;
      var newWidth = size.height * aspectRatio;
      var newHeight = size.height;
      if (newWidth > size.width) {
        newWidth = size.width;
        newHeight = size.width / aspectRatio;
      }

      texture = ScaleTexture(texture, (int)(newWidth * scale), (int)(newHeight * scale));
      texture = GetRegion(texture, new Rect(new Vector2(removePad, removePad),
                                            new Vector2(texture.width - 2 * removePad,
                                                        texture.height - 2 * removePad)));
    }
  }

  public static Texture2D Overlay(Texture2D basetex, Texture2D overlaytex, int x, int y) {
    var xPadding = x - overlaytex.width / 2;
    var yPadding = y - overlaytex.height / 2;
    for (var i = 0; i < overlaytex.width; i++) {
      for (var j = 0; j < overlaytex.height; j++) {
        var c = overlaytex.GetPixel(i, j);
        var co = basetex.GetPixel(xPadding + i, yPadding + j);
        c.r = c.r * c.a + co.r * (1 - c.a);
        c.g = c.g * c.a + co.g * (1 - c.a);
        c.b = c.b * c.a + co.b * (1 - c.a);
        c.a = c.a + co.a * (1 - c.a);
        basetex.SetPixel(xPadding + i, yPadding + j, c);
      }
    }

    basetex.Apply();
    return basetex;
  }

  public void Overlay(Texture2D overlaytex, int x, int y) {
    texture = Overlay(texture, overlaytex, x, y);
  }

  public Sprite GetSpriteForSkin(ISelectableSkin skin) {
    if (skin == null) {
      return null;
    }

    if (cache.TryGetValue(skin.GetId(), out var sprite)) {
      return sprite;
    }

    if (skin.Exists(path)) {
      var tex = skin.GetTexture(path);
      var pivot = new Vector2(0.5f, 0.5f);
      cache[skin.GetId()] = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), pivot);
      return cache[skin.GetId()];
    }

    return null;
  }

  public bool Exists(ISelectableSkin skin) {
    if (skin == null) {
      return false;
    }

    var result = skin.Exists(path);
    if (!result) {
      CustomKnightHost.Log($"Missing {path} in skin {skin.GetName()}");
    }

    return result;
  }

  public void Save(ISelectableSkin skin) {
    var skinDir = Path.Combine(SkinManager.SKINS_FOLDER, skin.GetId());
    var filepath = Path.Combine(skinDir, path);
    IoUtils.EnsureDirectory(Path.GetDirectoryName(filepath));
    if (texture == null && sprite != null) {
      texture = SpriteUtils.ExtractTextureFromSprite(sprite);
    }

    TextureUtils.WriteTextureToFile(texture, filepath);
  }

  public void ClearCache() {
    cache = new Dictionary<string, Sprite>();
  }
}
}
