using System;
using System.Collections.Generic;
using System.IO;
using Satchel;
using UnityEngine;
using static Satchel.IoUtils;

namespace BepInEx_CustomKnight {
/// <summary>
/// Translation of Skin\Base\Skin\StaticSkin.cs: the class that represents every
/// folder-based skin managed by Custom Knight.
/// </summary>
internal class StaticSkin : ISelectableSkin, ISupportsOverrides, ISupportsConfig {
  internal string SkinDirectory = "";
  private SkinConfig skinConfig;
  private SkinSettings skinSettings;
  private static readonly SettingsLoader<SkinConfig> skinConfigLoader =
      new SettingsLoader<SkinConfig>();
  private static readonly SettingsLoader<SkinSettings> skinSettingsLoader =
      new SettingsLoader<SkinSettings>();

  public StaticSkin(string DirectoryName) {
    SkinDirectory = DirectoryName;
    MigrateCharms();
    skinConfig = skinConfigLoader.Load(
        $"{SkinManager.SKINS_FOLDER}/{SkinDirectory}/skin-config.json".Replace("\\", "/"));
    skinSettings = skinSettingsLoader.Load(
        $"{SkinManager.SKINS_FOLDER}/{SkinDirectory}/skin-settings.json".Replace("\\", "/"));
    if (skinConfig.detectAlts) {
      skinConfig.detectAlts = false;
      // Rebuild the alternates list once: drop cross-skinable defaults, then
      // re-detect, so stale false positives are gone after one save.
      RemoveCrossSkinableAlternates();
      DetectAlternates();
    } else {
      RemoveCrossSkinableAlternates();
    }
  }

  /// <summary>
  /// Every skinable's own default sheet (root names bare, Charms/Inventory
  /// prefixed). A file that is another skinable's default sheet is not a
  /// legitimate alternate: the original substring rule cross-listed such files
  /// (ShadeOrb under Shade, Charm_40_1 under Charm_4, Charm_12 under Charm_1,
  /// QOrbs2 under QOrbs, ...).
  /// </summary>
  private static HashSet<string> SkinableDefaultFiles() {
    var files = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    foreach (var kvp in SkinManager.Skinables) {
      files.Add((kvp.Value.name + ".png").Replace("\\", "/"));
    }

    return files;
  }

  /// <summary>
  /// Drops alternates entries that point at another skinable's default sheet,
  /// and resets selections that referenced a dropped entry.
  /// </summary>
  private void RemoveCrossSkinableAlternates() {
    var defaults = SkinableDefaultFiles();
    var changed = false;

    if (skinConfig.alternates != null) {
      foreach (var kvp in skinConfig.alternates) {
        var list = kvp.Value;
        if (list == null) {
          continue;
        }

        // Index 0 is the default entry for this skinable; always keep it.
        for (var i = list.Count - 1; i >= 1; i--) {
          if (list[i] != null && defaults.Contains(list[i].Replace("\\", "/"))) {
            list.RemoveAt(i);
            changed = true;
          }
        }
      }
    }

    if (skinSettings.selectedAlternates != null) {
      foreach (var key in new List<string>(skinSettings.selectedAlternates.Keys)) {
        var value = skinSettings.selectedAlternates[key];
        if (value != null && value != key && defaults.Contains(value.Replace("\\", "/"))) {
          skinSettings.selectedAlternates[key] = key;
          changed = true;
        }
      }
    }

    if (changed) {
      SaveSettings();
    }
  }

  private void SaveSettings() {
    skinConfigLoader.Save(
        $"{SkinManager.SKINS_FOLDER}/{SkinDirectory}/skin-config.json".Replace("\\", "/"),
        skinConfig);
    skinSettingsLoader.Save(
        $"{SkinManager.SKINS_FOLDER}/{SkinDirectory}/skin-settings.json".Replace("\\", "/"),
        skinSettings);
  }

  public bool shouldCache() => true;

  /// <summary>
  /// Flags this skin's atlases as authored for the current build's sprite
  /// packing. Used for the generated Default skin, whose PNGs are dumped from
  /// the live game and must never be re-laid-out.
  /// </summary>
  internal void MarkNewSprite() {
    if (skinConfig.isNewSprite) {
      return;
    }

    skinConfig.isNewSprite = true;
    SaveSettings();
  }

  public string GetId() => SkinDirectory;

  public string GetName() => SkinDirectory;

  public bool hasSwapper() => true;

  public string getSwapperPath() => Path.Combine(SkinManager.SKINS_FOLDER, SkinDirectory);

  public SkinConfig GetConfig() => skinConfig;

  public SkinSettings GetSettings() => skinSettings;

  private Dictionary<string, string> CinematicFileUrlCache = new Dictionary<string, string>();

  public bool Exists(string FileName) {
    var file = $"{SkinManager.SKINS_FOLDER}/{SkinDirectory}/{FileName}".Replace("\\", "/");
    return File.Exists(file);
  }

  public Texture2D GetTexture(string FileName) {
    Texture2D texture = null;
    try {
      var OverriddenFile = GetOverride(FileName);
      var file = $"{SkinManager.SKINS_FOLDER}/{SkinDirectory}/{OverriddenFile}".Replace("\\", "/");
      var texBytes = File.ReadAllBytes(file);
      texture = TextureLoader.Load(texBytes, Path.GetFileName(file));
    } catch (Exception e) {
      CustomKnightHost.Log(e.ToString());
    }

    return texture;
  }

  public byte[] GetFile(string FileName) {
    byte[] data = null;
    try {
      var OverriddenFile = GetOverride(FileName);
      var file = $"{SkinManager.SKINS_FOLDER}/{SkinDirectory}/{OverriddenFile}".Replace("\\", "/");
      data = File.ReadAllBytes(file);
    } catch (Exception e) {
      CustomKnightHost.Log(e.ToString());
    }

    return data;
  }

