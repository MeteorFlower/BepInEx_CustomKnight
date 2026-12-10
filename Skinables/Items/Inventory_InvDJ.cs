using UnityEngine;
using System;
using System.Collections.Generic;
using static Satchel.GameObjectUtils;
namespace BepInEx_CustomKnight {
    internal class InvDJ : Skinable_Sprite
    {
        public static string Name = "Inventory/DJump";
        public InvDJ() : base(Name) { }
        internal override void SaveDefaultTexture()
        {
            GameObject sd = SkinManager.equipment.FindGameObjectInChildren("Double Jump");
            ckTex.defaultSprite = sd.GetComponent<SpriteRenderer>().sprite;
        }
        internal override void ApplySprite(Sprite sprite)
        {
            GameObject sd = SkinManager.equipment.FindGameObjectInChildren("Double Jump");
            sd.GetComponent<SpriteRenderer>().sprite = sprite;
        }
    }
}
