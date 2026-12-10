using System;
using System.Collections.Generic;
using System.IO;
using HarmonyLib;
using Satchel;
using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.UI.SaveSlotButton;

namespace BepInEx_CustomKnight {
/// <summary>
/// Translation of Skin\Morph\SaveHud.cs: generates the save-slot HUD sheets from the
/// skin's Hud.png / OrbFull.png and applies them in the save selection screen.
///
/// The original hooks On.SaveSlotBackgrounds.GetBackground_MapZone and
/// On.UnityEngine.UI.SaveSlotButton.PresentSaveSlot (MonoMod). Both are converted
/// to Harmony: the latter is split into a prefix (work the original did before
/// calling orig) and a postfix (work it did after).
/// </summary>
internal class SaveHud {
  public static SheetItem geoIcon = new SheetItem("SaveHud/geoIcon.png", 63f, 63f);
  public static SheetItem ggSoulOrb = new SheetItem("SaveHud/ggSoulOrb.png", 338f, 163f);
  public static SheetItem hardcoreSoulOrb =
      new SheetItem("SaveHud/hardcoreSoulOrb.png", 507f, 178f);
  public static SheetItem normalHealth = new SheetItem("SaveHud/normalHealth.png", 35f, 43f);
  public static SheetItem normalSoulOrb = new SheetItem("SaveHud/normalSoulOrb.png", 21f, 21f);
  public static SheetItem soulOrbIcon = new SheetItem("SaveHud/soulOrbIcon.png", 173f, 107f);
  public static SheetItem steelHealth = new SheetItem("SaveHud/steelHealth.png", 35f, 43f);
  public static SheetItem steelSoulOrb = new SheetItem("SaveHud/steelSoulOrb.png", 21f, 21f);
  public static SheetItem brokenSteelOrb = new SheetItem("SaveHud/brokenSteelOrb.png", 480f, 176f);
  public static SheetItem defeatedBackground =
      new SheetItem("AreaBackgrounds/defeatedBackground.png", 735f, 119f);
  public static Dictionary<string, SheetItem> AreaBackgrounds = new Dictionary<string, SheetItem>();
  public static AreaBackground[] defaultAreaBackgrounds;

  private static GameObject DefeatedBackgroundGo;
  private static GameObject BrokenSteelOrbGo;
  private static bool PendingGeneration = true;
  private static Harmony _harmony;

  public static void ClearCache() {
    foreach (var zone in Enum.GetNames(typeof(GlobalEnums.MapZone))) {
      SheetItem item;
      if (AreaBackgrounds.TryGetValue(zone, out item)) {
        item.ClearCache();
      }
    }

    geoIcon.ClearCache();
    ggSoulOrb.ClearCache();
    hardcoreSoulOrb.ClearCache();
    normalHealth.ClearCache();
    normalSoulOrb.ClearCache();
    soulOrbIcon.ClearCache();
    steelHealth.ClearCache();
    steelSoulOrb.ClearCache();
  }

  public static void Hook() {
    foreach (var zone in Enum.GetNames(typeof(GlobalEnums.MapZone))) {
      AreaBackgrounds[zone] = new SheetItem($"AreaBackgrounds/{zone}.png", 0, 0);
    }

    if (_harmony != null) {
      return;
    }

    try {
      _harmony = new Harmony("local.hk.bepinex_customknight.savehud");

      // This build names the method GetBackground(MapZone); the original hook
      // target (On.SaveSlotBackgrounds.GetBackground_MapZone) came from a
      // MonoMod alias on an older build.
      var getBackground = AccessTools.Method(typeof(SaveSlotBackgrounds), "GetBackground",
                                             new[] { typeof(GlobalEnums.MapZone) });
      if (getBackground != null) {
        _harmony.Patch(getBackground,
                       postfix: new HarmonyMethod(AccessTools.Method(
                           typeof(SaveHud), nameof(SaveSlotBackgrounds_GetBackground_MapZone))));
      } else {
        Plugin.Log.LogWarning("[SaveHud] SaveSlotBackgrounds.GetBackground(MapZone) not found");
      }

      var present = AccessTools.Method(typeof(SaveSlotButton), "PresentSaveSlot");
      if (present != null) {
        _harmony.Patch(present,
                       prefix: new HarmonyMethod(AccessTools.Method(
                           typeof(SaveHud), nameof(SaveSlotButton_PresentSaveSlotPrefix))),
                       postfix: new HarmonyMethod(AccessTools.Method(
                           typeof(SaveHud), nameof(SaveSlotButton_PresentSaveSlotPostfix))));
      } else {
        Plugin.Log.LogWarning("[SaveHud] SaveSlotButton.PresentSaveSlot not found");
      }

      Plugin.Log.LogInfo("[SaveHud] hooked save-slot presentation");
    } catch (Exception e) {
      Plugin.Log.LogError("[SaveHud.Hook] " + e);
    }
  }

