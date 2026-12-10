using System;
using BepInEx.Logging;
using UnityEngine;

namespace Modding {
/// <summary>
/// Shim for the Hollow Knight Modding API's ModHooks. The original Custom Knight
/// subscribes to these events; here they are raised by Harmony patches on the
/// matching vanilla methods.
/// </summary>
public static class ModHooks {
  /// <summary>
  /// Raised once the save data has been read and applied. The hero may not
  /// exist yet; consumers wait for it themselves.
  /// Original signature: ModHooks.AfterSavegameLoadHook.
  /// </summary>
  public static event Action<SaveGameData> AfterSavegameLoadHook;

  /// <summary>
  /// Returns a replacement for a localized string. The result is assigned
  /// unconditionally, so returning null clears the string. Original signature:
  ///   string (string key, string sheetTitle, string orig)
  /// </summary>
  public static event Func<string, string, string, string> LanguageGetHook;

  /// <summary>
  /// Called every HeroController.Update.
  /// </summary>
  public static event Action HeroUpdateHook;

  internal static void RaiseAfterSavegameLoad(SaveGameData data) {
    try {
      AfterSavegameLoadHook?.Invoke(data);
    } catch (Exception e) {
      Log("[ModHooks] AfterSavegameLoadHook: " + e);
    }
  }

  internal static void RaiseHeroUpdate() {
    try {
      HeroUpdateHook?.Invoke();
    } catch (Exception e) {
      Log("[ModHooks] HeroUpdateHook: " + e);
    }
  }

  /// <summary>
  /// Applies every LanguageGetHook in subscription order, exactly like the
  /// original mod framework: each handler receives the value returned by the
  /// previous one. The Modding API assigns the return value unconditionally
  /// (res = toInvoke(...)), so a null return is stored as null too.
  /// </summary>
  internal static string RaiseLanguageGet(string key, string sheetTitle, string orig) {
    var result = orig;
    var hook = LanguageGetHook;
    if (hook == null) {
      return result;
    }

    foreach (var handler in hook.GetInvocationList()) {
      try {
        result = ((Func<string, string, string, string>)handler)(key, sheetTitle, result);
      } catch (Exception e) {
        Log("[ModHooks] LanguageGetHook: " + e);
      }
    }

    return result;
  }

  /// <summary>
  /// Shim for ModHooks.GetMod. The translation never needs another mod instance,
  /// so this always returns null.
  /// </summary>
  public static object GetMod(string name) {
    return null;
  }

  internal static void Log(string message) {
    BepInEx.Logging.Logger.CreateLogSource("Modding").LogInfo(message);
  }
}
}
