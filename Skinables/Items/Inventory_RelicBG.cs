using UnityEngine;
using System;
using System.Collections.Generic;
using static Satchel.GameObjectUtils;
namespace BepInEx_CustomKnight {
    internal class RelicBG : Skinable_Sprite
    {
        public static string Name = "Inventory/RelicBG";
        public RelicBG() : base(Name) { }
        internal override void SaveDefaultTexture()
        {
            GameObject bg = SkinManager.inv.FindGameObjectInChildren("trinket_backboard");
            ckTex.defaultSprite = bg.GetComponent<InvRelicBackboard>().activeSprite;
        }
        internal override void ApplySprite(Sprite sprite)
        {
            GameObject bg = SkinManager.inv.FindGameObjectInChildren("trinket_backboard");
            bg.GetComponent<InvRelicBackboard>().activeSprite = sprite;
        }
    }
}
