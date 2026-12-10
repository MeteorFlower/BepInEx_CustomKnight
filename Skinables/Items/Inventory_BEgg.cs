using UnityEngine;
using System;
using System.Collections.Generic;
using static Satchel.GameObjectUtils;
namespace BepInEx_CustomKnight {
    internal class BEgg : Skinable_Sprite
    {
        public static string Name = "Inventory/BlackEgg";
        public BEgg() : base(Name) { }
        internal override void SaveDefaultTexture()
        {
            GameObject sd = SkinManager.equipment.FindGameObjectInChildren("Trinket4");
            ckTex.defaultSprite = sd.GetComponent<SpriteRenderer>().sprite;
        }
        internal override void ApplySprite(Sprite sprite)
        {
            GameObject sd = SkinManager.equipment.FindGameObjectInChildren("Trinket4");
            sd.GetComponent<SpriteRenderer>().sprite = sprite;
        }
    }
}
