using UnityEngine;
using System;
using System.Collections.Generic;
namespace BepInEx_CustomKnight {
    internal class Knight : Skinable_Tk2d
    {
        public static string NAME = "Knight";
        public Knight() : base(NAME) { }
        internal override Material GetMaterial()
        {
            return HeroController.instance.gameObject.GetComponent<tk2dSpriteAnimator>().GetClipByName("Idle").frames[0].spriteCollection.spriteDefinitions[0].material;
        }

    }
}