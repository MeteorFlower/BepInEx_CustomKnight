using System;
using System.Collections.Generic;
using UnityEngine;

namespace BepInEx_CustomKnight {
/// <summary>
/// Stand-in for the original CustomKnight mod class: the lifecycle
/// events every Skinable and Skinable_Hook subscribes to, the preloaded
/// GameObject table, plus the logging helpers those classes call.
///
/// The original class is a Modding API Mod; here the plugin raises the same
/// events from its own Awake/OnDestroy.
/// </summary>
internal static class CustomKnightHost {
  /// <summary>Translation of CustomKnight.Instance (used only as an event sender).</summary>
  internal static object Instance => Plugin.Instance;

  /// <summary>Translation of CustomKnight.GlobalSettings.</summary>
  internal static GlobalModSettings GlobalSettings = new GlobalModSettings();

  /// <summary>Translation of CustomKnight.SaveSettings.</summary>
  internal static SaveModSettings SaveSettings = new SaveModSettings();

  /// <summary>
  /// Runtime enable state behind the F8 "Custom Skins" toggle. The Modding API
  /// could disable the whole mod; the plugin stays loaded here, so this gates
  /// the skin pipeline instead (Reset on disable, re-apply on enable).
  /// </summary>
  internal static bool ModEnabled = true;

  /// <summary>
  /// Translation of CustomKnight.GameObjects: the preloaded scene objects the nine
  /// Preload skinables read. Populated by Skin\Preloads as soon as a GameManager
  /// exists (first gameplay scene).
  /// </summary>
  internal static readonly Dictionary<string, GameObject> GameObjects =
      new Dictionary<string, GameObject>();

  /// <summary>Raised once the plugin is initialised, before any skin is loaded.</summary>
  internal static event Action<object, EventArgs> OnInit;

  /// <summary>Raised when the plugin is torn down; every hook must unhook.</summary>
  internal static event Action<object, EventArgs> OnUnload;

  internal static void RaiseOnInit() {
    try {
      OnInit?.Invoke(null, EventArgs.Empty);
    } catch (Exception e) {
      Plugin.Log.LogError("[CustomKnightHost.OnInit] " + e);
    }
  }

  internal static void RaiseOnUnload() {
    try {
      OnUnload?.Invoke(null, EventArgs.Empty);
    } catch (Exception e) {
      Plugin.Log.LogError("[CustomKnightHost.OnUnload] " + e);
    }
  }

  internal static void Log(string message) => Plugin.Log.LogInfo(message);

  internal static void LogFine(string message) => Plugin.Log.LogDebug(message);

  internal static void LogDebug(string message) => Plugin.Log.LogDebug(message);

  internal static void LogError(string message) => Plugin.Log.LogError(message);
}
}
