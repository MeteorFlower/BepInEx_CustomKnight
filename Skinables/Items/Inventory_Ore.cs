using UnityEngine;
using System;
using System.Collections.Generic;
using static Satchel.GameObjectUtils;
namespace BepInEx_CustomKnight {
    internal class Ore : Skinable_Sprite
    {
        public static string Name = "Inventory/Ore";
        public Ore() : base(Name) { }
        internal override void SaveDefaultTexture()
        {
            GameObject sd = SkinManager.equipment.FindGameObjectInChildren("Ore");
            ckTex.defaultSprite = sd.GetComponent<SpriteRenderer>().sprite;
        }
        internal override void ApplySprite(Sprite sprite)
        {
            GameObject sd = SkinManager.equipment.FindGameObjectInChildren("Ore");
            sd.GetComponent<SpriteRenderer>().sprite = sprite;
        }
    }
}
