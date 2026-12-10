using UnityEngine;
using System;
using System.Collections.Generic;
using static Satchel.GameObjectUtils;

namespace BepInEx_CustomKnight {
internal class ScrOrbs2 : Skinable_Tk2d {
  public static string NAME = "ScrOrbs2";
  public ScrOrbs2() : base(NAME) {}
  internal override Material GetMaterial() {
    return HeroController.instance.gameObject.FindGameObjectInChildren("Scr Orbs 2")
        .GetComponent<ParticleSystemRenderer>()
        .material;
  }
}
}