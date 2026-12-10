using System;
using HarmonyLib;

namespace BepInEx_CustomKnight {
internal static class PatchHelper {
  internal static void TryPatch(Harmony harmony, Type type, string methodName, Type[] args,
                                string postfixName) {
    try {
      var original = args == null ? AccessTools.Method(type, methodName)
                                  : AccessTools.Method(type, methodName, args);

      if (original == null) {
        Plugin.Log.LogWarning($"[Patch] target not found: {type.FullName}.{methodName}");
        return;
      }

      var postfix = AccessTools.Method(typeof(LifecyclePatches), postfixName);
      if (postfix == null) {
        Plugin.Log.LogError($"[Patch] postfix not found: {postfixName}");
        return;
      }

      harmony.Patch(original, postfix: new HarmonyMethod(postfix));
      Plugin.Log.LogInfo($"[Patch] {type.FullName}.{methodName} patched with {postfixName}");
    } catch (Exception e) {
      Plugin.Log.LogError($"[Patch] {type.FullName}.{methodName} failed: {e}");
    }
  }
}
}
