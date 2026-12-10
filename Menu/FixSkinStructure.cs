using System;
using System.Collections.Generic;
using System.IO;
using Satchel;
using Modding;

namespace BepInEx_CustomKnight {
/// <summary>
/// Translation of Menu\FixSkinStructure.cs: flattens skins whose PNGs ended up in a
/// wrapper subfolder, so the mod can find them.
/// </summary>
internal static class FixSkinStructure {
  internal static bool dirHasPng(string sourceDirectory, SearchOption op) {
    return IoUtils.DirectoryHas(sourceDirectory, "*.png", op);
  }

  internal static void getPngsToRoot(string currentPath, string root) {
    try {
      var queue = new List<string>();
      var dirs = Directory.GetDirectories(currentPath);
      foreach (var dir in dirs) {
        CustomKnightHost.Log("Looking in" + dir + "|" + Path.GetDirectoryName(dir));

        if (Path.GetFileName(dir) == "Swap") {
          CustomKnightHost.Log("Found Swap Directory");
          IoUtils.DirectoryCopyAllFiles(dir, Path.Combine(root, "Swap"), true, true);
        } else if (Path.GetFileName(dir) == "Cinematics") {
          CustomKnightHost.Log("Found Cinematics Directory");
          IoUtils.DirectoryCopyAllFiles(dir, Path.Combine(root, "Cinematics"), true, true);
        } else if (dirHasPng(dir, SearchOption.TopDirectoryOnly)) {
          IoUtils.DirectoryCopyAllFiles(dir, root);
        } else if (dirHasPng(dir, SearchOption.AllDirectories)) {
          queue.Add(dir);
        }
      }

      foreach (var dir in queue) {
        getPngsToRoot(dir, root);
      }
    } catch (Exception e) {
      CustomKnightHost.Log("The Skin could not be fixed: " + e.ToString());
    }
  }

  internal static void FixSkins() {
    try {
      var skinDirectories = Directory.GetDirectories(SkinManager.SKINS_FOLDER);
      foreach (var dir in skinDirectories) {
        if (!dirHasPng(dir, SearchOption.TopDirectoryOnly) &&
            dirHasPng(dir, SearchOption.AllDirectories)) {
          CustomKnightHost.Log("A broken skin found! " + dir);
          getPngsToRoot(dir, dir);
        }
      }
    } catch (Exception e) {
      CustomKnightHost.Log("Failed to fix: " + e.ToString());
    }
  }
}
}
