using UnityEngine;
using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using Newtonsoft.Json;
using Satchel;
using static Satchel.GameObjectUtils;

namespace BepInEx_CustomKnight {
internal class SpecialCases {
  internal static bool ChildSpriteAnimatedByParent(string path) {
    if ((path.Contains("boss control") && path.Contains("shade_lord")) ||
        (path.Contains("Boss Control") && path.Contains("Shade_Lord"))) {
      CustomKnightHost.Log("Matched Special case shade_lord: " + path);
      return true;
    }
    return false;
  }

  internal static bool AllowedDontDestroyOnLoad(string goPath) {
    if (!CustomKnightHost.GlobalSettings.EnableParticleSwap) {
      return false;
    }
    return goPath.Contains("_GameManager") ||
           (goPath.Contains("_GameCameras") && !goPath.Contains("Inventory")) ||
           goPath.Contains("CameraParent");  // || goPath.Contains("_UIManager")
  }
}
}