  public bool HasCinematic(string CinematicName) {
    string url;
    if (CinematicFileUrlCache.TryGetValue(CinematicName, out url)) {
      return url.Length > 0;
    }

    EnsureDirectory($"{SkinManager.SKINS_FOLDER}/{SkinDirectory}/Cinematics/");
    CinematicFileUrlCache[CinematicName] = GetCinematicUrl(CinematicName);
    return CinematicFileUrlCache[CinematicName].Length > 0;
  }

  public string GetCinematicUrl(string CinematicName) {
    var path = "";
    var file =
        $"{SkinManager.SKINS_FOLDER}/{SkinDirectory}/Cinematics/{CinematicName}".Replace("\\", "/");
    if (File.Exists(file + ".webm")) {
      path = file + ".webm";
    }

    CustomKnightHost.LogFine("[GetCinematicUrl]" + CinematicName + ":" + path);
    return path;
  }

  public bool HasOverrides(string FileName) {
    List<string> overrides;
    if (skinConfig.alternates != null &&
        skinConfig.alternates.TryGetValue(FileName, out overrides)) {
      return overrides.Count > 1;
    }

    return false;
  }

  public string[] GetAllOverrides(string FileName) {
    List<string> overrides;
    if (skinConfig.alternates != null &&
        skinConfig.alternates.TryGetValue(FileName, out overrides)) {
      return overrides.ToArray();
    }

    return new string[] {};
  }

  public void SetOverride(string FileName, string AlternateFileName) {
    if (skinSettings.selectedAlternates == null) {
      skinSettings.selectedAlternates = new Dictionary<string, string>();
    }

    skinSettings.selectedAlternates[FileName] = AlternateFileName;
    skinSettingsLoader.Save(
        $"{SkinManager.SKINS_FOLDER}/{SkinDirectory}/skin-settings.json".Replace("\\", "/"),
        skinSettings);
  }

  public string GetOverride(string FileName) {
    string alternate;
    if (skinSettings.selectedAlternates != null &&
        skinSettings.selectedAlternates.TryGetValue(FileName, out alternate)) {
      return alternate;
    }

    var overrides = GetAllOverrides(FileName);
    if (overrides.Length > 0) {
      return overrides[0];
    }

    return FileName;
  }

  private void MigrateCharms() {
    var skinFolder = Path.Combine(SkinManager.SKINS_FOLDER, SkinDirectory);
    var charmsFolder = Path.Combine(skinFolder, "Charms");
    EnsureDirectory(charmsFolder);
    var files = Directory.GetFiles(skinFolder);
    foreach (var file in files) {
      if (!Path.GetFileName(file).StartsWith("Charm_")) {
        continue;
      }

      try {
        File.Move(file, Path.Combine(charmsFolder, Path.GetFileName(file)));
      } catch (Exception e) {
        CustomKnightHost.LogError("A File could not be Copied: " + e.ToString());
      }
    }
  }

  private void DetectAlternates() {
    var skinFolder = Path.Combine(SkinManager.SKINS_FOLDER, SkinDirectory);
    var charmsFolder = Path.Combine(skinFolder, "Charms");
    var inventoryFolder = Path.Combine(skinFolder, "Inventory");
    var defaultFiles = SkinableDefaultFiles();
    EnsureDirectory(charmsFolder);
    EnsureDirectory(inventoryFolder);

    var files = Directory.GetFiles(skinFolder);

    // base skin
    foreach (var kvp in SkinManager.Skinables) {
      var name = kvp.Value.name + ".png";
      var possibleAlts = Array.FindAll(files, file => {
        var fileName = Path.GetFileName(file);
        return fileName.Contains(kvp.Value.name) && !defaultFiles.Contains(fileName) &&
               !skinConfig.alternates[name].Contains(fileName);
      });
      foreach (var possibleAlt in possibleAlts) {
        skinConfig.alternates[name].Add(Path.GetFileName(possibleAlt));
      }
    }

    // charms
    files = Directory.GetFiles(charmsFolder);
    foreach (var kvp in SkinManager.Skinables) {
      if (!kvp.Value.name.StartsWith("Charms/")) {
        continue;
      }

      var baseFileName = kvp.Value.name.Substring("Charms/".Length);
      var possibleAlts = Array.FindAll(files, file => {
        var relative = "Charms/" + Path.GetFileName(file);
        return Path.GetFileName(file).Contains(baseFileName) && !defaultFiles.Contains(relative) &&
               !skinConfig.alternates[kvp.Value.name + ".png"].Contains(relative);
      });
      foreach (var possibleAlt in possibleAlts) {
        skinConfig.alternates[kvp.Value.name + ".png"].Add("Charms/" +
                                                             Path.GetFileName(possibleAlt));
      }
    }

    // inventory
    files = Directory.GetFiles(inventoryFolder);
    foreach (var kvp in SkinManager.Skinables) {
      if (!kvp.Value.name.StartsWith("Inventory/")) {
        continue;
      }

      var baseFileName = kvp.Value.name.Substring("Inventory/".Length);
      var possibleAlts = Array.FindAll(files, file => {
        var relative = "Inventory/" + Path.GetFileName(file);
        return Path.GetFileName(file).Contains(baseFileName) && !defaultFiles.Contains(relative) &&
               !skinConfig.alternates[kvp.Value.name + ".png"].Contains(relative);
      });
      foreach (var possibleAlt in possibleAlts) {
        skinConfig.alternates[kvp.Value.name + ".png"].Add("Inventory/" +
                                                             Path.GetFileName(possibleAlt));
      }
    }

    SaveSettings();
  }
}
}
