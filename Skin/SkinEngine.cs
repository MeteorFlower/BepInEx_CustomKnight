using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BepInEx_CustomKnight {
/// <summary>
/// Translation of SpriteLoader (the load/apply half of the skin pipeline).
///
/// Original flow:
///   SkinManager.LoadSkin() calls SpriteLoader.Load()
///     coroutine waits for HeroController + GameManager.gameMap
///     Prepare() every skinable, decide missing/tex per skin
///     waits for CharmIconList
///     PullDefaultTextures(); Apply() every skinable
/// The only addition is the atlas re-lay-out applied when a skin predates the
/// current sprite packing (see SkinTexture / AtlasRemap), plus the
/// SkinManager.SetSkinById entry point used by the settings/menu layer.
/// </summary>
internal static class SkinEngine {
  private static int _generation;
  private static bool _initialized;

  /// <summary>
  /// Translation of the initialisation half of CustomKnight.Initialize: build the skin
  /// list, pick the configured skin, hook the savegame-load re-apply.
  /// </summary>
  internal static void Initialize() {
    if (_initialized) {
      return;
    }

    _initialized = true;

    SkinManager.SetDataDir();
    // The translation keeps the skin roots discoverable from the plugin folder as well
    // as from the original mod's folders (see SkinPaths).
    var root = SkinPaths.FindSkinRoot();
    if (root != null) {
      SkinManager.SKINS_FOLDER = root;
    }

    SkinManager.checkDirectoryStructure();
    SettingsStore.LoadAll();
    SkinManager.getSkinNames();

    // Original CustomKnight ctor: PreloadedTk2dSpritesHandler.Hook().
    // Original Initialize (which runs after the Modding API's preloads):
    // Unhook(); Enable(). In this translation the preload window is asynchronous, so
    // the Unhook/Enable pair runs when Preloads finishes (see Preloads.LoadAll)
    // to keep the same tagging window: everything awake during preloads gets a
    // GlobalSwapMarker, later awakenings do not.
    PreloadedTk2dSpritesHandler.Hook();

    // Original SkinManager.LoadSkin subscribes AfterSavegameLoadHook to
    // SpriteLoader.ModifyHeroTextures. Subscribe once so the SetLoadedGameData
    // postfix, which raises the same event, re-applies the skin after a save
    // loads. ModifyHeroTextures only runs SetHeroTex (PullDefaultTextures and
    // Apply), not LoadSprites.
    Modding.ModHooks.AfterSavegameLoadHook +=
        _ => ReapplySkin("AfterSavegameLoad");

    // Original Initialize: SkinManager.CurrentSkin =
    //   GetSkinById(GlobalSettings.DefaultSkin), then SetSkinById(that id)
    // (which also syncs the menu selection). The per-save override only applies
    // when a save loads, in HeroController.Start.
    var configured = CustomKnightHost.GlobalSettings.DefaultSkin;
    if (string.IsNullOrEmpty(configured)) {
      configured = SkinManager.DEFAULT_SKIN;
    }

    var skin = SkinManager.GetSkinById(configured);
    if (skin == null) {
      var available = SkinManager.GetInstalledSkins();
      var names = "";
      for (var i = 0; i < available.Count; i++) {
        names += (i == 0 ? "" : ", ") + available[i].GetId();
      }

      Plugin.Log.LogError(
          $"[SkinEngine] skin '{configured}' not found under '{SkinManager.SKINS_FOLDER}'. Available: {(names.Length == 0 ? "<none>" : names)}");
      return;
    }

    SkinManager.CurrentSkin = skin;
    // Original Initialize then called SkinManager.SetSkinById, which syncs the
    // menu's selected entry before any screen is built.
    BetterMenu.SelectedSkin(skin.GetId());
    Plugin.Log.LogInfo(
        $"[SkinEngine] skin '{skin.GetId()}' at '{skin.getSwapperPath()}', skinables={SkinManager.Skinables.Count}");
  }

  /// <summary>
  /// Translation of SpriteLoader.ModifyHeroTextures: re-apply without re-resolving
  /// textures from disk. Original SetHeroTex waits for LoadComplete instead of
  /// cancelling an in-flight load, so this path must not touch the load
  /// generation counter; it only defers until the current load has applied.
  /// </summary>
  internal static void ReapplySkin(string reason) {
    if (!CustomKnightHost.ModEnabled || SkinManager.CurrentSkin == null ||
        Plugin.Instance == null) {
      return;
    }

    Plugin.Instance.StartCoroutine(ReapplyRoutine(reason));
  }

  private static IEnumerator ReapplyRoutine(string reason) {
    // Original: WaitWhile(isGeneratingDefaultSkin || !LoadComplete ||
    //   HeroController == null || CharmIconList == null). A reapply arriving
    // before the first load finishes simply waits for it.
    while (!_hasLoaded || HeroController.instance == null || CharmIconList.Instance == null ||
           DefaultSkin.isGeneratingDefaultSkin) {
      yield return null;
    }

    PullDefaultTextures();
    // Original SpriteLoader.SetHeroTex: swap state is reset and re-applied on
    // this path too, not only in the full load routine.
    SkinChangeSwap();
    ApplyAll(reason);
  }

  private static bool _hasLoaded;

  internal static void LoadSkin(string reason) {
    // The F8 "Custom Skins" toggle disables the pipeline at runtime; lifecycle
    // hooks keep firing while it is off.
    if (!CustomKnightHost.ModEnabled) {
      return;
    }

    // Original SkinManager.LoadSkin resolves CurrentSkin from settings when it
    // is null (checked before every load).
    if (SkinManager.CurrentSkin == null) {
      var configured = CustomKnightHost.GlobalSettings.DefaultSkin;
      if (string.IsNullOrEmpty(configured)) {
        configured = SkinManager.DEFAULT_SKIN;
      }

      SkinManager.CurrentSkin = SkinManager.GetSkinById(configured);
    }

    if (SkinManager.CurrentSkin == null || Plugin.Instance == null) {
      return;
    }

    var generation = ++_generation;
    Plugin.Instance.StartCoroutine(LoadRoutine(generation, reason));

    // Original SkinManager.LoadSkin:
    //   On.GeoControl.Start -= geo.GeoControl_Start;
    //   On.GeoControl.Start += geo.GeoControl_Start;
    // i.e. the Geo hook is re-armed on every skin load (it self-unhooks after
    // its first run). Mirror that.
    if (SkinManager.Skinables.TryGetValue(Geo.NAME, out var geoSkinable)) {
      (geoSkinable as Geo)?.ReArm();
    }
  }

  private static IEnumerator LoadRoutine(int generation, string reason) {
    // Original SpriteLoader.Start: swap skin before waiting for the hero.
    SkinChangeSwap();

    while (generation == _generation &&
           (HeroController.instance == null || GameManager.instance == null ||
            GameManager.instance.gameMap == null)) {
      yield return null;
    }

    if (generation != _generation) {
      yield break;
    }

    PrepareAll(reason);

    // Original SetHeroTex: DefaultSkin.isGeneratingDefaultSkin must finish before
    // the skin may be written, or the dump reads back skinned textures.
    while (generation == _generation &&
           (HeroController.instance == null || CharmIconList.Instance == null ||
            DefaultSkin.isGeneratingDefaultSkin)) {
      yield return null;
    }

    if (generation != _generation) {
      yield break;
    }

    // Original SetHeroTex order: PullDefaultTextures() then Apply() everything.
    PullDefaultTextures();
    GenerateSaveHud();
    SkinChangeSwap();
    ApplyAll(reason);
    _hasLoaded = true;
  }

  /// <summary>
  /// Translation of SpriteLoader.PullDefaultTextures(): capture every skinable's vanilla
  /// texture/sprite before any skin is written, so Reset can restore it.
  /// </summary>
  private static bool _savedDefaultTextures;

  private static void PullDefaultTextures() {
    if (_savedDefaultTextures) {
      return;
    }

    var ok = 0;
    var failed = 0;
    foreach (var kvp in SkinManager.Skinables) {
      try {
        kvp.Value.SaveTexture();
        ok++;
      } catch (Exception e) {
        failed++;
        Plugin.Log.LogError($"[SkinEngine] save '{kvp.Key}' failed: {e}");
      }
    }

    // Original latches only implicitly (SkinManager.savedDefaultTextures is
    // set by the caller regardless), but a partial capture must not be cached:
    // otherwise a one-off failure never gets a retry.
    if (failed == 0) {
      _savedDefaultTextures = true;
    }

    Plugin.Log.LogInfo($"[SkinEngine] SaveTexture done: {ok} ok, {failed} failed");
  }

  /// <summary>
  /// Translation of SpriteLoader.LoadSprites()'s per-skinable texture resolution.
  /// </summary>
  private static void PrepareAll(string reason) {
    // Original LoadSprites resolves textures from a clean slate each pass.
    DestroyObjects();
    var skin = SkinManager.CurrentSkin;
    var cacheKey = skin.GetId();
    if (skin.shouldCache()) {
      TextureCache.recentSkins.Add(cacheKey);
    }

    var ok = 0;
    var failed = 0;
    var remapped = 0;
    foreach (var kvp in SkinManager.Skinables) {
      var skinable = kvp.Value;
      try {
        skinable.Prepare();

        var texture = skinable.ckTex;
        // Original: a cache hit short-circuits the disk read. The cache holds
        // the RAW decoded PNG (that is what the original cached); the remap
        // output is derived per load so cache entries stay layout-agnostic and
        // SaveHud always gets original-layout pixels.
        Texture2D raw = null;
        Dictionary<string, CustomKnightTexture> skinCache;
        CustomKnightTexture cachedTex;
        if (TextureCache.skinTextureCache.TryGetValue(cacheKey, out skinCache) &&
            skinCache.TryGetValue(texture.fileName, out cachedTex)) {
          texture.missing = cachedTex.missing;
          raw = cachedTex.tex;
        } else {
          texture.missing = !skin.Exists(texture.fileName);
          raw = texture.missing ? null : skin.GetTexture(texture.fileName);
          if (!texture.missing && skin.shouldCache()) {
            TextureCache.setSkinTextureCache(
                cacheKey, texture.fileName,
                new CustomKnightTexture(texture.fileName, false, texture.defaultTex, raw));
          }
        }

        texture.tex = raw;
        // Ownership: a cached texture belongs to TextureCache (it destroys it
        // on eviction); a freshly decoded one that was NOT cached belongs to
        // this load and must be released when the remap output replaces it.
        var rawOwned = !texture.missing && !skin.shouldCache();

        // Re-lay textures authored for the older sprite packing onto this
        // build's layout. The generated Default skin is dumped from the live
        // build, so it is never remapped.
        var supportsConfig = skin as ISupportsConfig;
        var isNewSprite = skin.GetId() == SkinManager.DEFAULT_SKIN ||
                          (supportsConfig != null && supportsConfig.GetConfig().isNewSprite);
        if (raw != null && !isNewSprite) {
          var collection = SkinTexture.CollectionFor(skinable.name);
          if (collection != null) {
            var relaid = SkinTexture.ResolveFor(raw, collection);
            if (relaid != null && !ReferenceEquals(relaid, raw)) {
              texture.tex = relaid;
              remapped++;
              if (skinable.name != Hud.NAME && rawOwned) {
                UnityEngine.Object.Destroy(raw);
              }
            }
          }
        }

        // SaveHud crops OLD-layout pixel rectangles, so it needs the raw PNG,
        // not the remap output -- cached or not.
        if (skinable.name == Hud.NAME) {
          _rawHudTexture = raw;
          _rawHudTextureOwned = rawOwned;
        }

        ok++;
      } catch (Exception e) {
        failed++;
        Plugin.Log.LogError($"[SkinEngine] prepare '{kvp.Key}' failed: {e}");
      }
    }

    TextureCache.trimTextureCache();
    Plugin.Log.LogInfo(
        $"[SkinEngine] prepare '{reason}' done: {ok} ok, {failed} failed, {remapped} atlas-remapped");
  }

  /// <summary>
  /// Translation of SpriteLoader.LoadSprites()'s SaveHud generation:
  ///   if Hud and OrbFull are present, GenerateSaveHud(currentTexture, currentTexture).
  /// The original fed it the raw skin texture; this translation must do the same, so the
  /// pre-remap textures are stashed in PrepareAll and used here. The remap
  /// output has the moved sprites painted into their NEW positions and would
  /// corrupt the old-layout crop rectangles.
  /// </summary>
  private static Texture2D _rawHudTexture;
  private static bool _rawHudTextureOwned;

  private static void GenerateSaveHud() {
    try {
      Skinable hud;
      Skinable orbFull;
      if (!SkinManager.Skinables.TryGetValue(Hud.NAME, out hud) ||
          !SkinManager.Skinables.TryGetValue(OrbFull.NAME, out orbFull)) {
        return;
      }

      if (!hud.ckTex.missing && !orbFull.ckTex.missing) {
        // SaveHud's crop rectangles are old-layout coordinates. New-layout
        // skins would sample the wrong region, so only old-layout skins (and
        // the engine's own Default, which is explicitly skipped by id) feed it.
        var skin = SkinManager.CurrentSkin as ISupportsConfig;
        var isNewSprite = SkinManager.CurrentSkin != null &&
                          (SkinManager.CurrentSkin.GetId() == SkinManager.DEFAULT_SKIN ||
                           (skin != null && skin.GetConfig().isNewSprite));
        if (!isNewSprite) {
          // The raw (pre-remap) Hud pixels: the stash when this load decoded
          // one, otherwise the cache-held raw texture the skinable points at.
          var hudPixels = _rawHudTexture ?? hud.ckTex.currentTexture;
          var orbPixels = orbFull.ckTex.currentTexture;
          SaveHud.GenerateSaveHud(hudPixels, orbPixels);
        }
      }
    } catch (Exception e) {
      Plugin.Log.LogError("[SkinEngine] GenerateSaveHud failed: " + e);
    } finally {
      // SaveHud copies the pixels it needs into its own cached Sheets. Only a
      // load-owned raw decode may be freed here; a cache-held one outlives the
      // load (TextureCache destroys it on eviction) and must not be touched.
      if (_rawHudTextureOwned && _rawHudTexture != null &&
          !ReferenceEquals(_rawHudTexture, hudCurrentTextureOrNull())) {
        UnityEngine.Object.Destroy(_rawHudTexture);
      }

      _rawHudTexture = null;
      _rawHudTextureOwned = false;
    }
  }

  private static Texture2D hudCurrentTextureOrNull() {
    Skinable hud;
    return SkinManager.Skinables.TryGetValue(Hud.NAME, out hud) ? hud.ckTex.currentTexture : null;
  }

  private static void ApplyAll(string reason) {
    var ok = 0;
    var failed = 0;
    foreach (var kvp in SkinManager.Skinables) {
      var skinable = kvp.Value;
      try {
        // Original SpriteLoader applies every skinable; a missing texture makes
        // ckTex.currentTexture fall back to defaultTex (and Skinable_Sprite
        // calls Reset()), so the previous skin is reverted rather than kept.
        skinable.Apply();
        ok++;
      } catch (Exception e) {
        failed++;
        Plugin.Log.LogError($"[SkinEngine] apply '{kvp.Key}' failed: {e}");
      }
    }

    Plugin.Log.LogInfo($"[SkinEngine] apply '{reason}' done: {ok} ok, {failed} failed");
  }

  internal static void PullDefaultTexturesForGeneration() {
    PullDefaultTextures();
  }

  /// <summary>
  /// Translation of CustomKnight.swapManager.SkinChangeSwap(SkinManager.CurrentSkin).
  /// The original calls this unconditionally on every skin load; SwapperEnabled
  /// only controls swapManager.enabled/active and hook installation, so the
  /// reset pass must still run when the option is off.
  /// </summary>
  private static void SkinChangeSwap() {
    try {
      // SpriteLoader.Start and SetHeroTex call SkinChangeSwap unconditionally.
      // The hasSwapper check is inside the manager, after
      // ObjectNameResolver.Clear, resetAllTextures and resetAndLoadGlobalSwaps;
      // gating here would skip that reset pass for skins without a Swap folder.
      if (SkinManager.CurrentSkin != null) {
        SwapperHost.swapManager.SkinChangeSwap(SkinManager.CurrentSkin);
      }
    } catch (Exception e) {
      Plugin.Log.LogError("[SkinEngine] SkinChangeSwap failed: " + e);
    }
  }

  /// <summary>
  /// Translation of SpriteLoader.DestroyObjects: releases the textures decoded for this
  /// load. Cache-owned textures are left to TextureCache, which disposes them on
  /// eviction, so repeated LoadSkin calls do not leak.
  /// </summary>
  private static void DestroyObjects() {
    // Textures owned by TextureCache are destroyed when the cache evicts them,
    // not here; destroying them would leave the cache pointing at dead objects.
    var cached = new HashSet<UnityEngine.Object>();
    foreach (var skin in TextureCache.skinTextureCache.Values) {
      foreach (var entry in skin.Values) {
        if (entry?.tex != null) {
          cached.Add(entry.tex);
        }
      }
    }

    foreach (var kvp in SkinManager.Skinables) {
      var texture = kvp.Value.ckTex;
      if (texture.tex != null && !cached.Contains(texture.tex)) {
        UnityEngine.Object.Destroy(texture.tex);
      }

      texture.tex = null;
      texture.missing = false;
    }

    _hasLoaded = false;
  }

  internal static void ResetAll(string reason) {
    foreach (var kvp in SkinManager.Skinables) {
      try {
        kvp.Value.Reset();
      } catch (Exception e) {
        Plugin.Log.LogError($"[SkinEngine] reset '{kvp.Key}' failed: {e}");
      }
    }

    Plugin.Log.LogInfo($"[SkinEngine] reset '{reason}' done");
  }

  internal static void Dispose() {
    _generation++;
    // Original CustomKnight.Unload calls SkinManager.Unload: switch to the
    // Default skin and load it, then unhook the swapper/dumper (UnloadAll only
    // resets when the hero exists; the Default re-apply covers both cases).
    try {
      var def = SkinManager.GetDefaultSkin();
      if (def != null) {
        SkinManager.CurrentSkin = def;
        SkinEngineGUIlessReset(def);
      } else {
        ResetAll("Dispose");
      }
    } catch (Exception e) {
      Plugin.Log.LogError("[SkinEngine.Dispose] " + e);
      ResetAll("Dispose");
    }

    try {
      PreloadedTk2dSpritesHandler.Disable();
      SwapperHost.swapManager.Unhook();
      SwapperHost.dumpManager.Unhook();
    } catch (Exception e) {
      Plugin.Log.LogError("[SkinEngine.Dispose swapper] " + e);
    }

    DestroyObjects();
  }

  /// <summary>
  /// Applies the Default skin synchronously enough for shutdown: its textures
  /// are already on disk, so the normal Prepare/Apply path runs without waiting
  /// for a hero. Falls back to a plain reset if the Default folder is empty.
  /// </summary>
  private static void SkinEngineGUIlessReset(ISelectableSkin def) {
    var applied = 0;
    foreach (var kvp in SkinManager.Skinables) {
      try {
        var skinable = kvp.Value;
        skinable.Prepare();
        var texture = skinable.ckTex;
        texture.missing = !def.Exists(texture.fileName);
        texture.tex = texture.missing ? null : def.GetTexture(texture.fileName);
        skinable.Apply();
        applied++;
      } catch (Exception e) {
        Plugin.Log.LogError($"[SkinEngine.Dispose apply '{kvp.Key}'] {e}");
      }
    }

    Plugin.Log.LogInfo($"[SkinEngine] dispose applied Default to {applied} skinables");
  }
}
}
