using UnityEngine;
using System;
using System.Collections.Generic;
using static Satchel.GameObjectUtils;

namespace BepInEx_CustomKnight {
internal class SDCrystalBurst : Skinable_Tk2ds {
  public static string NAME = "SDCrystalBurst";
  public SDCrystalBurst() : base(NAME) {}

  internal override List<Material> GetMaterials() {
    GameObject hc = HeroController.instance.gameObject;
    return new List<Material> { hc.FindGameObjectInChildren("SD Crystal Burst GL")
                                    .GetComponent<ParticleSystemRenderer>()
                                    .material,
                                hc.FindGameObjectInChildren("SD Crystal Burst GR")
                                    .GetComponent<ParticleSystemRenderer>()
                                    .material,
                                hc.FindGameObjectInChildren("SD Crystal Burst W")
                                    .GetComponent<ParticleSystemRenderer>()
                                    .material };
  }
}
}