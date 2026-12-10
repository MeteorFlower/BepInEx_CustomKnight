using UnityEngine;
using System;
using System.Collections.Generic;
using static Satchel.GameObjectUtils;

namespace BepInEx_CustomKnight {
internal class QOrbs : Skinable_Tk2d {
  public static string NAME = "QOrbs";
  public QOrbs() : base(NAME) {}
  internal override Material GetMaterial() {
    return HeroController.instance.gameObject.FindGameObjectInChildren("Q Orbs")
        .GetComponent<ParticleSystemRenderer>()
        .material;
  }
}
}