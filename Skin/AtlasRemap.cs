using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace BepInEx_CustomKnight {
/// <summary>
/// Re-lays a skin atlas from the older sprite packing (1.5.78.11833) into the
/// current build's packing. Only collections whose sprite UVs actually moved
/// are listed; everything else is left untouched.
///
/// The table is embedded into this assembly at compile time (see
/// BepInEx_CustomKnight.csproj / Data/atlas-remap.txt) and parsed once.
/// </summary>
internal static class AtlasRemap {
  private const string ResourceName = "BepInEx_CustomKnight.Data.atlas-remap.txt";

  internal sealed class SpriteMap {
    internal string Name;
    // (u_old, v_old) = M * (u_new, v_new, 1)
    internal float M00, M01, M02;
    internal float M10, M11, M12;
    // UV bbox this sprite occupied when the table was generated.
    // Used to detect a future repack of the live collection.
    internal float U0, V0, U1, V1;
  }

  internal sealed class CollectionMap {
    internal string Name;
    internal int OldWidth, OldHeight;
    internal int NewWidth, NewHeight;
    internal readonly Dictionary<string, SpriteMap> Sprites =
        new Dictionary<string, SpriteMap>(StringComparer.Ordinal);
  }

  private static Dictionary<string, CollectionMap> _collections;
  private static bool _loaded;

  internal static bool IsKnownCollection(string collectionName) {
    EnsureLoaded();
    return collectionName != null && _collections.ContainsKey(collectionName);
  }

  /// <summary>
  /// Returns a texture laid out for the current build, or null when the
  /// collection needs no relayout (or the skin is already on the new layout).
  /// </summary>
  internal static Texture2D Relayout(Texture2D skin, tk2dSpriteCollectionData collection) {
    if (skin == null || collection == null || collection.spriteDefinitions == null) {
      return null;
    }

    var map = Find(collection.name);
    if (map == null) {
      return null;
    }

    var width = skin.width;
    var height = skin.height;
    Color32[] source;
    try {
      source = skin.GetPixels32();
    } catch (Exception e) {
      Plugin.Log.LogError($"[AtlasRemap] cannot read '{skin.name}': {e.Message}");
      return null;
    }

    var output = new Color32[source.Length];
    Array.Copy(source, output, source.Length);

    var moved = 0;
    var drifted = 0;
    foreach (var definition in collection.spriteDefinitions) {
      if (definition == null || definition.uvs == null || definition.uvs.Length < 4) {
        continue;
      }

      SpriteMap spriteMap;
      if (!map.Sprites.TryGetValue(definition.name ?? string.Empty, out spriteMap)) {
        continue;
      }

      if (!BoundsMatch(definition.uvs, spriteMap)) {
        drifted++;
        continue;
      }

      if (Blit(source, output, width, height, definition.uvs, spriteMap)) {
        moved++;
      }
    }

    if (drifted > 0) {
      Plugin.Log.LogWarning(
          $"[AtlasRemap] '{collection.name}': {drifted} sprites no longer match the table's UVs; " +
          "the game was probably repacked again and the remap data needs regenerating. " +
          "Those sprites were left untouched.");
    }

    if (moved == 0) {
      return null;
    }

    var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
    texture.name = skin.name + "_" + Sanitize(collection.name);
    texture.wrapMode = skin.wrapMode;
    texture.filterMode = skin.filterMode;
    texture.SetPixels32(output);
    texture.Apply(false, false);

    Plugin.Log.LogInfo(
        $"[AtlasRemap] '{collection.name}': re-laid {moved} sprites ({width}x{height})");
    return texture;
  }

  private static bool BoundsMatch(Vector2[] uvs, SpriteMap map) {
    var minU = 1f;
    var minV = 1f;
    var maxU = 0f;
    var maxV = 0f;
    foreach (var uv in uvs) {
      if (uv.x < minU)
        minU = uv.x;
      if (uv.x > maxU)
        maxU = uv.x;
      if (uv.y < minV)
        minV = uv.y;
      if (uv.y > maxV)
        maxV = uv.y;
    }

    const float tolerance = 1f / 1024f;
    return Mathf.Abs(minU - map.U0) <= tolerance && Mathf.Abs(minV - map.V0) <= tolerance &&
           Mathf.Abs(maxU - map.U1) <= tolerance && Mathf.Abs(maxV - map.V1) <= tolerance;
  }

  private static bool Blit(Color32[] source, Color32[] output, int width, int height, Vector2[] uvs,
                           SpriteMap map) {
    var minU = 1f;
    var minV = 1f;
    var maxU = 0f;
    var maxV = 0f;
    foreach (var uv in uvs) {
      if (uv.x < minU)
        minU = uv.x;
      if (uv.x > maxU)
        maxU = uv.x;
      if (uv.y < minV)
        minV = uv.y;
      if (uv.y > maxV)
        maxV = uv.y;
    }

    var x0 = Mathf.Clamp(Mathf.RoundToInt(minU * width), 0, width);
    var x1 = Mathf.Clamp(Mathf.RoundToInt(maxU * width), 0, width);
    var y0 = Mathf.Clamp(Mathf.RoundToInt(minV * height), 0, height);
    var y1 = Mathf.Clamp(Mathf.RoundToInt(maxV * height), 0, height);
    if (x1 <= x0 || y1 <= y0) {
      return false;
    }

    // Texture2D.GetPixels32 / SetPixels32 are bottom-up (row 0 is the
    // bottom edge), which matches the tk2d UV origin, so no flip here.
    for (var row = y0; row < y1; row++) {
      var v = (row + 0.5f) / height;
      for (var col = x0; col < x1; col++) {
        var u = (col + 0.5f) / width;

        var uOld = map.M00 * u + map.M01 * v + map.M02;
        var vOld = map.M10 * u + map.M11 * v + map.M12;

        var srcCol = Mathf.RoundToInt(uOld * width - 0.5f);
        var srcRow = Mathf.RoundToInt(vOld * height - 0.5f);
        if (srcCol < 0 || srcCol >= width || srcRow < 0 || srcRow >= height) {
          continue;
        }

        output[row * width + col] = source[srcRow * width + srcCol];
      }
    }

    return true;
  }

  private static CollectionMap Find(string collectionName) {
    EnsureLoaded();
    if (collectionName == null) {
      return null;
    }

    CollectionMap map;
    return _collections.TryGetValue(collectionName, out map) ? map : null;
  }

  private static string Sanitize(string name) {
    return name.Replace(' ', '_');
  }

  private static void EnsureLoaded() {
    if (_loaded) {
      return;
    }

    _loaded = true;
    _collections = new Dictionary<string, CollectionMap>(StringComparer.Ordinal);

    try {
      var assembly = typeof(AtlasRemap).Assembly;
      using (var stream = assembly.GetManifestResourceStream(ResourceName)) {
        if (stream == null) {
          Plugin.Log.LogError($"[AtlasRemap] embedded resource '{ResourceName}' not found");
          return;
        }

        using (var reader = new StreamReader(stream)) {
          Parse(reader);
        }
      }
    } catch (Exception e) {
      Plugin.Log.LogError("[AtlasRemap] load failed: " + e);
    }

    var total = 0;
    foreach (var map in _collections.Values) {
      total += map.Sprites.Count;
    }

    Plugin.Log.LogInfo(
        $"[AtlasRemap] loaded {_collections.Count} collections, {total} sprite maps");
  }

  private static void Parse(TextReader reader) {
    string line;
    while ((line = reader.ReadLine()) != null) {
      if (line.Length == 0 || line[0] == '#') {
        continue;
      }

      var parts = line.Split('|');
      try {
        if (parts[0] == "C" && parts.Length >= 6) {
          var collection =
              new CollectionMap { Name = parts[1],
                                  OldWidth = int.Parse(parts[2], CultureInfo.InvariantCulture),
                                  OldHeight = int.Parse(parts[3], CultureInfo.InvariantCulture),
                                  NewWidth = int.Parse(parts[4], CultureInfo.InvariantCulture),
                                  NewHeight = int.Parse(parts[5], CultureInfo.InvariantCulture) };
          _collections[collection.Name] = collection;
        } else if (parts[0] == "S" && parts.Length >= 13) {
          CollectionMap collection;
          if (!_collections.TryGetValue(parts[1], out collection)) {
            continue;
          }

          collection.Sprites[parts[2]] = new SpriteMap { Name = parts[2],
                                                         M00 = ParseFloat(parts[3]),
                                                         M01 = ParseFloat(parts[4]),
                                                         M02 = ParseFloat(parts[5]),
                                                         M10 = ParseFloat(parts[6]),
                                                         M11 = ParseFloat(parts[7]),
                                                         M12 = ParseFloat(parts[8]),
                                                         U0 = ParseFloat(parts[9]),
                                                         V0 = ParseFloat(parts[10]),
                                                         U1 = ParseFloat(parts[11]),
                                                         V1 = ParseFloat(parts[12]) };
        }
      } catch (Exception e) {
        Plugin.Log.LogWarning($"[AtlasRemap] bad line '{line}': {e.Message}");
      }
    }
  }

  private static float ParseFloat(string value) {
    return float.Parse(value, NumberStyles.Float, CultureInfo.InvariantCulture);
  }
}
}
