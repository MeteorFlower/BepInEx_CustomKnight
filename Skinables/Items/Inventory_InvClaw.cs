using UnityEngine;
using System;
using System.Collections.Generic;
using static Satchel.GameObjectUtils;
namespace BepInEx_CustomKnight {
    internal class InvClaw : Skinable_Sprite
    {
        public static string Name = "Inventory/Claw";
        public InvClaw() : base(Name) { }
        internal override void SaveDefaultTexture()
        {
            GameObject cw = SkinManager.equipment.FindGameObjectInChildren("Mantis Claw");
            ckTex.defaultSprite = cw.GetComponent<SpriteRenderer>().sprite;
        }
        internal override void ApplySprite(Sprite sprite)
        {
            GameObject cw = SkinManager.equipment.FindGameObjectInChildren("Mantis Claw");
            cw.GetComponent<SpriteRenderer>().sprite = sprite;
        }
    }
}
