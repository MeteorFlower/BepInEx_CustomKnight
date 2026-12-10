using System;
using Modding;

namespace BepInEx_CustomKnight {
/// <summary>
/// Mirrors the original Custom Knight lifecycle:
///   On.HeroController.Start calls resolve skin + SkinManager.LoadSkin()
///   ModHooks.AfterSavegameLoadHook calls SpriteLoader.ModifyHeroTextures()
/// The original never re-applies on every scene transition; materials are
/// shared assets that persist once written.
/// </summary>
internal static class LifecyclePatches {
  /// <summary>
  /// Original CustomKnight.HeroControllerStart: re-read the save's skin before
  /// loading, and refresh the per-profile mapping the save-slot HUD uses.
  /// </summary>
  internal static void HeroStartPostfix() {
    try {
      // Original: SaveSettings.DefaultSkin != GlobalSettings.DefaultSkin &&
      //   SaveSettings.DefaultSkin != null ? SaveSettings : GlobalSettings.
      // SaveSettings was per-save data inside the save file; the BepInEx translation
      // keeps the same value in GlobalModSettings.saveProfileSkins, so the
      // per-save lookup replaces it and the global value is the fallback.
      var profileId = GameManager.instance != null ? GameManager.instance.profileID : 1;
      var currentSkinId = GlobalModSettings.GetPerSaveSkin(profileId - 1) ??
                          CustomKnightHost.GlobalSettings.DefaultSkin;
      var skin = SkinManager.GetSkinById(currentSkinId);
      if (skin != null) {
        SkinManager.CurrentSkin = skin;
      }

      GlobalModSettings.SetSkinForProfileID(profileId, currentSkinId);
      SkinEngine.LoadSkin("HeroStart");
    } catch (Exception e) {
      Plugin.Log.LogError("[Lifecycle.HeroStart] " + e);
    }
  }

  /// <summary>
  /// Raised when a save has been read and applied (GameManager.SetLoadedGameData),
  /// after profileID/PlayerData are set. The Modding API fired its
  /// AfterSavegameLoadHook at the same point, with the SaveGameData.
  /// </summary>
  internal static void SetLoadedGameDataPostfix() {
    try {
      ModHooks.RaiseAfterSavegameLoad(null);
    } catch (Exception e) {
      Plugin.Log.LogError("[Lifecycle.SetLoadedGameData] " + e);
    }
  }
}
}
