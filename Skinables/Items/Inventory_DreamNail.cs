using UnityEngine;
using System;
using System.Collections.Generic;
using static Satchel.GameObjectUtils;
namespace BepInEx_CustomKnight {
    internal class DreamNail : Skinable_Sprite
    {
        internal string nailname;
        public DreamNail(string name) : base(name)
        {
            nailname = name;
        }

        internal override void SaveDefaultTexture()
        {
            GameObject dreamnail = SkinManager.invitem.FindGameObjectInChildren("Dream Nail");
            if (nailname.EndsWith("0"))
            {
                ckTex.defaultSprite = dreamnail.GetComponent<InvItemDisplay>().inactiveSprite;
            }
            if (nailname.EndsWith("1"))
            {
                ckTex.defaultSprite = dreamnail.GetComponent<InvItemDisplay>().activeSprite;
            }
        }
        internal override void ApplySprite(Sprite sprite)
        {
            GameObject dreamnail = SkinManager.invitem.FindGameObjectInChildren("Dream Nail");
            if (nailname.EndsWith("0"))
            {
                dreamnail.GetComponent<InvItemDisplay>().inactiveSprite = sprite;
            }
            if (nailname.EndsWith("1"))
            {
                dreamnail.GetComponent<InvItemDisplay>().activeSprite = sprite;
            }
        }
    }
}