  public static void UnHook() {
    _harmony?.UnpatchSelf();
    _harmony = null;
  }

  /// <summary>
  /// Original hook body up to (not including) orig(self, saveStats).
  /// </summary>
  private static void SaveSlotButton_PresentSaveSlotPrefix(SaveSlotButton __instance,
                                                           SaveStats saveStats) {
    try {
      var self = __instance;
      var skin = SkinManager.GetSkinById(
          GlobalModSettings.GetSkinForProfileID(GetSlotIndex(self.saveSlot)));
      if (skin != null && skin != SkinManager.GetDefaultSkin() &&
          !skin.Exists("SaveHud/geoIcon.png") &&
          skin.Exists(SkinManager.Skinables[Hud.NAME].ckTex.fileName) &&
          skin.Exists(SkinManager.Skinables[OrbFull.NAME].ckTex.fileName)) {
        GenerateSaveHud(skin, skin.GetTexture(SkinManager.Skinables[Hud.NAME].ckTex.fileName),
                        skin.GetTexture(SkinManager.Skinables[OrbFull.NAME].ckTex.fileName));
      }

      var ggSoulOrbImage = self.ggSoulOrbCg.gameObject.GetComponent<Image>();
      ggSoulOrbImage.sprite = ggSoulOrb.GetSpriteForSkin(skin) ?? ggSoulOrbImage.sprite;
      var hardcoreImage = self.hardcoreSoulOrbCg.gameObject.GetComponent<Image>();
      hardcoreImage.sprite = hardcoreSoulOrb.GetSpriteForSkin(skin) ?? hardcoreImage.sprite;
      self.soulOrbIcon.sprite = soulOrbIcon.GetSpriteForSkin(skin) ?? self.soulOrbIcon.sprite;
      self.geoIcon.sprite = geoIcon.GetSpriteForSkin(skin) ?? self.geoIcon.sprite;

      self.mpSlots.normalSoulOrb =
          normalSoulOrb.GetSpriteForSkin(skin) ?? self.mpSlots.normalSoulOrb;
      self.mpSlots.steelSoulOrb = steelSoulOrb.GetSpriteForSkin(skin) ?? self.mpSlots.steelSoulOrb;
      self.healthSlots.normalHealth =
          normalHealth.GetSpriteForSkin(skin) ?? self.healthSlots.normalHealth;
      self.healthSlots.steelHealth =
          steelHealth.GetSpriteForSkin(skin) ?? self.healthSlots.steelHealth;

      DefeatedBackgroundGo = self.gameObject.FindGameObjectInChildren("DefeatedBackground");
      if (DefeatedBackgroundGo != null) {
        var image = DefeatedBackgroundGo.GetComponent<Image>();
        image.sprite = defeatedBackground.GetSpriteForSkin(skin) ?? image.sprite;
      }

      BrokenSteelOrbGo = self.gameObject.FindGameObjectInChildren("BrokenSteelOrb");
      if (BrokenSteelOrbGo != null) {
        var image = BrokenSteelOrbGo.GetComponent<Image>();
        image.sprite = brokenSteelOrb.GetSpriteForSkin(skin) ?? image.sprite;
      }
    } catch (Exception e) {
      Plugin.Log.LogError("[SaveHud.PresentSaveSlot prefix] " + e);
    }
  }

