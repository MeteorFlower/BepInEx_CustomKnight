using UnityEngine;
using System;
using System.Collections.Generic;
using static Satchel.GameObjectUtils;

namespace BepInEx_CustomKnight {
internal class QOrbs2 : Skinable_Tk2d {
  public static string NAME = "QOrbs2";
  public QOrbs2() : base(NAME) {}
  internal override Material GetMaterial() {
    return HeroController.instance.gameObject.FindGameObjectInChildren("Q Orbs 2")
        .GetComponent<ParticleSystemRenderer>()
        .material;
  }
}
}