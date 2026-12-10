using System;
using HarmonyLib;
using Modding;
using UnityEngine;

namespace BepInEx_CustomKnight {
/// <summary>
/// Raised the events the original Custom Knight subscribes to through the
/// Modding API shim. Each of these corresponds to a ModHooks event:
///   LanguageGetHook is raised from TeamCherry.Localization.Language.Get
///   HeroUpdateHook is raised from HeroController.Update
/// (AfterSavegameLoadHook is raised from LifecyclePatches.SetLoadedGameDataPostfix.)
/// </summary>
internal static class ModHooksPatches {
  internal static void LanguageGetPostfix(string key, string sheetTitle, ref string __result) {
    try {
      __result = ModHooks.RaiseLanguageGet(key, sheetTitle, __result);
    } catch (Exception e) {
      Plugin.Log.LogError("[ModHooks.LanguageGet] " + e);
    }
  }

  internal static void HeroUpdatePrefix() {
    try {
      ModHooks.RaiseHeroUpdate();
    } catch (Exception e) {
      Plugin.Log.LogError("[ModHooks.HeroUpdate] " + e);
    }
  }

  // ---- generic Harmony helpers ------------------------------------------

  internal static void PatchLanguageGet(Harmony harmony) {
    try {
      var type = Type.GetType("TeamCherry.Localization.Language, TeamCherry.Localization") ??
                 AccessTools.TypeByName("TeamCherry.Localization.Language");
      if (type == null) {
        Plugin.Log.LogWarning("[Patch] TeamCherry.Localization.Language not found");
        return;
      }

      var original = AccessTools.Method(type, "Get", new[] { typeof(string), typeof(string) });
      if (original == null) {
        Plugin.Log.LogWarning("[Patch] Language.Get(string,string) not found");
        return;
      }

      harmony.Patch(original, postfix: new HarmonyMethod(AccessTools.Method(
                                  typeof(ModHooksPatches), nameof(LanguageGetPostfix))));
      Plugin.Log.LogInfo(
          "[Patch] TeamCherry.Localization.Language.Get patched with LanguageGetPostfix");
    } catch (Exception e) {
      Plugin.Log.LogError("[Patch] Language.Get failed: " + e);
    }
  }

  internal static void PatchHeroUpdate(Harmony harmony) {
    try {
      var original = AccessTools.Method(typeof(HeroController), "Update");
      if (original == null) {
        Plugin.Log.LogWarning("[Patch] HeroController.Update not found");
        return;
      }

      // The Modding API raises OnHeroUpdate at the START of HeroController.Update;
      // a postfix would run after the frame's movement/logic instead.
      harmony.Patch(original, prefix: new HarmonyMethod(AccessTools.Method(
                                  typeof(ModHooksPatches), nameof(HeroUpdatePrefix))));
      Plugin.Log.LogInfo("[Patch] HeroController.Update patched with HeroUpdatePrefix");
    } catch (Exception e) {
      Plugin.Log.LogError("[Patch] HeroController.Update failed: " + e);
    }
  }
}
}
