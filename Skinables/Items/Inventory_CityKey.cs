using UnityEngine;
using System;
using System.Collections.Generic;
using static Satchel.GameObjectUtils;
namespace BepInEx_CustomKnight
{
internal class CityKey : Skinable_Sprite
{
    public static string Name = "Inventory/CityKey";
    public CityKey() : base(Name) { }
    internal override void SaveDefaultTexture()
    {
        GameObject sd = SkinManager.equipment.FindGameObjectInChildren("City Key");
        ckTex.defaultSprite = sd.GetComponent<SpriteRenderer>().sprite;
    }
    internal override void ApplySprite(Sprite sprite)
    {
        GameObject sd = SkinManager.equipment.FindGameObjectInChildren("City Key");
        sd.GetComponent<SpriteRenderer>().sprite = sprite;
    }
}
}
