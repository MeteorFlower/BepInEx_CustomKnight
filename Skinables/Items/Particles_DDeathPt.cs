using UnityEngine;
using System;
using System.Collections.Generic;
using static Satchel.GameObjectUtils;
namespace BepInEx_CustomKnight {
internal class DDeathpt : Skinable_Tk2d {
  public static string NAME = "DDeathpt";
  public DDeathpt() : base(NAME) {}
  internal override Material GetMaterial() {
    return HeroController.instance.heroDeathPrefab.FindGameObjectInChildren("Dream Burst Pt")
        .GetComponent<ParticleSystemRenderer>()
        .material;
  }
}
}
