using System;
using System.Collections.Generic;

namespace BepInEx_CustomKnight {
internal static class SkinLog {
  private static readonly HashSet<string> OnceKeys = new HashSet<string>(StringComparer.Ordinal);

  internal static void Once(string key, string message, bool warning = false) {
    if (!OnceKeys.Add(key)) {
      return;
    }

    if (warning) {
      Plugin.Log.LogWarning(message);
    } else {
      Plugin.Log.LogInfo(message);
    }
  }
}
}
