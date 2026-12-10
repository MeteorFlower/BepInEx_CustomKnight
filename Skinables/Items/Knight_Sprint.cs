using UnityEngine;
using System;
using System.Collections.Generic;
namespace BepInEx_CustomKnight {
    internal class Sprint : Skinable_Tk2d
    {
        public static string NAME = "Sprint";
        public Sprint() : base(NAME) { }
        internal override Material GetMaterial()
        {
            return HeroController.instance.gameObject.GetComponent<tk2dSpriteAnimator>().GetClipByName("Sprint").frames[0].spriteCollection.spriteDefinitions[0].material;
        }

    }
}