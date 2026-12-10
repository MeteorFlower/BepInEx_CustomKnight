using UnityEngine;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using System;
using System.Collections.Generic;
using static Satchel.FsmUtil;
using static Satchel.GameObjectUtils;
namespace BepInEx_CustomKnight {
    internal class MAQ : Skinable_Sprite
    {
        internal string Name;
        public MAQ(string name) : base(name)
        {
            Name = name;
        }
        internal override void SaveDefaultTexture()
        {

            PlayMakerFSM eqfsm = SkinManager.equipment.LocateMyFSM("Build Equipment List");
            switch (Name)
            {
                case "Inventory/Map":
                    ckTex.defaultSprite = eqfsm.GetAction<SetSpriteRendererSprite>("Map", 1).sprite.Value as Sprite;
                    break;
                case "Inventory/Quill":
                    ckTex.defaultSprite = eqfsm.GetAction<SetSpriteRendererSprite>("Quill", 1).sprite.Value as Sprite;
                    break;
                case "Inventory/MapQuill":
                    ckTex.defaultSprite = eqfsm.GetAction<SetSpriteRendererSprite>("Map and Quill", 1).sprite.Value as Sprite;
                    break;
                default:
                    break;
            }
        }
        internal override void ApplySprite(Sprite sprite)
        {
            PlayMakerFSM eqfsm = SkinManager.equipment.LocateMyFSM("Build Equipment List");
            switch (Name)
            {
                case "Inventory/Map":
                    eqfsm.GetAction<SetSpriteRendererSprite>("Map", 1).sprite.Value = sprite;
                    break;
                case "Inventory/Quill":
                    eqfsm.GetAction<SetSpriteRendererSprite>("Quill", 1).sprite.Value = sprite;
                    break;
                case "Inventory/MapQuill":
                    eqfsm.GetAction<SetSpriteRendererSprite>("Map and Quill", 1).sprite.Value = sprite;
                    break;
                default:
                    break;
            }
        }
    }
}
