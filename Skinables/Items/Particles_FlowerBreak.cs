using UnityEngine;
using System;
using System.Collections.Generic;
using static Satchel.GameObjectUtils;
using static Satchel.FsmUtil;
namespace BepInEx_CustomKnight {
internal class FlowerBreak : Skinable_Tk2ds {
  public static string NAME = "FlowerBreak";
  public FlowerBreak() : base(NAME) {}
  internal override List<Material> GetMaterials() {
    GameObject hd = HeroController.instance.transform.Find("White_Flower_Break").gameObject;
    var M = new List<Material> {
      hd.FindRecursive("white_petal_break_particle").GetComponent<ParticleSystemRenderer>().material
    };
    return M;
  }
}
}
