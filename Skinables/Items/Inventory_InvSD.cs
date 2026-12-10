using UnityEngine;
using System;
using System.Collections.Generic;
using static Satchel.GameObjectUtils;
namespace BepInEx_CustomKnight {
    internal class InvSD : Skinable_Sprite
    {
        public static string Name = "Inventory/CRHeart";
        public InvSD() : base(Name) { }
        internal override void SaveDefaultTexture()
        {
            GameObject sd = SkinManager.equipment.FindGameObjectInChildren("Super Dash");
            ckTex.defaultSprite = sd.GetComponent<SpriteRenderer>().sprite;
        }
        internal override void ApplySprite(Sprite sprite)
        {
            GameObject sd = SkinManager.equipment.FindGameObjectInChildren("Super Dash");
            sd.GetComponent<SpriteRenderer>().sprite = sprite;
        }
    }
}
