using System;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace BepInEx_CustomKnight {
[BepInPlugin("local.hk.bepinex_customknight", "Custom Knight", Version)]
public sealed class Plugin : BaseUnityPlugin {
  internal static Plugin Instance;
  internal static ManualLogSource Log;

  internal const string Version = "0.1.0";

  private Harmony _harmony;

  private void Awake() {
    Instance = this;
    Log = Logger;
    Log.LogInfo($"BepInEx_CustomKnight {Version} starting");

    _harmony = new Harmony("local.hk.bepinex_customknight");
    PatchHelper.TryPatch(_harmony, typeof(HeroController), "Start", null,
                         nameof(LifecyclePatches.HeroStartPostfix));
    // AfterSavegameLoad fires once the save has actually been read and applied
    // (SetLoadedGameData sets profileID/PlayerData there). Hooking LoadGame's
    // callback instead would fire before that and on failed loads too.
    PatchHelper.TryPatch(_harmony, typeof(GameManager), "SetLoadedGameData",
                         new[] { typeof(SaveGameData), typeof(int) },
                         nameof(LifecyclePatches.SetLoadedGameDataPostfix));
    ModHooksPatches.PatchLanguageGet(_harmony);
    ModHooksPatches.PatchHeroUpdate(_harmony);

    // Original CustomKnight: dumpManager/swapManager are static fields, so both
    // are constructed when the type loads, before the mod raises OnInit. That
    // order matters: SwapManager.Hook() subscribes LanguageGetHook first, and
    // Charm's OnInit handler (which rewrites charm names) subscribes after it.
    // The translation's SwapperHost is lazy, so touch it here to preserve the
    // subscription order. Construct it regardless of SwapperEnabled (the
    // original does; only enabled/active are gated), and do not let a swapper
    // failure abort the whole plugin.
    try {
      _ = SwapperHost.dumpManager;
      _ = SwapperHost.swapManager;
    } catch (Exception e) {
      Log.LogError("[Awake] swapper construction failed: " + e);
    }

    // Original order: the mod constructor subscribes every Skinable_Hook, then
    // Modding raises OnInit after initialisation. The translation's registry is a static
    // field constructed lazily on first touch, so touch it explicitly here:
    // otherwise Charm/Geo/DeathNail never subscribe and no hook is installed.
    var skinableCount = SkinManager.Skinables.Count;
    CustomKnightHost.RaiseOnInit();

    // Original CustomKnight.Initialize order: SaveHud.Hook() while initialising,
    // then directory/skin discovery, then LoadAll + preload population.
    SaveHud.Hook();
    CinematicsManager.Hook();
    SpriteFlashManager.Hook();

    SkinEngine.Initialize();

    // Original CustomKnight.Initialize: enable the swapper when configured.
    if (CustomKnightHost.GlobalSettings.SwapperEnabled) {
      SwapperHost.swapManager.enabled = true;
      SwapperHost.swapManager.active = true;
    }

    SaveHud.LoadAll();
    InputListener.Start();
    // The settings screens are reachable with F8 whether or not the pause-menu
    // skin list is enabled, so their dismissal hooks must always be installed.
    Satchel.BetterMenus.BetterMenuScreen.InstallHideHooks();
    if (CustomKnightHost.GlobalSettings.EnablePauseMenu) {
      UIController.EnableMenu();
    }

    Preloads.Start(this);

    // Original: if GenerateDefaultSkin, start dumping the vanilla textures.
    if (CustomKnightHost.GlobalSettings.GenerateDefaultSkin) {
      DefaultSkin.SaveSkin();
    } else {
      DefaultSkin.isGeneratingDefaultSkin = false;
    }

    Log.LogInfo($"Ready. skinables={skinableCount}. F8 = settings.");
  }

  private void Update() {
    try {
      // F8 opens the Custom Knight settings pages. The original reached them
      // through the Modding API's mod list, which does not exist under plain
      // BepInEx; this hotkey is the host for the same menu tree. Only respond
      // while the game is paused (the pause screen already shows the cursor).
      if (Input.GetKeyDown(KeyCode.F8) && GameManager.instance != null &&
          GameManager.instance.isPaused) {
        if (Satchel.BetterMenus.BetterMenuNavigator.IsOpen) {
          Satchel.BetterMenus.BetterMenuNavigator.Close();
        } else {
          Satchel.BetterMenus.BetterMenuNavigator.Show(BetterMenu.GetMenu(null, null));
        }
      }

      if (Input.GetKeyDown(KeyCode.Escape) && Satchel.BetterMenus.BetterMenuNavigator.IsOpen) {
        // Leave the current settings screen: a submenu returns to its parent,
        // the top level closes.
        Satchel.BetterMenus.BetterMenuNavigator.BackOrClose();
      }

      // F9/F10 shortcuts are disabled. The handlers stay here for reference.
      // if (Input.GetKeyDown(KeyCode.F9)) {
      //   SkinEngine.ResetAll("F9");
      // }
      //
      // if (Input.GetKeyDown(KeyCode.F10)) {
      //   SkinEngine.LoadSkin("F10");
      // }
    } catch (Exception e) {
      Log.LogError("[Update] " + e);
    }
  }

  private void OnApplicationQuit() {
    // Stand-in for ModHooks.ApplicationQuitHook, which the Modding API used to
    // persist OnSaveGlobal. Without this every menu toggle (preloads, save
    // huds, pause menu, swapper, Make Default, Reset Settings) is lost on exit.
    try {
      SettingsStore.SaveGlobal();
    } catch (Exception e) {
      Log.LogError("[OnApplicationQuit] " + e);
    }
  }

  private void OnDestroy() {
    try {
      SkinEngine.Dispose();
      SaveHud.UnHook();
      CinematicsManager.Unhook();
      SpriteFlashManager.Unhook();
      SwapperHooks.Uninstall();
      CustomKnightHost.RaiseOnUnload();
    } catch (Exception e) {
      Log.LogError("[OnDestroy] " + e);
    }

    _harmony?.UnpatchSelf();
  }
}
}
