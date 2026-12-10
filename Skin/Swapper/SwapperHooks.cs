using System;
using HarmonyLib;
using UnityEngine;

namespace BepInEx_CustomKnight {
/// <summary>
/// Replaces the three MonoMod hooks the swapper relies on with Harmony patches:
///   On.tk2dSprite.Awake is handled by HandleSpriteAwake
///   On.SetTextMeshProGameText.Awake is handled by HandleTextAwake
///   On.ActivateGameObject.DoActivateGameObject is handled by HandleActivate
///
/// The original subscribed separate handlers per subsystem (SwapManager,
/// DumpManager, PreloadedTk2dSpritesHandler); they are all postfixes here, run in
/// subscription order.
/// </summary>
internal static class SwapperHooks {
  internal static event Action<tk2dSprite> SpriteAwoke;
  internal static event Action<SetTextMeshProGameText> TextAwoke;
  internal static event Action<HutongGames.PlayMaker.Actions.ActivateGameObject> Activated;

  private static Harmony _harmony;
  private static bool _installed;

  internal static void Install() {
    if (_installed) {
      return;
    }

    _installed = true;
    try {
      _harmony = new Harmony("local.hk.bepinex_customknight.swapperhooks");

      Patch(typeof(tk2dSprite), "Awake", nameof(SpriteAwakePostfix), "tk2dSprite.Awake");
      Patch(typeof(SetTextMeshProGameText), "Awake", nameof(TextAwakePostfix),
            "SetTextMeshProGameText.Awake");
      Patch(typeof(HutongGames.PlayMaker.Actions.ActivateGameObject), "DoActivateGameObject",
            nameof(ActivatePostfix), "ActivateGameObject.DoActivateGameObject");
    } catch (Exception e) {
      Plugin.Log.LogError("[SwapperHooks.Install] " + e);
    }
  }

  internal static void Uninstall() {
    _harmony?.UnpatchSelf();
    _harmony = null;
    _installed = false;
  }

  private static void Patch(Type type, string method, string postfixName, string label) {
    var original = AccessTools.Method(type, method);
    if (original == null) {
      Plugin.Log.LogWarning($"[SwapperHooks] {label} not found");
      return;
    }

    var postfix = AccessTools.Method(typeof(SwapperHooks), postfixName);
    if (postfix == null) {
      Plugin.Log.LogError($"[SwapperHooks] postfix {postfixName} not found");
      return;
    }

    _harmony.Patch(original, postfix: new HarmonyMethod(postfix));
    Plugin.Log.LogInfo($"[SwapperHooks] hooked {label}");
  }

  // Harmony binds the patched instance by the literal name __instance.
  private static void SpriteAwakePostfix(tk2dSprite __instance) {
    try {
      SpriteAwoke?.Invoke(__instance);
    } catch (Exception e) {
      Plugin.Log.LogError("[SwapperHooks.tk2dSprite.Awake] " + e);
    }
  }

  private static void TextAwakePostfix(SetTextMeshProGameText __instance) {
    try {
      TextAwoke?.Invoke(__instance);
    } catch (Exception e) {
      Plugin.Log.LogError("[SwapperHooks.SetTextMeshProGameText.Awake] " + e);
    }
  }

  private static void ActivatePostfix(HutongGames.PlayMaker.Actions.ActivateGameObject __instance) {
    try {
      Activated?.Invoke(__instance);
    } catch (Exception e) {
      Plugin.Log.LogError("[SwapperHooks.ActivateGameObject] " + e);
    }
  }
}
}
