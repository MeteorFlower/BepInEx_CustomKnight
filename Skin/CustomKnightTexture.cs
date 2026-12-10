namespace BepInEx_CustomKnight {
/// <summary>
/// Translation of the original CustomKnightTexture: the per-skinable texture state.
/// </summary>
internal class CustomKnightTexture {
  /// <summary>is the texture missing</summary>
  internal bool missing;

  /// <summary>filename of the texture</summary>
  internal string fileName;

  /// <summary>defaultSprite of the texture pulled from game</summary>
  internal UnityEngine.Sprite defaultSprite;

  /// <summary>default texture of the CKT pulled from the game</summary>
  internal UnityEngine.Texture2D defaultTex;

  /// <summary>the loaded texture</summary>
  internal UnityEngine.Texture2D tex;

  /// <summary>is a sprite or a texture</summary>
  internal bool IsSprite => defaultSprite != null;

  /// <summary>Gets the tex or defaultTex depending on availability</summary>
  internal UnityEngine.Texture2D currentTexture {
    get => missing ? defaultTex : tex;
    set => tex = value;
  }

  internal CustomKnightTexture(string fileName, bool missing, UnityEngine.Texture2D defaultTex,
                               UnityEngine.Texture2D tex) {
    this.fileName = fileName;
    this.missing = missing;
    this.defaultTex = defaultTex;
    this.tex = tex;
  }
}
}