  /// <summary>
  /// Original hook body after orig(self, saveStats).
  /// </summary>
  private static void SaveSlotButton_PresentSaveSlotPostfix(SaveSlotButton __instance,
                                                            SaveStats saveStats) {
    try {
      var self = __instance;
      var skin = SkinManager.GetSkinById(
          GlobalModSettings.GetSkinForProfileID(GetSlotIndex(self.saveSlot)));

      if (skin == SkinManager.GetDefaultSkin() && PendingGeneration) {
        // Only the default skin gets generated content; others must ship theirs.
        var overwrite = CustomKnightHost.GlobalSettings.GenerateDefaultSkin;
        ExtractDefaultSaveHud(skin, overwrite);
        GenerateAreaBackgrounds(skin, overwrite);
        if (DefeatedBackgroundGo != null && (!defeatedBackground.Exists(skin) || overwrite)) {
          var defaultSprite = DefeatedBackgroundGo.GetComponent<Image>().sprite;
          var tex = GetFromAssemblyOrExtract(defaultSprite, defeatedBackground.path);
          defeatedBackground.texture = tex;
          defeatedBackground.Save(skin);
        }

        if (BrokenSteelOrbGo != null &&
            (!brokenSteelOrb.Exists(skin) || CustomKnightHost.GlobalSettings.GenerateDefaultSkin)) {
          var defaultSprite = BrokenSteelOrbGo.GetComponent<Image>().sprite;
          var tex = GetFromAssemblyOrExtract(defaultSprite, brokenSteelOrb.path);
          brokenSteelOrb.texture = tex;
          brokenSteelOrb.Save(skin);
        }

        PendingGeneration = false;
      }

      var currZone = !saveStats.bossRushMode ? saveStats.mapZone.ToString()
                                             : GlobalEnums.MapZone.GODS_GLORY.ToString();
      SheetItem mapzone;
      if (AreaBackgrounds.TryGetValue(currZone, out mapzone)) {
        self.background.sprite =
            mapzone.Exists(skin) ? mapzone.GetSpriteForSkin(skin) : self.background.sprite;
      }
    } catch (Exception e) {
      Plugin.Log.LogError("[SaveHud.PresentSaveSlot postfix] " + e);
    }
  }

  private static void ExtractDefaultSaveHud(ISelectableSkin skin, bool overwrite = false) {
    var sheets =
        new List<SheetItem>() { geoIcon,       ggSoulOrb,   hardcoreSoulOrb, normalHealth,
                                normalSoulOrb, soulOrbIcon, steelHealth,     steelSoulOrb };
    foreach (var sheet in sheets) {
      if (sheet.Exists(skin) && !overwrite)
        continue;
      var tex = GetFromAssemblyOrExtract(null, sheet.path);
      sheet.texture = tex;
      sheet.Save(skin);
    }
  }

  private static int GetSlotIndex(SaveSlot slot) {
    var index = 0;
    if (slot == SaveSlot.SLOT_1) {
      index = 0;
    } else if (slot == SaveSlot.SLOT_2) {
      index = 1;
    } else if (slot == SaveSlot.SLOT_3) {
      index = 2;
    } else if (slot == SaveSlot.SLOT_4) {
      index = 3;
    }

    return index;
  }

  /// <summary>
  /// Original hook captured the background table every time the game rebuilds it.
  /// </summary>
  private static void SaveSlotBackgrounds_GetBackground_MapZone(SaveSlotBackgrounds __instance) {
    try {
      defaultAreaBackgrounds = __instance.areaBackgrounds;
    } catch (Exception e) {
      Plugin.Log.LogError("[SaveHud.GetBackground_MapZone] " + e);
    }
  }

  internal static Texture2D GetFromAssemblyOrExtract(Sprite sprite, string name) {
    var tex = AssemblyUtils.GetTextureFromResources($"{name.Replace('/', '.')}");
    if (tex != null) {
      CustomKnightHost.Log($"Extracting {name} from Assembly Resource");
    } else if (sprite != null) {
      CustomKnightHost.Log($"Extracting {name} from Default Sprite");
      tex = SpriteUtils.ExtractTextureFromSprite(sprite);
    }

    return tex;
  }

  public static void GenerateAreaBackgrounds(ISelectableSkin skin, bool overwrite = false) {
    if (defaultAreaBackgrounds == null) {
      return;
    }

    for (var i = 0; i < defaultAreaBackgrounds.Length; i++) {
      var areaName = defaultAreaBackgrounds[i].areaName.ToString();
      SheetItem item;
      if (!AreaBackgrounds.TryGetValue(areaName, out item)) {
        continue;
      }

      if (!item.Exists(skin) || overwrite) {
        var tex = GetFromAssemblyOrExtract(defaultAreaBackgrounds[i].backgroundImage, item.path);
        item.texture = tex;
        item.Save(skin);
      }
    }
  }

