using UnityEngine;
using System;
using System.Collections.Generic;
using static Satchel.GameObjectUtils;
namespace BepInEx_CustomKnight {
    internal class Heart : Skinable_Sprite
    {
        internal string HeartName;
        internal int HeartPieces;
        public Heart(string heartname, int pieces) : base(heartname)
        {
            HeartPieces = pieces;
            HeartName = heartname;
        }
        internal override void SaveDefaultTexture()
        {
            GameObject heart = SkinManager.inv.FindGameObjectInChildren("Heart Pieces");
            ckTex.defaultSprite = HeartPieces switch
            {
                0 => heart.GetComponent<SpriteRenderer>().sprite,
                _ => heart.FindGameObjectInChildren($"Pieces {HeartPieces}").GetComponent<SpriteRenderer>().sprite,
            };
        }
        internal override void ApplySprite(Sprite sprite)
        {
            GameObject heart = SkinManager.inv.FindGameObjectInChildren("Heart Pieces");
            switch (HeartPieces)
            {
                case 0:
                    heart.GetComponent<SpriteRenderer>().sprite = sprite;
                    break;
                default:
                    heart.FindGameObjectInChildren($"Pieces {HeartPieces}").GetComponent<SpriteRenderer>().sprite = sprite;
                    break;
            }
        }
    }
}
