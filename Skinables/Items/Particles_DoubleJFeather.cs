using UnityEngine;
using System;
using System.Collections.Generic;
using static Satchel.GameObjectUtils;

namespace BepInEx_CustomKnight {
internal class DoubleJFeather : Skinable_Tk2d {
  public static string NAME = "DoubleJFeather";
  public DoubleJFeather() : base(NAME) {}
  internal override Material GetMaterial() {
    return HeroController.instance.gameObject.FindGameObjectInChildren("Double J Feather")
        .GetComponent<ParticleSystemRenderer>()
        .material;
  }
}
}