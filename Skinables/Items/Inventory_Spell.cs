using UnityEngine;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using System;
using System.Collections.Generic;
using static Satchel.FsmUtil;
using static Satchel.GameObjectUtils;
namespace BepInEx_CustomKnight {
    internal class InvSpell : Skinable_Sprite
    {
        internal string SpellName;
        internal int SpellLevel;
        public InvSpell(string name, int level) : base(name)
        {
            SpellName = name;
            SpellLevel = level;
        }
        internal override void SaveDefaultTexture()
        {
            if (SpellLevel > 0)
            {

                string basename = SpellName.Substring(10, SpellName.Length - 12);
                GameObject spell = SkinManager.invitem.FindGameObjectInChildren($"Spell {basename}");
                PlayMakerFSM checkfsm = spell.LocateMyFSM("Check Active");
                Sprite sprite = checkfsm.GetAction<SetSpriteRendererSprite>($"Lv {SpellLevel}", 0).sprite.Value as Sprite;
                ckTex.defaultSprite = sprite;
            }
            else
            {
                string basename = SpellName.Substring(10, SpellName.Length - 10);
                GameObject spell = SkinManager.invitem.FindGameObjectInChildren($"Spell {basename}");
                ckTex.defaultSprite = spell.GetComponent<SpriteRenderer>().sprite;
            }
        }
        internal override void ApplySprite(Sprite sprite)
        {
            if (SpellLevel > 0)
            {
                string basename = SpellName.Substring(10, SpellName.Length - 12);
                GameObject spell = SkinManager.invitem.FindGameObjectInChildren($"Spell {basename}");
                PlayMakerFSM checkfsm = spell.LocateMyFSM("Check Active");
                checkfsm.GetAction<SetSpriteRendererSprite>($"Lv {SpellLevel}", 0).sprite.Value = sprite;
            }
            else
            {
                string basename = SpellName.Substring(10, SpellName.Length - 10);
                GameObject spell = SkinManager.invitem.FindGameObjectInChildren($"Spell {basename}");
                spell.GetComponent<SpriteRenderer>().sprite = sprite;
            }

        }
    }
}
