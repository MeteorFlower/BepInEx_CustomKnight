using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using HarmonyLib;
using TeamCherry.Cinematics;
using UnityEngine.Video;
using static Satchel.IoUtils;

namespace BepInEx_CustomKnight {
/// <summary>
/// Translation of Skin\Cinematics\CinematicsManager.cs.
///
/// The original hooked On.CinematicSequence.Update, the MonoMod-generated
/// XB1CinematicVideoPlayer.ctor, and HKMirror's get_EmbeddedVideoClip. The
/// current build ships TeamCherry.Cinematics with CinematicVideoPlayer /
/// EmbeddedCinematicVideoPlayer instead, so the ctor hook targets
/// EmbeddedCinematicVideoPlayer and the rest is Harmony.
/// </summary>
internal static class CinematicsManager {
  internal static Dictionary<string, Cinematic> Cinematics =
      new Dictionary<string, Cinematic> { { "Prologue", new Cinematic("Prologue") },
                                          { "Intro", new Cinematic("Intro") },
                                          { "StagTunnelRun", new Cinematic("StagTunnelRun") },
                                          { "CharmSlugKiss", new Cinematic("CharmSlugKiss") },
                                          { "Nailsmith", new Cinematic("Nailsmith") },
                                          { "NailsmithPaint", new Cinematic("NailsmithPaint") },
                                          { "Blacksmith", new Cinematic("Blacksmith") },
                                          { "FinalA", new Cinematic("FinalA") },
                                          { "FinalB", new Cinematic("FinalB") },
                                          { "FinalC", new Cinematic("FinalC") },
                                          { "FinalD", new Cinematic("FinalD") },
                                          { "FinalE", new Cinematic("FinalE") },
                                          { "MrMushroom", new Cinematic("MrMushroom") },
                                          { "Telescope", new Cinematic("Telescope") },
                                          { "Fountain", new Cinematic("Fountain") },
                                          { "MaskShatter", new Cinematic("MaskShatter") } };

  private static Harmony _harmony;

  internal static void Hook() {
    if (_harmony != null) {
      return;
    }

    try {
      _harmony = new Harmony("local.hk.bepinex_customknight.cinematics");

      var update = AccessTools.Method(typeof(CinematicSequence), "Update");
      if (update != null) {
        _harmony.Patch(update, prefix: new HarmonyMethod(AccessTools.Method(
                                   typeof(CinematicsManager), nameof(CinematicSequence_Update))));
      }

      var getClip =
          AccessTools.PropertyGetter(typeof(CinematicVideoReference), "EmbeddedVideoClip");
      if (getClip != null) {
        _harmony.Patch(getClip, postfix: new HarmonyMethod(AccessTools.Method(
                                    typeof(CinematicsManager), nameof(EmbeddedVideoClipPostfix))));
      }

      var ctor = AccessTools.Constructor(typeof(EmbeddedCinematicVideoPlayer),
                                         new[] { typeof(CinematicVideoPlayerConfig) });
      if (ctor != null) {
        _harmony.Patch(ctor, postfix: new HarmonyMethod(AccessTools.Method(
                                 typeof(CinematicsManager), nameof(VideoPlayerCtorPostfix))));
      }

      Plugin.Log.LogInfo("[Cinematics] hooked");
    } catch (Exception e) {
      Plugin.Log.LogError("[Cinematics.Hook] " + e);
    }
  }

  internal static void Unhook() {
    _harmony?.UnpatchSelf();
    _harmony = null;
  }

  private static bool GetCiematicSafely(string name, out Cinematic cinematic) {
    if (Cinematics.TryGetValue(name, out cinematic)) {
      return true;
    }

    CustomKnightHost.Log($"Cinematic '{name}' not implemented in CustomKnight");
    return false;
  }

  public static bool HasCinematic(string CinematicName) {
    var cinematicUrl = GetCinematicUrl(CinematicName);
    return cinematicUrl.Length > 0;
  }

