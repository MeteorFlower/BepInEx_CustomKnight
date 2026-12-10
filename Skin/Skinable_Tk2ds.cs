using System.Collections.Generic;
using UnityEngine;

namespace BepInEx_CustomKnight {
/// <summary>
/// Translation of Skinable_Tk2ds: skins multiple tk2d sprites through their materials.
/// </summary>
internal abstract class Skinable_Tk2ds : Skinable_Multiple {
  internal Skinable_Tk2ds(string name) : base(name) {}

  internal override void SaveDefaultTexture() {
    if (materials != null && materials[0] != null && materials[0].mainTexture != null) {
      ckTex.defaultTex = materials[0].mainTexture as Texture2D;
    } else {
      Plugin.Log.LogWarning($"skinable {name}: material is null");
    }
  }

  internal override void ApplyTexture(Texture2D tex) {
    if (materials == null) {
      return;
    }

    foreach (var mat in materials) {
      if (mat != null) {
        mat.mainTexture = tex;
      }
    }
  }
}
}
