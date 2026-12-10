using UnityEngine;
using System;
using System.Collections.Generic;
namespace BepInEx_CustomKnight {
    internal class Shade : Skinable_Tk2d
    {
        public static string NAME = "Shade";
        public Shade() : base(NAME) { }
        internal override Material GetMaterial()
        {
            SceneManager sm = GameManager.instance.GetSceneManager().GetComponent<SceneManager>();
            tk2dSpriteAnimator shadeAnim = sm.hollowShadeObject.GetComponent<tk2dSpriteAnimator>();
            return shadeAnim.GetClipByName("Idle").frames[0].spriteCollection.spriteDefinitions[0].material;
        }

    }
}