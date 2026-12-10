using UnityEngine;
using System;
using System.Collections.Generic;
using static Satchel.GameObjectUtils;

namespace BepInEx_CustomKnight {
internal class Deathpt : Skinable_Tk2d {
  public static string NAME = "Deathpt";
  public Deathpt() : base(NAME) {}
  internal override Material GetMaterial() {
    return HeroController.instance.heroDeathPrefab.FindGameObjectInChildren("Particle Wave")
        .GetComponent<ParticleSystemRenderer>()
        .material;
  }
}
}
