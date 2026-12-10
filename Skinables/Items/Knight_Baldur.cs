using UnityEngine;
using System;
using System.Collections.Generic;
using static Satchel.GameObjectUtils;

namespace BepInEx_CustomKnight {
    internal class Baldur : Skinable_Tk2d
    {
        public static string NAME = "Baldur";
        public Baldur() : base(NAME) { }
        internal override Material GetMaterial()
        {
            GameObject hc = HeroController.instance.gameObject;
            GameObject charmEffects = hc.FindGameObjectInChildren("Charm Effects");
            GameObject baldur = charmEffects.FindGameObjectInChildren("Blocker Shield").FindGameObjectInChildren("Shell Anim");
            var _baldurMat = baldur.GetComponent<tk2dSprite>().GetCurrentSpriteDef().material;

            return _baldurMat;
        }

    }
}