using UnityEngine;
using System;
using System.Collections.Generic;
namespace BepInEx_CustomKnight {
    internal class Compass : Skinable_Single
    {
        public static string NAME = "Compass";
        public Compass() : base(NAME) { }
        internal override Material GetMaterial()
        {
            GameMap Map = GameManager.instance.gameMap?.GetComponent<GameMap>();
            return Map?.compassIcon?.GetComponent<tk2dSprite>()?.GetCurrentSpriteDef()?.material;
        }
        internal override void SaveDefaultTexture()
        {
            if (material != null && material.mainTexture != null)
            {
                ckTex.defaultTex = material.mainTexture as Texture2D;
            }
            else
            {
                CustomKnightHost.Log($"skinable {name}: material is null");
            }
        }
        internal override void ApplyTexture(Texture2D tex)
        {
            if (ckTex.defaultTex == null)
            {
                //incase we do not have the default texture save it.
                ckTex.defaultTex = material.mainTexture as Texture2D;
            }
            material.mainTexture = tex;
        }

    }
}