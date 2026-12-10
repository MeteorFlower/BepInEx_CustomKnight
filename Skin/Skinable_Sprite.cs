using UnityEngine;

namespace BepInEx_CustomKnight {
/// <summary>
/// Translation of Skinable_Sprite: a Skinable that owns a Sprite rather than a material.
/// </summary>
internal abstract class Skinable_Sprite : Skinable {
  internal Skinable_Sprite(string name) : base(name) {}

  internal override void ApplyTexture(Texture2D tex) {
    if (!ckTex.missing) {
      ApplySprite(Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f),
                                ckTex.defaultSprite.pixelsPerUnit));
    } else {
      Plugin.Log.LogWarning($"Missing Sprite for skinable {name}");
      Reset();
    }
  }

  /// <summary>Applies a sprite to this skinable.</summary>
  internal abstract void ApplySprite(Sprite sprite);

  /// <summary>Resets to the default sprite.</summary>
  internal override void Reset() {
    SkinLog.Once($"reset:{name}", $"[Skinable] Reset {name}", false);
    ApplySprite(ckTex.defaultSprite);
  }
}
}
