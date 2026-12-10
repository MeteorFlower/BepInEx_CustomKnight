using UnityEngine;

namespace BepInEx_CustomKnight {
/// <summary>
/// Translation of the original Skinable abstract class. The original is public so
/// third-party mods can register their own skinables; this BepInEx translation has
/// no third-party API surface, so everything stays internal.
/// </summary>
internal abstract class Skinable {
  /// <summary>
  /// The name of the Skinable resource, used as an identifier; the expected
  /// file is name.png.
  /// </summary>
  internal readonly string name;

  internal Skinable(string name) {
    this.name = name;
  }

  private CustomKnightTexture _ckTex;

  /// <summary>
  /// Holds the state of the skin for this skinable.
  /// </summary>
  internal CustomKnightTexture ckTex {
    get {
      if (_ckTex == null) {
        _ckTex = new CustomKnightTexture(name + ".png", false, null, null);
      }

      return _ckTex;
    }
    set => _ckTex = value;
  }

  /// <summary>
  /// Backs the default texture up into ckTex for seamless reset/unload.
  /// </summary>
  internal abstract void SaveDefaultTexture();

  /// <summary>
  /// Applies a texture to this skinable.
  /// </summary>
  internal abstract void ApplyTexture(Texture2D tex);

  /// <summary>
  /// Any preparation needed before apply, e.g. caching the target material.
  /// </summary>
  internal virtual void Prepare() {}

  /// <summary>
  /// Logging wrapper around SaveDefaultTexture.
  /// </summary>
  internal void SaveTexture() {
    SkinLog.Once($"save:{name}", $"[Skinable] SaveTexture {name}", false);
    SaveDefaultTexture();
  }

  /// <summary>
  /// Logging wrapper around ApplyTexture, using the current skin texture.
  /// </summary>
  internal void Apply() {
    SkinLog.Once($"apply:{name}", $"[Skinable] Apply {name}", false);
    ApplyTexture(ckTex.currentTexture);
  }

  /// <summary>
  /// Resets the skinable to the default texture through the same path.
  /// </summary>
  internal virtual void Reset() {
    SkinLog.Once($"reset:{name}", $"[Skinable] Reset {name}", false);
    ApplyTexture(ckTex.defaultTex);
  }
}
}
