using System;
using HarmonyLib;
using UnityEngine;
using Modding;

namespace BepInEx_CustomKnight {
/// <summary>
/// Translation of Skin\SpriteFlashManager.cs: recolour the hero's flash effects with
/// the skin's configured colours.
///
/// The original used MonoMod hooks on SpotFlash.flashDung / flashDungQuick /
/// flashFocusHeal; all three ran orig first, so Harmony postfixes are exact.
/// </summary>
internal static class SpriteFlashManager {
  private static Harmony _harmony;

  internal static void Hook() {
    CustomKnightHost.OnInit += CustomKnight_OnInit;
    CustomKnightHost.OnUnload += CustomKnight_OnUnload;
    Install();
  }

  private static void CustomKnight_OnInit(object sender, EventArgs e) {
    Install();
  }

  private static void CustomKnight_OnUnload(object sender, EventArgs e) {
    Unpatch();
  }

  private static void Install() {
    if (_harmony != null) {
      return;
    }

    try {
      _harmony = new Harmony("local.hk.bepinex_customknight.spriteflash");

      Patch("flashDung", nameof(SpriteFlash_flashDung));
      Patch("flashDungQuick", nameof(SpriteFlash_flashDungQuick));
      Patch("flashFocusHeal", nameof(SpriteFlash_flashFocusHeal));

      Plugin.Log.LogInfo("[SpriteFlashManager] hooked");
    } catch (Exception e) {
      Plugin.Log.LogError("[SpriteFlashManager.Hook] " + e);
    }
  }

  private static void Patch(string method, string postfixName) {
    var original = AccessTools.Method(typeof(SpriteFlash), method);
    if (original == null) {
      Plugin.Log.LogWarning($"[SpriteFlashManager] SpriteFlash.{method} not found");
      return;
    }

    var postfix = AccessTools.Method(typeof(SpriteFlashManager), postfixName);
    _harmony.Patch(original, postfix: new HarmonyMethod(postfix));
  }

  internal static void Unhook() {
    CustomKnightHost.OnInit -= CustomKnight_OnInit;
    CustomKnightHost.OnUnload -= CustomKnight_OnUnload;
    Unpatch();
  }

  private static void Unpatch() {
    _harmony?.UnpatchSelf();
    _harmony = null;
  }

  private static void SpriteFlash_flashFocusHeal(SpriteFlash __instance) {
    Apply(__instance, "flashColor");
  }

  private static void SpriteFlash_flashDungQuick(SpriteFlash __instance) {
    Apply(__instance, "dungFlash");
  }

  private static void SpriteFlash_flashDung(SpriteFlash __instance) {
    Apply(__instance, "dungFlash");
  }

  /// <summary>
  /// Original: read the renderer's property block, recolour _FlashColor, write it
  /// back, using the current skin's config.
  /// </summary>
  private static void Apply(SpriteFlash self, string colourField) {
    try {
      var skin = SkinManager.GetCurrentSkin();
      if (skin == null) {
        return;
      }

      var block = ReflectionHelper.GetField<SpriteFlash, MaterialPropertyBlock>(self, "block");
      if (block == null) {
        return;
      }

      var config = skin.GetConfig();
      block.SetColor("_FlashColor",
                     colourField == "flashColor" ? config.flashColor : config.dungFlash);
      ReflectionHelper.SetField<SpriteFlash, MaterialPropertyBlock>(self, "block", block);
    } catch (Exception e) {
      Plugin.Log.LogError("[SpriteFlashManager] " + e);
    }
  }
}
}
