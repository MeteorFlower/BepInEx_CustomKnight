using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Satchel.BetterMenus;
using Satchel;
using Modding;
using System.Linq;

using Satchel.BetterMenus;

namespace BepInEx_CustomKnight {
internal static class BetterMenu {
  internal static int selectedSkin = 0;
  internal static Menu MenuRef;

  internal static void ApplySkin() {
    if (selectedSkin < 0 || selectedSkin >= SkinManager.SkinsList.Count) {
      return;
    }

    var skinToApply = SkinManager.SkinsList[selectedSkin];
    SkinManager.SetSkinById(skinToApply.GetId());
  }

  internal static void SelectedSkin(string skinId) {
    selectedSkin = SkinManager.SkinsList.FindIndex(skin => skin.GetId() == skinId);
  }

  private static void OpenSkins() {
    IoUtils.OpenDefault(SkinManager.SKINS_FOLDER);
  }

  private static void OpenLink(string link) {
    Application.OpenURL(link);
  }
  internal static void ReloadSkins() {
    CustomKnightHost.Log("Re-applying Skin");
    // clear texture cache
    TextureCache.clearAllTextureCache();
    // clear SaveHud cache & reset
    SaveHud.ClearCache();
    // reset skin folder so the same skin can be re-applied
    SkinManager.CurrentSkin = null;
    ApplySkin();
    UpdateSkinList();
    SettingsStore.SaveGlobal();
  }

  internal static void UpdateSkinList() {
    SkinManager.getSkinNames();
    MenuRef?.Find("SelectSkinOption").updateAfter((element) => {
      ((HorizontalOption)element).Values = getSkinNameArray();
    });
    UIController.CreateUpdateGUI();
  }

  internal static string[] getSkinNameArray() {
    return SkinManager.SkinsList
        .Select(s => SkinManager.MaxLength(s.GetName(), CustomKnightHost.GlobalSettings.NameLength))
        .ToArray();
  }
  internal static Menu PrepareMenu(ModToggleDelegates toggleDelegates) {
    return new Menu("Custom Knight", new Element[] {
      Blueprints.CreateToggle(toggleDelegates, "Custom Skins", "", "Enabled", "Disabled"),
      new HorizontalOption("Select Skin",
                           "The skin will be used for current save and any new saves.",
                           getSkinNameArray(), (setting) => { selectedSkin = setting; },
                           () => selectedSkin, Id: "SelectSkinOption"),
      new TextPanel("To Add more skins, copy the skins into your Skins folder."),
      new MenuRow(
          new List<Element> {
            Blueprints.NavigateToMenu("Skin List", "Opens a list of Skins",
                                      () => SkinsList.GetMenu(MenuRef.menuScreen)),
            Blueprints.NavigateToMenu("Alternates", "Configure Alternate sheets",
                                      () => AltMenu.GetMenu(MenuRef.menuScreen)),
          },
          Id: "ApplyButtonGroup") { XDelta = 400f },
      new MenuButton("Apply Skin", "Apply The currently selected skin.", (_) => ApplySkin()),
      new MenuRow(
          new List<Element> {
            new MenuButton("Open Folder", "Open skins folder", (_) => OpenSkins()),
            new MenuButton("Reload", "Reload all skins", (_) => ReloadSkins()),
            new MenuButton("Need Help?", "Join the HK Modding Discord",
                           (_) => OpenLink("https://discord.gg/J4SV6NFxAA")),
          },
          Id: "HelpButtonGroup") { XDelta = 425f },
      new MenuRow(
          new List<Element> {
            Blueprints.NavigateToMenu("Advanced", "Advanced Settings",
                                      () => AdvancedMenu.GetMenu(MenuRef.menuScreen)),
            Blueprints.NavigateToMenu("Tools", "For skin Authors",
                                      () => AuthorsMenu.GetMenu(MenuRef.menuScreen)),
          },
          Id: "SubMenuGroup") { XDelta = 425f },
    });
  }
  /// <summary>
  /// Runtime enable/disable behind the "Custom Skins" toggle. The Modding API
  /// unloaded the whole mod; here the plugin stays loaded, so this replays the
  /// same hook-up/hook-down work around the skin pipeline.
  /// </summary>
  private static void SetModEnabled(bool enabled) {
    if (CustomKnightHost.ModEnabled == enabled) {
      return;
    }

    CustomKnightHost.ModEnabled = enabled;
    try {
      if (enabled) {
        SaveHud.Hook();
        CustomKnightHost.RaiseOnInit();
        if (CustomKnightHost.GlobalSettings.SwapperEnabled) {
          if (!SwapperHost.swapManager.enabled) {
            SwapperHost.toggleSwap(true);
          }
        } else if (SwapperHost.swapManager.enabled) {
          SwapperHost.toggleSwap(false);
        }

        var configured = CustomKnightHost.GlobalSettings.DefaultSkin;
        if (string.IsNullOrEmpty(configured)) {
          configured = SkinManager.DEFAULT_SKIN;
        }

        var skin = SkinManager.GetSkinById(configured);
        if (skin != null) {
          SkinManager.CurrentSkin = skin;
        }

        SkinEngine.LoadSkin("Menu.Enable");
      } else {
        // CustomKnight.Unload + SkinManager.Unload: drop the save-HUD hook,
        // switch CurrentSkin to Default, apply it (including the swap reset),
        // then unhook the skinable hooks and the swapper.
        SaveHud.UnHook();
        var def = SkinManager.GetDefaultSkin();
        if (def != null) {
          SkinManager.CurrentSkin = def;
          try {
            SwapperHost.swapManager.SkinChangeSwap(def);
          } catch (Exception e) {
            CustomKnightHost.LogError("[BetterMenu] resetting swaps failed: " + e);
          }
        }

        // CustomKnight.Unload unconditionally unhooks the swapper; the manager
        // installs Hook() in its constructor even when the option is off.
        SwapperHost.toggleSwap(false);

        SkinEngine.ResetAll("Menu.Disable");
        CustomKnightHost.RaiseOnUnload();
      }
    } catch (Exception e) {
      CustomKnightHost.Log("[BetterMenu] toggling Custom Skins failed: " + e);
    }
  }

  internal static MenuScreen GetMenu(MenuScreen lastMenu, ModToggleDelegates? toggleDelegates) {
    if (MenuRef == null) {
      // The Modding API always supplied real toggle delegates; synthesise a
      // set that actually enables/disables the skin pipeline.
      var toggle = toggleDelegates ?? new ModToggleDelegates {
        EnableMod = () => SetModEnabled(true),
        DisableMod = () => SetModEnabled(false),
        GetModEnabled = () => CustomKnightHost.ModEnabled,
      };
      MenuRef = PrepareMenu(toggle);
    }
    // Subscribe once: OnBuilt fires on every open (see the shim), and repeated
    // GetMenu calls must not stack handlers. The handler syncs the spinner to
    // the applied skin before the widgets render.
    if (!_onBuiltSubscribed) {
      _onBuiltSubscribed = true;
      MenuRef.OnBuilt += (_, Element) => {
        if (SkinManager.CurrentSkin != null) {
          SelectedSkin(SkinManager.CurrentSkin.GetId());
          var option = MenuRef.Find("SelectSkinOption") as HorizontalOption;
          if (option != null) {
            // updateAfter saves the setting and re-renders the value text.
            option.updateAfter(o => { ((HorizontalOption)o).Values = getSkinNameArray(); });
          }
        }
      };
    }
    return MenuRef.GetMenuScreen(lastMenu);
  }

  private static bool _onBuiltSubscribed;
}
}