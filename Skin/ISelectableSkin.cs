using UnityEngine;

namespace BepInEx_CustomKnight {
/// <summary>
/// Translation of ISelectableSkin: anything that can act as a skin.
/// </summary>
public interface ISelectableSkin {
  /// <summary>Unique id of the skin.</summary>
  string GetId();

  /// <summary>Display name shown in the menu.</summary>
  string GetName();

  /// <summary>Whether the textures may be cached in memory.</summary>
  bool shouldCache();

  /// <summary>Whether the skin supports swapper files.</summary>
  bool hasSwapper();

  /// <summary>Absolute path to the directory that contains the swap folder.</summary>
  string getSwapperPath();

  /// <summary>Whether the file exists in this skin.</summary>
  bool Exists(string FileName);

  /// <summary>The texture for that filename.</summary>
  Texture2D GetTexture(string FileName);

  /// <summary>Raw bytes of that file.</summary>
  byte[] GetFile(string FileName);

  /// <summary>Whether the given cinematic exists.</summary>
  bool HasCinematic(string CinematicName);

  /// <summary>file:// URL for the given cinematic.</summary>
  string GetCinematicUrl(string CinematicName);
}

/// <summary>
/// Translation of ISupportsOverrides: support for alternate sheets.
/// </summary>
public interface ISupportsOverrides {
  /// <summary>Whether the given file has overrides.</summary>
  bool HasOverrides(string FileName);

  /// <summary>The overrides for the given file.</summary>
  string[] GetAllOverrides(string FileName);

  /// <summary>Selects an alternate for a file.</summary>
  void SetOverride(string FileName, string AlternateFileName);

  /// <summary>The currently selected override (or the default).</summary>
  string GetOverride(string FileName);
}
}
