using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace BepInEx_CustomKnight {
/// <summary>
/// Translation of SaveModSettings: per-save settings.
/// </summary>
public class SaveModSettings {
  /// <summary>Selected skin for this save.</summary>
  public string DefaultSkin { get; set; } = null;
}

/// <summary>
/// Translation of GlobalModSettings: the mod-wide settings. Written to
/// CustomKnight.GlobalSettings.json; the legacy CustomKnightGlobalSettings.json
/// name is only read for migration.
/// </summary>
public class GlobalModSettings {
  /// <summary>Version on which the settings file was created.</summary>
  public string Version { get; set; } = "";

  /// <summary>Enables or disables preloading gameObjects.</summary>
  public bool Preloads { get; set; } = true;

  /// <summary>Currently selected skin.</summary>
  public string DefaultSkin { get; set; } = SkinManager.DEFAULT_SKIN;

  /// <summary>Max length of the skin names displayed in the UI.</summary>
  public int NameLength { get; set; } = 15;

  /// <summary>Total number of skins to keep in memory per session.</summary>
  public int MaxSkinCache { get; set; } = 10;

  /// <summary>Enables the swapper.</summary>
  public bool SwapperEnabled { get; set; } = true;

  /// <summary>Skins for each of the save slots.</summary>
  [JsonProperty]
  private Dictionary<int, string> saveSkins =
      new Dictionary<int, string> { { 0, SkinManager.DEFAULT_SKIN },
                                    { 1, SkinManager.DEFAULT_SKIN },
                                    { 2, SkinManager.DEFAULT_SKIN },
                                    { 3, SkinManager.DEFAULT_SKIN } };

  /// <summary>Option to enable the new pause menu.</summary>
  public bool EnablePauseMenu { get; set; } = true;

  /// <summary>
  /// Option to skin the save-slot HUD sprites. Like the original mod, no code
  /// reads it; SaveHud is always hooked.
  /// </summary>
  public bool EnableSaveHuds { get; set; } = true;

  /// <summary>Option to enable swapping particles (only active when swap is enabled).</summary>
  public bool EnableParticleSwap { get; set; } = true;

  /// <summary>Option to disable loading directory swaps.</summary>
  public bool DisableDirectorySwaps { get; set; } = false;

  /// <summary>Used to indicate to generate a default skin on next restart.</summary>
  public bool GenerateDefaultSkin { get; set; } = true;

  /// <summary>Favorite skins are kept at the top of the skin list.</summary>
  public List<string> FavoriteSkins { get; set; } = new List<string>();

  /// <summary>Recent skins are kept after the favorite skins.</summary>
  public List<string> RecentSkins { get; set; } = new List<string>();

  /// <summary>Saved keybinds.</summary>
  [JsonConverter(typeof(Modding.Converters.PlayerActionSetConverter))]
  public KeyBinds Keybinds = new KeyBinds();

  /// <summary>
  /// Per-save skin selections, the BepInEx stand-in for the Modding API's
  /// per-save local settings (the API stored SaveModSettings inside the save
  /// file; BepInEx has no such slot). Keyed by the 0-based profile index.
  /// </summary>
  [JsonProperty]
  private Dictionary<int, string> saveProfileSkins = new Dictionary<int, string>();

  internal static void SetPerSaveSkin(int profileIndex, string skinName) {
    if (profileIndex < 0) {
      return;
    }

    CustomKnightHost.GlobalSettings.saveProfileSkins[profileIndex] = skinName;
  }

  internal static string GetPerSaveSkin(int profileIndex) {
    string skinName;
    if (CustomKnightHost.GlobalSettings.saveProfileSkins.TryGetValue(profileIndex, out skinName)) {
      return skinName;
    }

    return null;
  }

  internal static int PerSaveSkinCount() {
    return CustomKnightHost.GlobalSettings.saveProfileSkins.Count;
  }

  internal void AddRecentSkin(string skinId) {
    RecentSkins.RemoveAll(v => v == skinId);
    RecentSkins.Insert(0, skinId);
    if (RecentSkins.Count > MaxSkinCache) {
      RecentSkins = RecentSkins.GetRange(0, MaxSkinCache);
    }
  }

  internal static string GetSkinForProfileID(int id) {
    if (CustomKnightHost.GlobalSettings.saveSkins.TryGetValue(id, out var skinName)) {
      return skinName;
    }

    SetSkinForProfileID(id, SkinManager.DEFAULT_SKIN);
    return SkinManager.DEFAULT_SKIN;
  }

  // Original: saveSkins[GameManager.instance.profileID - 1] = skinName; the id
  // parameter is ignored there too. GameManager can be null in early startup,
  // so fall back to slot 1.
  internal static void SetSkinForProfileID(int id, string skinName) {
    var profileId = GameManager.instance != null ? GameManager.instance.profileID : 1;
    CustomKnightHost.GlobalSettings.saveSkins[profileId - 1] = skinName;
  }

  internal static void ResetProfileSkins() {
    CustomKnightHost.GlobalSettings.saveSkins = new GlobalModSettings().saveSkins;
  }
}

/// <summary>
/// Translation of the Modding API's IGlobalSettings/ILocalSettings persistence
/// (CustomKnight.OnLoadGlobal/OnSaveGlobal and OnLoadLocal/OnSaveLocal).
/// Settings live in Application.persistentDataPath; a copy next to the plugin
/// takes precedence on load.
/// </summary>
internal static class SettingsStore {
  // The Modding API stored <TypeName>.GlobalSettings.json in
  // Application.persistentDataPath (see Modding API Mod.cs); mirror that so an
  // existing Custom Knight installation's settings are picked up unchanged.
  private const string GlobalFile = "CustomKnight.GlobalSettings.json";
  private const string LegacyGlobalFile = "CustomKnightGlobalSettings.json";
  private const string LegacyLocalFile = "CustomKnightSaveSettings.json";

  private static string SettingsDir() {
    try {
      var persistent = UnityEngine.Application.persistentDataPath;
      if (!string.IsNullOrEmpty(persistent)) {
        return persistent;
      }
    } catch (System.Exception) {}

    return SkinManager.DATA_DIR;
  }

  internal static void LoadAll() {
    try {
      var dir = SettingsDir();
      if (string.IsNullOrEmpty(dir)) {
        return;
      }

      var globalPath = System.IO.Path.Combine(dir, GlobalFile);
      // Modding API parity (Mod.cs): a settings file in the mod's own
      // directory takes precedence over the persistent-data copy. In this
      // translation the mod directory is the plugin's data folder,
      // BepInEx\plugins\BepInEx_CustomKnight, the same place hashcache.json and
      // aliases.json live.
      if (!string.IsNullOrEmpty(SkinManager.DATA_DIR)) {
        var modDirGlobal = System.IO.Path.Combine(SkinManager.DATA_DIR, GlobalFile);
        if (System.IO.File.Exists(modDirGlobal)) {
          globalPath = modDirGlobal;
        }
      }

      if (!System.IO.File.Exists(globalPath)) {
        // Fall back to the legacy settings file when the current one is absent.
        var legacy = System.IO.Path.Combine(SkinManager.DATA_DIR, LegacyGlobalFile);
        if (!string.IsNullOrEmpty(SkinManager.DATA_DIR) && System.IO.File.Exists(legacy)) {
          globalPath = legacy;
        }
      }

      if (System.IO.File.Exists(globalPath)) {
        var loaded = Newtonsoft.Json.JsonConvert.DeserializeObject<GlobalModSettings>(
            System.IO.File.ReadAllText(globalPath));
        if (loaded != null) {
          // Original resets NameLength when the settings file predates this version.
          if (loaded.Version != Plugin.Version) {
            var defaults = new GlobalModSettings();
            loaded.Version = Plugin.Version;
            loaded.NameLength = defaults.NameLength;
          }

          // Newtonsoft constructs GlobalModSettings without running field
          // initializers for members it fills, but Keybinds can come back null
          // when the JSON predates the keybind section.
          if (loaded.Keybinds == null) {
            loaded.Keybinds = new KeyBinds();
          }

          CustomKnightHost.GlobalSettings = loaded;
        }
      } else {
        CustomKnightHost.GlobalSettings.Version = Plugin.Version;
        SaveGlobal();
      }

      // Legacy per-save file: seed the per-profile table once, then never again.
      var legacyLocal =
          System.IO.Path.Combine(SkinManager.DATA_DIR ?? string.Empty, LegacyLocalFile);
      if (!string.IsNullOrEmpty(SkinManager.DATA_DIR) && System.IO.File.Exists(legacyLocal) &&
          GlobalModSettings.PerSaveSkinCount() == 0) {
        var loaded = Newtonsoft.Json.JsonConvert.DeserializeObject<SaveModSettings>(
            System.IO.File.ReadAllText(legacyLocal));
        if (loaded != null && !string.IsNullOrEmpty(loaded.DefaultSkin)) {
          GlobalModSettings.SetPerSaveSkin(0, loaded.DefaultSkin);
        }
      }
    } catch (System.Exception e) {
      Plugin.Log.LogError("[SettingsStore.LoadAll] " + e);
    }
  }

  internal static void SaveGlobal() {
    try {
      var dir = SettingsDir();
      if (string.IsNullOrEmpty(dir)) {
        return;
      }

      System.IO.Directory.CreateDirectory(dir);
      System.IO.File.WriteAllText(
          System.IO.Path.Combine(dir, GlobalFile),
          Newtonsoft.Json.JsonConvert.SerializeObject(CustomKnightHost.GlobalSettings,
                                                      Newtonsoft.Json.Formatting.Indented));
    } catch (System.Exception e) {
      Plugin.Log.LogError("[SettingsStore.SaveGlobal] " + e);
    }
  }
}
}
