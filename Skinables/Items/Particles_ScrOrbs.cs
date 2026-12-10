using UnityEngine;
using System;
using System.Collections.Generic;
using static Satchel.GameObjectUtils;

namespace BepInEx_CustomKnight {
internal class ScrOrbs : Skinable_Tk2d {
  public static string NAME = "ScrOrbs";
  public ScrOrbs() : base(NAME) {}
  internal override Material GetMaterial() {
    return HeroController.instance.gameObject.FindGameObjectInChildren("Scr Orbs")
        .GetComponent<ParticleSystemRenderer>()
        .material;
  }
}
}