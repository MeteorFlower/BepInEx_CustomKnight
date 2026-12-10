using System.Collections;
using Satchel;
using UnityEngine;

namespace BepInEx_CustomKnight {
/// <summary>
/// Translation of InputListener.cs: polls the mod's hotkeys every frame.
/// </summary>
internal static class InputListener {
  private static Coroutine inputCoroutine;

  internal static void Start() {
    inputCoroutine = CoroutineHelper.GetRunner().StartCoroutine(ListenForInput());
  }

  private static IEnumerator ListenForInput() {
    while (true) {
      // InControl's InputManager updates every PlayerActionSet attached to it
      // (AttachPlayerActionSet in the set constructor) each frame, so no manual
      // Update call is needed here; WasPressed/ListenForBinding already work.
      if (GameManager.instance != null && GameManager.instance.isPaused) {
        if (CustomKnightHost.GlobalSettings.Keybinds.OpenSkinList.WasPressed) {
          UIController.ToggleSkinList();
        }
      }

      if (CustomKnightHost.GlobalSettings.Keybinds.ReloadSkins.WasPressed) {
        BetterMenu.ReloadSkins();
      }

      yield return new WaitForEndOfFrame();
    }
  }
}
}
