using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;

namespace BepInEx_CustomKnight {
internal static class SkinPaths {
  internal static string FindSkinRoot() {
    var candidates = new[] { Path.Combine(Paths.PluginPath, "BepInEx_CustomKnight", "Skins"),
                             Path.Combine(Paths.PluginPath, "CustomKnight", "Skins"),
                             Path.Combine(Paths.GameRootPath, "Mods", "Custom Knight", "Skins"),
                             Path.Combine(Paths.GameRootPath, "Mods", "CustomKnight", "Skins") };

    foreach (var candidate in candidates) {
      if (Directory.Exists(candidate)) {
        Plugin.Log.LogInfo($"[SkinPaths] using skin root '{candidate}'");
        return candidate;
      }
    }

    var primary = candidates[0];
    try {
      Directory.CreateDirectory(primary);
      Plugin.Log.LogInfo($"[SkinPaths] created skin root '{primary}'");
    } catch (Exception e) {
      Plugin.Log.LogError($"[SkinPaths] failed to create '{primary}': {e}");
    }

    return primary;
  }

  internal static string FindSkin(string root, string skinName) {
    if (string.IsNullOrEmpty(root) || !Directory.Exists(root)) {
      return null;
    }

    var direct = Path.Combine(root, skinName);
    if (Directory.Exists(direct)) {
      return direct;
    }

    try {
      foreach (var dir in Directory.GetDirectories(root)) {
        if (string.Equals(Path.GetFileName(dir), skinName, StringComparison.OrdinalIgnoreCase)) {
          return dir;
        }
      }
    } catch (Exception e) {
      Plugin.Log.LogError($"[SkinPaths] failed to scan '{root}': {e}");
    }

    return null;
  }

  internal static List<string> ListSkins(string root) {
    var result = new List<string>();
    if (string.IsNullOrEmpty(root) || !Directory.Exists(root)) {
      return result;
    }

    try {
      foreach (var dir in Directory.GetDirectories(root)) {
        result.Add(Path.GetFileName(dir));
      }
    } catch (Exception e) {
      Plugin.Log.LogError($"[SkinPaths] failed to list '{root}': {e}");
    }

    return result;
  }
}
}
