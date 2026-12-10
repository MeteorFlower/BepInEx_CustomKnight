using UnityEngine;
using System;
using System.Collections.Generic;
using static Satchel.GameObjectUtils;
using static Satchel.FsmUtil;
namespace BepInEx_CustomKnight {
internal class DeathAsh : Skinable_Tk2ds {
  public static string NAME = "DeathAsh";
  public DeathAsh() : base(NAME) {}
  internal override List<Material> GetMaterials() {
    GameObject hd = HeroController.instance.transform.Find("Hero Death").gameObject;
    var M = new List<Material> {
      hd.FindRecursive("Ash L").GetComponent<ParticleSystemRenderer>().material,
      hd.FindRecursive("Ash R").GetComponent<ParticleSystemRenderer>().material
    };
    return M;
  }
}
}
