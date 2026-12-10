using UnityEngine;
using System;
using System.Collections.Generic;
using static Satchel.GameObjectUtils;
namespace BepInEx_CustomKnight
{
internal class SimpleKey : Skinable_Sprite
{
    public static string Name = "Inventory/SimpleKey";
    public SimpleKey() : base(Name) { }
    internal override void SaveDefaultTexture()
    {
        GameObject sd = SkinManager.equipment.FindGameObjectInChildren("Simple Key");
        ckTex.defaultSprite = sd.GetComponent<SpriteRenderer>().sprite;
    }
    internal override void ApplySprite(Sprite sprite)
    {
        GameObject sd = SkinManager.equipment.FindGameObjectInChildren("Simple Key");
        sd.GetComponent<SpriteRenderer>().sprite = sprite;
    }
}
}
