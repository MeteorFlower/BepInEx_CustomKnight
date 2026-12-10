using UnityEngine;
using System;
using System.Collections.Generic;
using static Satchel.GameObjectUtils;
namespace BepInEx_CustomKnight
{
internal class REgg : Skinable_Sprite
{
    public static string Name = "Inventory/RancidEgg";
    public REgg() : base(Name) { }
    internal override void SaveDefaultTexture()
    {
        GameObject sd = SkinManager.equipment.FindGameObjectInChildren("Rancid Egg");
        ckTex.defaultSprite = sd.GetComponent<SpriteRenderer>().sprite;
    }
    internal override void ApplySprite(Sprite sprite)
    {
        GameObject sd = SkinManager.equipment.FindGameObjectInChildren("Rancid Egg");
        sd.GetComponent<SpriteRenderer>().sprite = sprite;
    }
}
}
