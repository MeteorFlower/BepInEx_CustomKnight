using UnityEngine;
using System;
using System.Collections.Generic;
using static Satchel.GameObjectUtils;
namespace BepInEx_CustomKnight {
internal class BrummWave : Skinable_Sprite {
  public static string NAME = "BrummWave";
  public BrummWave() : base(BrummWave.NAME) {}

  internal override void ApplySprite(Sprite sprite) {
    GameObject hd = HeroController.instance.transform.Find("Brumm_shield").gameObject;
    hd.FindRecursive("brumm_shield_pieces_0000_Layer-2").GetAddComponent<SpriteRenderer>().sprite =
        sprite;
    hd.FindRecursive("brumm_shield_pieces_0000_Layer-2 (1)")
        .GetAddComponent<SpriteRenderer>()
        .sprite = sprite;
    if (SkinManager.GetCurrentSkin() is ISupportsConfig skin) {
      hd.FindRecursive("Shield_core").GetComponent<SpriteRenderer>().color =
          skin.GetConfig().brummColor;
    }
  }

  internal override void SaveDefaultTexture() {
    GameObject hd = HeroController.instance.transform.Find("Brumm_shield").gameObject;
    ckTex.defaultSprite = hd.FindRecursive("brumm_shield_pieces_0000_Layer-2")
                              .GetAddComponent<SpriteRenderer>()
                              .sprite;
  }
}
}
