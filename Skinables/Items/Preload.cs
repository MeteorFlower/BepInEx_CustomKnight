using UnityEngine;
using System;
using System.Collections.Generic;

namespace BepInEx_CustomKnight {
internal class Preload : Skinable_Single {
  public Func<GameObject> preloadGet;
  public Preload(string PreloadName, Func<GameObject> preloadGet) : base(PreloadName) {
    this.preloadGet = preloadGet;
  }
  internal override Material GetMaterial() {
    return this.preloadGet()?.GetComponent<tk2dSprite>().GetCurrentSpriteDef().material;
  }

  internal override void SaveDefaultTexture() {
    if (!CustomKnightHost.GlobalSettings.Preloads &&
        !CustomKnightHost.GlobalSettings.GenerateDefaultSkin) {
      return;
    }

    if (material != null && material.mainTexture != null) {
      ckTex.defaultTex = material.mainTexture as Texture2D;
    } else {
      CustomKnightHost.Log($"skinable {name}: material is null");
    }
  }
  internal override void ApplyTexture(Texture2D tex) {
    if (!CustomKnightHost.GlobalSettings.Preloads) {
      return;
    }

    if (ckTex.defaultTex == null) {
      // incase we do not have the default texture save it.
      ckTex.defaultTex = material.mainTexture as Texture2D;
    }

    material.mainTexture = tex;
  }
}
}
