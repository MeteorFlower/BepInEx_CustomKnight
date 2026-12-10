using UnityEngine;
using System;
using System.Collections.Generic;
using static Satchel.GameObjectUtils;

namespace BepInEx_CustomKnight {
    internal class Liquid : Skinable_Tk2d
    {
        public static string NAME = "Liquid";
        public Liquid() : base(NAME) { }
        internal override Material GetMaterial()
        {
            return GameCameras.instance.hudCanvas.FindGameObjectInChildren("Liquid").GetComponent<tk2dSprite>().GetCurrentSpriteDef().material;
        }

    }
}