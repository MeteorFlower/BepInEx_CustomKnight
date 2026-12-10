using UnityEngine;
using System;
using System.Collections.Generic;
using static Satchel.GameObjectUtils;
namespace BepInEx_CustomKnight
{
internal class Brand : Skinable_Sprite
{
    public static string Name = "Inventory/Brand";
    public Brand() : base(Name) { }
    internal override void SaveDefaultTexture()
    {
        GameObject sd = SkinManager.equipment.FindGameObjectInChildren("Kings Brand");
        ckTex.defaultSprite = sd.GetComponent<SpriteRenderer>().sprite;
    }
    internal override void ApplySprite(Sprite sprite)
    {
        GameObject sd = SkinManager.equipment.FindGameObjectInChildren("Kings Brand");
        sd.GetComponent<SpriteRenderer>().sprite = sprite;
    }
}
}
