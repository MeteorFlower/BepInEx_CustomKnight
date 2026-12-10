using UnityEngine;
using System;
using System.Collections.Generic;
using static Satchel.GameObjectUtils;
namespace BepInEx_CustomKnight
{
internal class LoveKey : Skinable_Sprite
{
    public static string Name = "Inventory/LoveKey";
    public LoveKey() : base(Name) { }
    internal override void SaveDefaultTexture()
    {
        GameObject sd = SkinManager.equipment.FindGameObjectInChildren("Love Key");
        ckTex.defaultSprite = sd.GetComponent<SpriteRenderer>().sprite;
    }
    internal override void ApplySprite(Sprite sprite)
    {
        GameObject sd = SkinManager.equipment.FindGameObjectInChildren("Love Key");
        sd.GetComponent<SpriteRenderer>().sprite = sprite;
    }
}
}
