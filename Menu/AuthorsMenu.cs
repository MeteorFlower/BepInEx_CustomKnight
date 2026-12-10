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
internal class AuthorsMenu {
  private static Menu MenuRef;
  private static MenuScreen MenuScreenRef;

  internal static Menu PrepareMenu() {
    var menu = new Menu("Author Tools", new Element[] {
      new MenuButton("Dump", "Dumps the sprites that Swapper supports (Expect lag)",
                     (_) => ToggleDumping(), Id: "DumpButton"),
      Blueprints.HorizontalBoolOption(
          "Disable directory swap", "(restart required)",
          (v) => { CustomKnightHost.GlobalSettings.DisableDirectorySwaps = v; },
          () => CustomKnightHost.GlobalSettings.DisableDirectorySwaps),
    });

    return menu;
  }

  internal static MenuScreen GetMenu(MenuScreen lastMenu) {
    if (MenuScreenRef == null) {
      MenuRef ??= PrepareMenu();
      MenuRef.OnBuilt += (_, Element) => { SetDumpButton(); };
      MenuScreenRef = MenuRef.GetMenuScreen(lastMenu);

    } else {
      MenuRef.returnScreen = lastMenu;
    }
    return MenuScreenRef;
  }

  internal static void SetDumpButton() {
    var btn = MenuRef?.Find("DumpButton");
    btn.Name = SwapperHost.dumpManager.GetIsEnabled() ? "Dumping sprites" : "Dump sprites";
    btn.Update();
  }
  internal static void ToggleDumping() {
    if (SwapperHost.dumpManager.GetIsEnabled()) {
      // Disable
      SwapperHost.dumpManager.Unhook();
      SwapperHost.swapManager.Hook();
    } else {
      // Enable
      SwapperHost.dumpManager.Hook();
      SwapperHost.swapManager.Unhook();
      SkinManager.SetDefaultSkin();
      SwapperHost.dumpManager.DumpAllSprites();
    }
    SetDumpButton();
  }
}
}
