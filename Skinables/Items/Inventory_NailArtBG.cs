using UnityEngine;
using System;
using System.Collections.Generic;
using static Satchel.GameObjectUtils;
namespace BepInEx_CustomKnight {
    internal class NailArtBG : Skinable_Sprite
    {
        public static string Name = "Inventory/ArtBG";
        public NailArtBG() : base(Name) { }
        internal override void SaveDefaultTexture()
        {
            GameObject bg = SkinManager.invitem.FindGameObjectInChildren("Art Backboard");
            ckTex.defaultSprite = bg.GetComponent<InvNailArtBackboard>().activeSprite;
        }
        internal override void ApplySprite(Sprite sprite)
        {
            GameObject bg = SkinManager.invitem.FindGameObjectInChildren("Art Backboard");
            bg.GetComponent<InvNailArtBackboard>().activeSprite = sprite;
        }
    }
}
