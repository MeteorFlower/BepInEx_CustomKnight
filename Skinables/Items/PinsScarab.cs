using UnityEngine;
using System;
using System.Collections.Generic;
namespace BepInEx_CustomKnight {
    internal class PinsScarab : Skinable_Sprite
    {
        public static string NAME = "PinsScarab";
        public PinsScarab() : base(PinsScarab.NAME) { }

        internal override void SaveDefaultTexture()
        {
            try
            {
                GameMap Map = GameManager.instance.gameMap?.GetComponent<GameMap>();
                ckTex.defaultSprite = Map.mapMarkersBlue[0].GetComponent<SpriteRenderer>().sprite;
            }
            catch (Exception e)
            {
                CustomKnightHost.Log($"skinable {name}: {e}");
            }
        }
        internal override void ApplySprite(Sprite sprite)
        {
            GameMap Map = GameManager.instance.gameMap?.GetComponent<GameMap>();
            foreach (var pin in Map.mapMarkersBlue)
            {
                var anim = pin.GetComponent<Animator>();
                if (anim != null)
                {
                    GameObject.Destroy(anim);
                }
                pin.GetComponent<SpriteRenderer>().sprite = sprite;
            }
        }

    }
}