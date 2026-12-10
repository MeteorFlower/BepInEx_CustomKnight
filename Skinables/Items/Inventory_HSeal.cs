using UnityEngine;
using System;
using System.Collections.Generic;
using static Satchel.GameObjectUtils;
namespace BepInEx_CustomKnight {
    internal class HSeal : Skinable_Sprite
    {
        public static string Name = "Inventory/HSeal";
        public HSeal() : base(Name) { }
        internal override void SaveDefaultTexture()
        {
            GameObject sd = SkinManager.equipment.FindGameObjectInChildren("Trinket2");
            ckTex.defaultSprite = sd.GetComponent<SpriteRenderer>().sprite;
        }
        internal override void ApplySprite(Sprite sprite)
        {
            GameObject sd = SkinManager.equipment.FindGameObjectInChildren("Trinket2");
            sd.GetComponent<SpriteRenderer>().sprite = sprite;
        }
    }
}
