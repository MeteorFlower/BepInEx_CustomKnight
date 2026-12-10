using UnityEngine;
using System;
using System.Collections.Generic;
using static Satchel.GameObjectUtils;
namespace BepInEx_CustomKnight {
    internal class Lantern : Skinable_Sprite
    {
        public static string Name = "Inventory/Lantern";
        public Lantern() : base(Name) { }
        internal override void SaveDefaultTexture()
        {
            GameObject cw = SkinManager.equipment.FindGameObjectInChildren("Lantern");
            ckTex.defaultSprite = cw.GetComponent<SpriteRenderer>().sprite;
        }
        internal override void ApplySprite(Sprite sprite)
        {
            GameObject cw = SkinManager.equipment.FindGameObjectInChildren("Lantern");
            cw.GetComponent<SpriteRenderer>().sprite = sprite;
        }
    }
}
