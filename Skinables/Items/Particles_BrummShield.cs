using UnityEngine;
using System;
using System.Collections.Generic;
using static Satchel.GameObjectUtils;
using static Satchel.FsmUtil;
namespace BepInEx_CustomKnight {
internal class BrummShield : Skinable_Tk2ds {
  public static string NAME = "BrummShield";
  public BrummShield() : base(NAME) {}
  internal override List<Material> GetMaterials() {
    GameObject hd = HeroController.instance.transform.Find("Brumm_shield").gameObject;
    var M = new List<Material> {
      hd.FindRecursive("grimm_flame_particle").GetComponent<ParticleSystemRenderer>().material
    };
    return M;
  }
}
}
