using System.Collections.Generic;
using Newtonsoft.Json;
using Satchel;
using UnityEngine;

namespace BepInEx_CustomKnight {
/// <summary>
/// Translation of the author-side skin configuration (skin-config.json).
/// </summary>
public class SkinConfig {
  /// <summary>Should the filter over defender's crest effect be enabled.</summary>
  public bool dungFilter = true;

  /// <summary>Should the filter applied on the wraiths sheet be disabled.</summary>
  public bool wraithsFilter = false;

  /// <summary>Colour that flashes when Melody is triggered.</summary>
  [JsonConverter(typeof(ColorConverter))]
  public Color brummColor = new Color(1, 1, 1, 1);

  /// <summary>Colour that flashes when the player heals.</summary>
  [JsonConverter(typeof(ColorConverter))]
  public Color flashColor = new Color(1, 1, 1);

  /// <summary>Colour that flashes when an enemy is under defender's crest.</summary>
  [JsonConverter(typeof(ColorConverter))]
  public Color dungFlash = new Color(0.45f, 0.27f, 0f);

  /// <summary>Should the mod try to auto-detect alternates.</summary>
  public bool detectAlts = true;

  /// <summary>Maps a default filename to its list of available alternate filenames.</summary>
  public Dictionary<string, List<string>> alternates = new Dictionary<string, List<string>>();

  /// <summary>
  /// True when this skin's atlases were authored against the current build's
  /// sprite packing (see SkinTexture / AtlasRemap). Older mod versions ignore
  /// the key.
  /// </summary>
  public bool isNewSprite = false;

  /// <summary>
  /// Original SkinConfig ctor: every skinable gets an entry whose default is its
  /// own filename. DetectAlternates indexes alternates[name] without a guard, so
  /// an empty dictionary here would throw during skin enumeration.
  /// </summary>
  public SkinConfig() {
    foreach (var kvp in SkinManager.Skinables) {
      var name = kvp.Value.name + ".png";
      alternates[name] = new List<string> { name };
    }
  }
}

/// <summary>
/// Translation of the player-side skin settings (skin-settings.json).
/// </summary>
public class SkinSettings {
  /// <summary>Alternate sheet selected for each default filename.</summary>
  public Dictionary<string, string> selectedAlternates = new Dictionary<string, string>();

  /// <summary>
  /// Original SkinSettings ctor: each skinable defaults to its own filename.
  /// </summary>
  public SkinSettings() {
    foreach (var kvp in SkinManager.Skinables) {
      var name = kvp.Value.name + ".png";
      selectedAlternates[name] = name;
    }
  }
}

/// <summary>
/// Translation of Skin\Settings\SettingsLoader.cs: load from file or create defaults.
/// </summary>
internal class SettingsLoader<T>
    where T : new() {
  internal void Save(string filePath, T instance) {
    System.IO.File.WriteAllText(filePath,
                                JsonConvert.SerializeObject(instance, Formatting.Indented));
  }

  internal T Load(string filePath) {
    T instance;
    try {
      if (!System.IO.File.Exists(filePath)) {
        Plugin.Log.LogInfo($"{filePath} not found; creating defaults.");
        instance = new T();
        Save(filePath, instance);
        return instance;
      }

      instance = JsonConvert.DeserializeObject<T>(System.IO.File.ReadAllText(filePath));
      if (instance == null) {
        instance = new T();
      }
    } catch (System.Exception e) {
      Plugin.Log.LogError(e.ToString());
      instance = new T();
      Save(filePath, instance);
    }

    return instance;
  }
}

/// <summary>
/// Translation of the original interfaces: anything that can act as a skin and
/// anything that exposes config/settings.
/// </summary>
public interface ISupportsConfig {
  SkinConfig GetConfig();

  SkinSettings GetSettings();
}
}
