using UnityEngine;
using System;
using System.Collections.Generic;
namespace BepInEx_CustomKnight {
    internal class Unn : Skinable_Tk2d
    {
        public static string NAME = "Unn";
        public Unn() : base(NAME) { }
        internal override Material GetMaterial()
        {
            return HeroController.instance.gameObject.GetComponent<tk2dSpriteAnimator>().GetClipByName("Slug Up").frames[0].spriteCollection.spriteDefinitions[0].material;
        }

    }
}