  public static void GenerateSaveHud(Texture2D Hudpng, Texture2D OrbFull) {
    GenerateSaveHud(SkinManager.CurrentSkin, Hudpng, OrbFull);
  }

  public static void GenerateSaveHud(ISelectableSkin skin, Texture2D Hudpng, Texture2D OrbFull) {
    if (skin == null || Hudpng == null || OrbFull == null) {
      return;
    }

    var fHudpng = Hudpng.Flip(true, true);
    if (!geoIcon.Exists(skin)) {
      geoIcon.useImage(fHudpng, 0f, 553f, 60f, 68f, false, false);
      geoIcon.rotateTexture(false);
      geoIcon.CorrectScale(1.1f, 3);
      geoIcon.Save(skin);
    }

    if (!ggSoulOrb.Exists(skin)) {
      ggSoulOrb.useImage(fHudpng, 1507f, 1297f, 167f, 345f, false, false);
      ggSoulOrb.rotateTexture(false);
      ggSoulOrb.CorrectScale(2f);
      ggSoulOrb.texture = ggSoulOrb.texture.GetCropped(
          new Rect(0, 75, ggSoulOrb.size.width, ggSoulOrb.size.height));
      ggSoulOrb.Overlay(SheetItem.ScaleTexture(OrbFull, 125, 125), 83, 58);
      ggSoulOrb.Save(skin);
    }

    if (!hardcoreSoulOrb.Exists(skin)) {
      hardcoreSoulOrb.useImage(fHudpng, 0f, 1847f, 501f, 201f, false, false);
      hardcoreSoulOrb.texture = hardcoreSoulOrb.texture.Flip(false, true);
      hardcoreSoulOrb.CorrectScale();
      hardcoreSoulOrb.Overlay(SheetItem.ScaleTexture(OrbFull, 109, 109), 128, 81);
      hardcoreSoulOrb.Save(skin);
    }

    if (!normalHealth.Exists(skin)) {
      normalHealth.useImage(fHudpng, 275f, 813f, 65f, 59f, false, false);
      normalHealth.rotateTexture(false);
      normalHealth.CorrectScale();
      normalHealth.Save(skin);
    }

    if (!normalSoulOrb.Exists(skin)) {
      normalSoulOrb.useImage(fHudpng, 75f, 681f, 45f, 48f, false, false);
      normalSoulOrb.rotateTexture(true);
      normalSoulOrb.CorrectScale();
      normalSoulOrb.Save(skin);
    }

    if (!soulOrbIcon.Exists(skin)) {
      soulOrbIcon.useImage(fHudpng, 1360f, 1621f, 147f, 246f, false, false);
      soulOrbIcon.rotateTexture(false);
      soulOrbIcon.CorrectScale(1.1f, 5);
      soulOrbIcon.Overlay(SheetItem.ScaleTexture(OrbFull, 82, 82), 52, 42);
      soulOrbIcon.Save(skin);
    }

    if (!steelHealth.Exists(skin)) {
      steelHealth.useImage(fHudpng, 275f, 813f, 65f, 59f, false, false);
      steelHealth.rotateTexture(false);
      steelHealth.CorrectScale();
      steelHealth.Save(skin);
    }

    if (!steelSoulOrb.Exists(skin)) {
      steelSoulOrb.useImage(fHudpng, 75f, 681f, 45f, 48f, false, false);
      steelSoulOrb.rotateTexture(true);
      steelSoulOrb.CorrectScale();
      steelSoulOrb.Save(skin);
    }

    if (!brokenSteelOrb.Exists(skin)) {
      brokenSteelOrb.useImage(fHudpng, 1025f, 1860f, 480f, 201f, false, false);
      brokenSteelOrb.texture = brokenSteelOrb.texture.Flip(false, true);
      brokenSteelOrb.CorrectScale();
      brokenSteelOrb.Save(skin);
    }
  }

  internal static void LoadAll() {
    for (var i = 0; i < 4; i++) {
      var skin = SkinManager.GetSkinById(GlobalModSettings.GetSkinForProfileID(i));
      SheetItem.PreloadForSkin(skin);
    }
  }
}
}
