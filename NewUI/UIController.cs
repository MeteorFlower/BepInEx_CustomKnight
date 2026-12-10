using UnityEngine;
using Satchel;
using static Satchel.GameObjectUtils;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

namespace BepInEx_CustomKnight {
internal static class UIController {
  private static GameObject UI, content, viewport;
  private static ScrollRect scrollRect;

  internal static Font arial;
  internal static Font perpetua;
  internal static Font trajanBold;
  internal static Font trajanNormal;
  private static float lastScrollPosition;

  private static void LoadResources() {
    foreach (Font font in Resources.FindObjectsOfTypeAll<Font>()) {
      if (font != null && font.name == "TrajanPro-Bold") {
        trajanBold = font;
      }

      if (font != null && font.name == "TrajanPro-Regular") {
        trajanNormal = font;
      }

      // Just in case for some reason the computer doesn't have arial
      if (font != null && font.name == "Perpetua") {
        perpetua = font;
      }

      foreach (string fontName in Font.GetOSInstalledFontNames()) {
        if (fontName.ToLower().Contains("arial")) {
          arial = Font.CreateDynamicFontFromOSFont(fontName, 13);
          break;
        }
      }
    }
  }
  static UIController() {
    LoadResources();
  }

  private static Font _systemFont;
  private static bool _systemFontResolved;

  /// <summary>
  /// Every label the mod draws uses a Windows system font. The game's
  /// TrajanPro assets available through Resources depend on engine load
  /// timing (null early in startup) and only carry Latin glyphs, so Chinese
  /// skin names rendered blank with them.
  /// </summary>
  internal static Font GetFontFor(string text, bool bold) {
    if (!_systemFontResolved) {
      _systemFontResolved = true;
      _systemFont = ResolveSystemFont();
    }
    if (_systemFont != null) {
      return _systemFont;
    }
    // Last resort if no OS font could be created.
    return bold ? (trajanBold ?? arial) : (trajanNormal ?? arial);
  }

  /// <summary>
  /// Builds a dynamic font whose fallback chain is the Windows default UI font
  /// followed by every installed OS font. CreateDynamicFontFromOSFont's array
  /// overload picks, per character, the first listed font that contains the
  /// glyph, so Latin text uses the system default look while any other script
  /// (CJK, Cyrillic, Arabic, and so on) resolves through the machine's own
  /// fonts. No font names are hard-coded here.
  /// </summary>
  private static Font ResolveSystemFont() {
    var ordered = new List<string>();
    var defaultUi = GetWindowsDefaultUiFontName();
    if (!string.IsNullOrEmpty(defaultUi)) {
      ordered.Add(defaultUi);
    }
    try {
      foreach (var osName in Font.GetOSInstalledFontNames()) {
        var duplicate = false;
        foreach (var existing in ordered) {
          if (string.Equals(existing, osName, StringComparison.OrdinalIgnoreCase)) {
            duplicate = true;
            break;
          }
        }
        if (!duplicate) {
          ordered.Add(osName);
        }
      }
    } catch (Exception e) {
      Plugin.Log.LogWarning("[UIController] listing OS fonts failed: " + e.Message);
    }

    if (ordered.Count == 0) {
      return null;
    }
    return Font.CreateDynamicFontFromOSFont(ordered.ToArray(), 16);
  }

  // Windows' own default UI font (the "message font"), read from the OS at
  // runtime so it follows the system language; not a hand-maintained list.
  private const int SPI_GETNONCLIENTMETRICS = 0x0029;

