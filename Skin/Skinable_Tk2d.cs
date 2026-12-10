using UnityEngine;

namespace BepInEx_CustomKnight {
/// <summary>
/// Translation of Skinable_Tk2d: skins tk2d sprites through their material.
/// A skinable owns exactly one material and only ever writes its mainTexture.
/// </summary>
internal abstract class Skinable_Tk2d : Skinable_Single {
  internal Skinable_Tk2d(string name) : base(name) {}

  internal override void SaveDefaultTexture() {
    if (material != null && material.mainTexture != null) {
      ckTex.defaultTex = material.mainTexture as Texture2D;
    } else {
      Plugin.Log.LogWarning($"skinable {name}: material is null");
    }
  }

  internal override void ApplyTexture(Texture2D tex) {
    if (material == null) {
      return;
    }

    if (ckTex.defaultTex == null) {
      // in case we do not have the default texture, save it.
      ckTex.defaultTex = material.mainTexture as Texture2D;
    }

    material.mainTexture = tex;
  }
}

/// <summary>
/// Translation of Skinable_noCache: resolves the material on every use instead of
/// caching it during Prepare.
/// </summary>
internal abstract class Skinable_noCache : Skinable {
  internal Skinable_noCache(string name) : base(name) {}

  internal abstract Material GetMaterial();

  internal override void SaveDefaultTexture() {
    var material = GetMaterial();
    if (material != null && material.mainTexture != null) {
      ckTex.defaultTex = material.mainTexture as Texture2D;
    } else {
      Plugin.Log.LogWarning($"skinable {name}: material is null");
    }
  }

  internal override void ApplyTexture(Texture2D tex) {
    var material = GetMaterial();
    if (material == null) {
      return;
    }

    if (ckTex.defaultTex == null) {
      // in case we do not have the default texture, save it.
      ckTex.defaultTex = material.mainTexture as Texture2D;
    }

    material.mainTexture = tex;
  }
}
}
