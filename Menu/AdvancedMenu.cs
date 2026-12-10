using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Satchel.BetterMenus;
using Satchel;
using Modding;

using Satchel.BetterMenus;

namespace BepInEx_CustomKnight {
internal class AdvancedMenu {
  private static Menu MenuRef;
  private static MenuScreen MenuScreenRef;
  internal static MenuScreen GetMenu(MenuScreen lastMenu) {
    if (MenuScreenRef == null) {
      if (MenuRef == null) {
        MenuRef = PrepareMenu();
      }
      MenuScreenRef = MenuRef.GetMenuScreen(lastMenu);
    } else {
      MenuRef.returnScreen = lastMenu;
    }
    return MenuScreenRef;
  }

  private static Menu PrepareMenu() {
    var menu = new Menu("CK Advanced Options", new Element[] {
      new HorizontalOption("Swapper", "Apply skin to bosses, enemies & areas",
                           new string[] { "Disabled", "Enabled" },
                           (setting) => { SwapperHost.toggleSwap(setting == 1); },
                           () => SwapperHost.swapManager.enabled ? 1 : 0, Id: "SwapperEnabled"),
      Blueprints.HorizontalBoolOption("Preload GameObjects for Events", "(restart required)",
                                      (v) => { CustomKnightHost.GlobalSettings.Preloads = v; },
                                      () => CustomKnightHost.GlobalSettings.Preloads),
      Blueprints.HorizontalBoolOption(
          "Enable Save Huds", "(unused)",
          (v) => { CustomKnightHost.GlobalSettings.EnableSaveHuds = v; },
          () => CustomKnightHost.GlobalSettings.EnableSaveHuds),
      Blueprints.HorizontalBoolOption("Enable Pause Menu UI", "(applies immediately)",
                                      (v) => {
                                        CustomKnightHost.GlobalSettings.EnablePauseMenu = v;
                                        if (CustomKnightHost.GlobalSettings.EnablePauseMenu) {
                                          UIController.EnableMenu();
                                        } else {
                                          UIController.DisableMenu();
                                        }
                                      },
                                      () => CustomKnightHost.GlobalSettings.EnablePauseMenu),
      new MenuRow(
          new List<Element> {
            new MenuButton("Make Default", "Creates the default skin on next restart",
                           (_) => RegenerateDefaultSkin()),
            new MenuButton("Fix Skins", "Attempts to Fix Skin Structure", (_) => FixSkins()),
            new MenuButton("Reset Settings", "Reset CustomKnight Settings", (_) => ResetSettings()),
          },
          Id: "AdditonalButtonGroup") { XDelta = 425f },

    });
    return menu;
  }

  private static void Back() {
    Utils.GoToMenuScreen(MenuRef.returnScreen);
  }

  private static void RegenerateDefaultSkin() {
    CustomKnightHost.GlobalSettings.GenerateDefaultSkin = true;
    GlobalModSettings.ResetProfileSkins();
    Back();
  }

  private static void ResetSettings() {
    CustomKnightHost.GlobalSettings = new GlobalModSettings();
    if (CustomKnightHost.SaveSettings != null) {
      CustomKnightHost.SaveSettings = new SaveModSettings();
    }
    Back();
  }

  private static void FixSkins() {
    FixSkinStructure.FixSkins();
    BetterMenu.ReloadSkins();

    Back();
  }
}
}
