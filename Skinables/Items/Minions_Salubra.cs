using UnityEngine;
using System;
using System.Collections.Generic;
using HutongGames.PlayMaker;
using Satchel;
using static Satchel.Futils;
using static Satchel.FsmUtil;
using static Satchel.GameObjectUtils;

namespace BepInEx_CustomKnight {
    internal class Salubra : Skinable
    {
        public static string NAME = "Salubra";
        public Salubra() : base(NAME) { }

        internal override void ApplyTexture(Texture2D tex)
        {
            var go = HeroController.instance.gameObject.FindGameObjectInChildren("Blessing Ghost");
            if (go == null) { return; }
            var fsm = go.LocateMyFSM("Blessing Control");
            var finalGo = fsm.GetVariable<FsmGameObject>("Blessing_Ghost")?.Value;
            if (finalGo == null) { return; }
            var behaviour = finalGo.GetAddComponent<SpriteRendererMaterialPropertyBlock>();
            if (tex != null)
            {
                behaviour.SetDefault(tex);
                behaviour.enabled = true;
            }
            else
            {
                behaviour.enabled = false;
            }
        }

        internal override void SaveDefaultTexture()
        {
            var go = HeroController.instance.gameObject.FindGameObjectInChildren("Blessing Ghost");
            if (go == null) { return; }
            var fsm = go.LocateMyFSM("Blessing Control");
            var finalGo = fsm.GetVariable<FsmGameObject>("Blessing_Ghost")?.Value;
            if (finalGo == null) { return; }
            var sr = finalGo.GetComponent<SpriteRenderer>();
            if (sr == null) { return; }
            ckTex.defaultTex = sr.sprite.texture;
        }
    }
}