  [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
  private struct LogFont {
    public int lfHeight;
    public int lfWidth;
    public int lfEscapement;
    public int lfOrientation;
    public int lfWeight;
    public byte lfItalic;
    public byte lfUnderline;
    public byte lfStrikeOut;
    public byte lfCharSet;
    public byte lfOutPrecision;
    public byte lfClipPrecision;
    public byte lfQuality;
    public byte lfPitchAndFamily;
    [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
    public string lfFaceName;
  }

  [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
  private struct NonClientMetrics {
    public int cbSize;
    public int iBorderWidth;
    public int iScrollWidth;
    public int iScrollHeight;
    public int iCaptionWidth;
    public int iCaptionHeight;
    public LogFont lfCaptionFont;
    public int iSmCaptionWidth;
    public int iSmCaptionHeight;
    public LogFont lfSmCaptionFont;
    public int iMenuWidth;
    public int iMenuHeight;
    public LogFont lfMenuFont;
    public LogFont lfStatusFont;
    public LogFont lfMessageFont;
    public int iPaddedBorderWidth;
  }

  [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
  private static extern bool SystemParametersInfo(int uiAction, int uiParam,
                                                  ref NonClientMetrics pvParam, int fWinIni);

  private static string GetWindowsDefaultUiFontName() {
    try {
      var metrics = new NonClientMetrics();
      metrics.cbSize = Marshal.SizeOf(typeof(NonClientMetrics));
      if (SystemParametersInfo(SPI_GETNONCLIENTMETRICS, metrics.cbSize, ref metrics, 0)) {
        return metrics.lfMessageFont.lfFaceName;
      }
    } catch {
      // non-Windows or interop unavailable; the installed-font list still works
    }
    return null;
  }
  private static void OnSceneChange(Scene prevScene, Scene nextScene) {
    if (nextScene.name == "Menu_Title") {
      hideMenu();
    }

    // Settings screens built by the Satchel shim live on their own canvas, so
    // they need the same dismissal the skin list gets.
    Satchel.BetterMenus.BetterMenuScreen.HideAll();
  }
  // Original MonoMod hooks ran their body before orig(self), so these are
  // Harmony prefixes.
  private static void OnUnpause() {
    // These are Harmony prefixes on HeroController.UnPause/Pause: an exception
    // escaping here would skip the original method and could leave the hero's
    // input state half-restored. Never throw out of them.
    try {
      hideMenu();
      Satchel.BetterMenus.BetterMenuScreen.HideAll();
    } catch (Exception e) {
      Plugin.Log.LogError("[UIController.OnUnpause] " + e);
    }
  }
  private static void OnPause() {
    try {
      showMenu();
    } catch (Exception e) {
      Plugin.Log.LogError("[UIController.OnPause] " + e);
    }
  }

  private static HarmonyLib.Harmony _menuHarmony;

  private static void InstallPauseHooks() {
    if (_menuHarmony != null) {
      return;
    }

    try {
      _menuHarmony = new HarmonyLib.Harmony("local.hk.bepinex_customknight.uimenu");
      var pause = HarmonyLib.AccessTools.Method(typeof(HeroController), "Pause");
      var unpause = HarmonyLib.AccessTools.Method(typeof(HeroController), "UnPause");
      if (pause != null) {
        _menuHarmony.Patch(
            pause, prefix: new HarmonyLib.HarmonyMethod(
                       HarmonyLib.AccessTools.Method(typeof(UIController), nameof(OnPause))));
      }
      if (unpause != null) {
        _menuHarmony.Patch(
            unpause, prefix: new HarmonyLib.HarmonyMethod(
                         HarmonyLib.AccessTools.Method(typeof(UIController), nameof(OnUnpause))));
      }
    } catch (Exception e) {
      Plugin.Log.LogError("[UIController.InstallPauseHooks] " + e);
    }
  }

  private static void RemovePauseHooks() {
    _menuHarmony?.UnpatchSelf();
    _menuHarmony = null;
  }
  public static void EnableMenu() {
    CustomKnightHost.GlobalSettings.EnablePauseMenu = true;
    if (UI == null) {
      GenerateMenu();
    }
    InstallPauseHooks();
    UnityEngine.SceneManagement.SceneManager.activeSceneChanged += OnSceneChange;
  }

  public static void DisableMenu() {
    CustomKnightHost.GlobalSettings.EnablePauseMenu = false;
    hideMenu();
    RemovePauseHooks();
    UnityEngine.SceneManagement.SceneManager.activeSceneChanged -= OnSceneChange;
  }
  public static void GenerateMenu() {
    UI = new GameObject("UI Parent");
    var cv = UI.AddComponent<UnityEngine.Canvas>();
    cv.renderMode = RenderMode.ScreenSpaceOverlay;
    CanvasScaler scaler = UI.AddComponent<CanvasScaler>();
    scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
    scaler.referenceResolution = new Vector2(1920f, 1080f);
    UI.AddComponent<GraphicRaycaster>();
    var rt = UI.GetAddComponent<RectTransform>();
    // The Canvas component drives this root rect to the full screen; the real
    // layout lives on the viewport child below.
    rt.sizeDelta = new Vector2(300f, 1080f);
    rt.pivot = new Vector2(1f, 0f);

    scrollRect = UI.AddComponent<ScrollRect>();

    viewport = new GameObject("Viewport");
    viewport.transform.SetParent(UI.transform, false);
    var viewrt = viewport.GetAddComponent<RectTransform>();
    // 300 wide, flush with the right edge, and full canvas height (no
    // top/bottom margin) on any aspect ratio.
    viewrt.anchorMin = new Vector2(1f, 0f);
    viewrt.anchorMax = new Vector2(1f, 1f);
    viewrt.pivot = new Vector2(1f, 0.5f);
    viewrt.sizeDelta = new Vector2(300f, 0f);
    viewrt.anchoredPosition = Vector2.zero;
    var mask = viewport.AddComponent<Mask>();
    var bg = viewport.GetAddComponent<Image>();
    bg.color = new Color(0, 0, 0, 0.7f);

    CreateUpdateGUI();

    scrollRect.viewport = viewrt;
    scrollRect.horizontal = false;
    scrollRect.vertical = true;
    scrollRect.scrollSensitivity = 25f;
    scrollRect.verticalNormalizedPosition = 1f;

    GameObject.DontDestroyOnLoad(UI);
    hideMenu();
  }
  public static void hideMenu() {
    if (UI != null) {
      UI.SetActive(false);
    }
  }
  public static void showMenu() {
    if (!CustomKnightHost.GlobalSettings.EnablePauseMenu || UI == null) {
      return;
    }
    UI.SetActive(true);
  }

  public static Texture2D GetSkinIcon(ISelectableSkin skin) {
    var orbIcon = "orbicon.png";
    var orbFull = "OrbFull.png";
    var knight = "knight.png";
    if (skin.Exists(orbIcon)) {
      return skin.GetTexture(orbIcon);
    }
    Texture2D defaultOrb = Texture2D.blackTexture;

    if (skin.Exists(knight)) {
      var defaultSkin = SkinManager.GetDefaultSkin();
      if (skin.Exists(orbFull)) {
        defaultOrb = skin.GetTexture(orbFull);
      } else if (defaultSkin.Exists(orbFull)) {
        defaultOrb = defaultSkin.GetTexture(orbFull);
      }
      var tex = skin.GetTexture(knight).GetCropped(new Rect(2802f, 4096f - 3155f, 86f, 120f));
      if (defaultOrb != Texture2D.blackTexture) {
        tex = SheetItem.Overlay(defaultOrb, tex, 50, 65);
      }
      DefaultSkin.Save(tex, skin.GetId(), orbIcon, false);
      return tex;
    }

    // should never happen but still
    return defaultOrb;
  }

  public static void ApplySkin(ISelectableSkin skin) {
    UIManager.instance.TogglePauseGame();
    CustomKnightHost.GlobalSettings.AddRecentSkin(skin.GetId());
    UIController.CreateUpdateGUI();
    HeroController.instance?.GetComponent<SpriteFlash>().flashFocusHeal();
    CoroutineHelper.WaitForFramesBeforeInvoke(10, () => {
      scrollRect.verticalNormalizedPosition = 1f;
      SkinManager.SetSkinById(skin.GetId());
    });
  }

  public static void CreateUpdateGUI() {
    if (UI == null) {
      return;
    }
    if (content != null) {
      GameObject.DestroyImmediate(content);
    }
    // create new content object

    content = new GameObject("content");
    var bg = content.GetAddComponent<Image>();
    bg.raycastTarget = true;
    bg.color = Color.clear;
    content.transform.SetParent(viewport.transform, false);
    var contentrt = content.GetAddComponent<RectTransform>();
    contentrt.anchorMin = Vector2.zero;
    contentrt.anchorMax = new Vector2(1f, 0f);
    contentrt.pivot = new Vector2(1f, 0.5f);
    var group = content.AddComponent<VerticalLayoutGroup>();
    content.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
    group.childForceExpandWidth = false;
    group.childAlignment = TextAnchor.UpperCenter;
    // Equal top/bottom padding: the maximum scroll distance past the list is
    // the same at both ends. The original used 100/300, which let the list
    // scroll 200px further past the last skin than past the title.
    group.padding = new RectOffset() { top = 100, bottom = 100 };
    group.childControlHeight = false;

    scrollRect.content = contentrt;

    var title = new UIText(content, "Title", "Skin List");
    title.text.fontSize = 25;
    title.textTransform.sizeDelta = new Vector2(168f, 25f);

    var helpText = new UIText(content, "helpText", "Press F8 to show advanced settings");
    helpText.text.fontSize = 10;
    helpText.text.alignment = TextAnchor.UpperCenter;
    helpText.textTransform.sizeDelta = new Vector2(168f, 50f);

    var favSkins = new List<string>();
    favSkins.AddRange(CustomKnightHost.GlobalSettings.FavoriteSkins);
    favSkins.AddRange(CustomKnightHost.GlobalSettings.RecentSkins);
    for (var index = 0; favSkins.Count < Math.Min(CustomKnightHost.GlobalSettings.MaxSkinCache,
                                                  SkinManager.SkinsList.Count);
         index++) {
      var id = SkinManager.SkinsList[index].GetId();
      if (!favSkins.Contains(id)) {
        favSkins.Add(id);
      }
    }
    foreach (var skinId in favSkins) {
      if (!SkinManager.SkinExistsById(skinId)) {
        continue;
      }
      var skin = SkinManager.GetSkinById(skinId);
      var tex = GetSkinIcon(skin);
      var skinName = skin.GetName();
      skinName = skinName.Length > CustomKnightHost.GlobalSettings.NameLength
                     ? skinName.Substring(0, CustomKnightHost.GlobalSettings.NameLength)
                     : skinName;

      if (tex != Texture2D.blackTexture) {
        var sprite =
            Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
        var btn = content.AddButton(skinName, sprite, (e) => { ApplySkin(skin); });
      }
      var txtbtn = content.AddButton($"Name_{skinName}", skinName, (e) => { ApplySkin(skin); });
    }
    foreach (var skin in SkinManager.SkinsList) {
      if (favSkins.Contains(skin.GetId())) {
        continue;
      }
      var skinName = skin.GetName();
      skinName = skinName.Length > CustomKnightHost.GlobalSettings.NameLength
                     ? skinName.Substring(0, CustomKnightHost.GlobalSettings.NameLength)
                     : skinName;

      // Original rendered non-favourite skins as a bare text row. Keep the
      // same icon plus label layout the favourite entries use so the whole
      // list looks uniform.
      var tex = GetSkinIcon(skin);
      if (tex != Texture2D.blackTexture) {
        var sprite =
            Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
        content.AddButton(skinName, sprite, (e) => { ApplySkin(skin); });
      }
      content.AddButton($"Name_{skinName}", skinName, (e) => { ApplySkin(skin); });
    }
  }

  static UIButton AddButton(this GameObject parent, string name, Sprite sprite,
                            Action<UIButton> callback) {
    return new UIButton(parent, name, sprite, callback);
  }

  static UIButton AddButton(this GameObject parent, string name, string displayName,
                            Action<UIButton> callback) {
    return new UIButton(parent, name, displayName, callback);
  }

  internal static void ToggleSkinList() {
    if (CustomKnightHost.GlobalSettings.EnablePauseMenu) {
      DisableMenu();
      lastScrollPosition = scrollRect.verticalNormalizedPosition;
    } else {
      EnableMenu();
      showMenu();
      scrollRect.verticalNormalizedPosition = lastScrollPosition;
    }
  }
}
}