  /// <summary>
  /// Original XB1CinematicVideoPlayer_ctor: swap in the skin's .webm for a
  /// known cinematic. The original identified the cinematic by
  /// VideoClip.originalPath; the new build hands the reference straight to the
  /// player's config, so key off VideoFileName, the exact name the original's
  /// EmbeddedVideoClip hook also uses. The original only acted when the base
  /// ctor had just assigned a clip (streamed StreamingAssets playback leaves
  /// clip null and was not handled there either), so keep that guard.
  /// </summary>
  private static void VideoPlayerCtorPostfix(EmbeddedCinematicVideoPlayer __instance,
                                             CinematicVideoPlayerConfig config) {
    try {
      // Harmony injects the original ctor argument; Config is protected on the
      // base class, so never rely on reflecting it after the fact.
      var reference = config != null ? config.VideoReference : null;
      if (reference == null) {
        return;
      }

      Cinematic cinematic;
      if (!GetCiematicSafely(reference.VideoFileName, out cinematic)) {
        return;
      }

      var videoPlayer = AccessTools.Field(typeof(EmbeddedCinematicVideoPlayer), "videoPlayer")
                            ?.GetValue(__instance) as VideoPlayer;
      if (videoPlayer == null || videoPlayer.clip == null) {
        return;
      }

      cinematic.player = __instance;
      var url = SkinURL(cinematic.ClipName);
      if (url.Length > 0) {
        videoPlayer.clip = null;
        videoPlayer.url = url;
        videoPlayer.Prepare();
      }
    } catch (Exception e) {
      Plugin.Log.LogError("[Cinematics.ctor] " + e);
    }
  }

  /// <summary>
  /// HKMirror's get_EmbeddedVideoClip hook. Original body:
  ///   var originalVideo = orig(self);
  ///   if (originalVideo != null) cinematic.OriginalVideo = originalVideo;
  ///   return cinematic.OriginalVideo;
  /// i.e. it caches the vanilla clip and keeps returning the cached one even
  /// when the game's getter stops handing it back.
  /// </summary>
  private static void EmbeddedVideoClipPostfix(CinematicVideoReference __instance,
                                               ref VideoClip __result) {
    try {
      if (__instance == null) {
        return;
      }

      Cinematic cinematic;
      if (GetCiematicSafely(__instance.VideoFileName, out cinematic)) {
        if (__result != null) {
          cinematic.OriginalVideo = __result;
        }

        __result = cinematic.OriginalVideo;
      }
    } catch (Exception e) {
      Plugin.Log.LogError("[Cinematics.EmbeddedVideoClip] " + e);
    }
  }

  /// <summary>
  /// Original CinematicSequence_Update: keep framesSinceBegan at 11 once the
  /// replacement video has played out, so the sequence does not advance early.
  /// </summary>
  private static void CinematicSequence_Update(CinematicSequence __instance) {
    try {
      var reference = AccessTools.Field(typeof(CinematicSequence), "videoReference")
                          ?.GetValue(__instance) as CinematicVideoReference;
      if (reference == null) {
        return;
      }

      Cinematic cinematic;
      if (!GetCiematicSafely(reference.VideoFileName, out cinematic)) {
        return;
      }

      var url = SkinURL(cinematic.ClipName);
      if (url.Length == 0) {
        return;
      }

      var framesField = AccessTools.Field(typeof(CinematicSequence), "framesSinceBegan");
      if (framesField == null) {
        return;
      }

      if (cinematic.player != null) {
        var videoPlayer = AccessTools.Field(typeof(EmbeddedCinematicVideoPlayer), "videoPlayer")
                              ?.GetValue(cinematic.player) as VideoPlayer;
        if (videoPlayer != null) {
          framesField.SetValue(__instance,
                               (ulong)videoPlayer.frame < videoPlayer.frameCount - 1 ? 0 : 11);
        } else {
          framesField.SetValue(__instance, 0);
        }
      } else {
        framesField.SetValue(__instance, 0);
      }
    } catch (Exception e) {
      Plugin.Log.LogError("[Cinematics.Update] " + e);
    }
  }

  private static string SkinURL(string clipName) {
    var skin = SkinManager.CurrentSkin;
    if (skin != null && skin.HasCinematic(clipName)) {
      return skin.GetCinematicUrl(clipName);
    }

    return GetCinematicUrl(clipName);
  }

  public static string GetCinematicUrl(string CinematicName) {
    EnsureDirectory($"{SkinManager.DATA_DIR}/Cinematics/");
    var path = "";
    var file = $"{SkinManager.DATA_DIR}/Cinematics/{CinematicName}".Replace("\\", "/");
    if (File.Exists(file + ".webm")) {
      path = file + ".webm";
    }

    CustomKnightHost.LogFine("[GetCinematicUrl]" + CinematicName + ":" + path);
    return path;
  }
}
}
