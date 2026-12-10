using UnityEngine;
using System;
using System.Collections.Generic;
using System.Linq;
using Satchel;
using static Satchel.GameObjectUtils;
using static Satchel.IoUtils;
namespace BepInEx_CustomKnight {
internal class PreloadedTk2dSpritesHandler {
  internal static void Hook() {
    SwapperHooks.SpriteAwoke += Tk2dSprite_Awake;
  }

  internal static void Unhook() {
    SwapperHooks.SpriteAwoke -= Tk2dSprite_Awake;
  }

  internal static void Enable() {
    SwapManager.OnApplySkinUsingProxy += SwapManager_OnApplySkinUsingProxy;
  }

  internal static void Disable() {
    SwapManager.OnApplySkinUsingProxy -= SwapManager_OnApplySkinUsingProxy;
  }

  private static void SwapManager_OnApplySkinUsingProxy(object sender, SwapEvent e) {
    var marker = e.go.GetComponent<GlobalSwapMarker>();
    var tk2d = e.go.GetComponent<tk2dSprite>();
    if (tk2d != null && marker != null && !marker.optOut) {
      Debug.Log("Swapping by path " + marker.originalPath);
      SwapperHost.swapManager.applyGlobalTk2dByPath(marker.originalPath, tk2d);
    }
  }

  private static void Tk2dSprite_Awake(tk2dSprite tk) {
    var path = tk.gameObject.scene.name + "/" + tk.gameObject.GetPath(true);
    var marker = tk.gameObject.GetAddComponent<GlobalSwapMarker>();
    marker.originalPath = path;
  }
}
}
