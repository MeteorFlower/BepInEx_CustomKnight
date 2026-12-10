using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Modding;

namespace BepInEx_CustomKnight {
/// <summary>
/// Shim for the Modding API's preload mechanism.
///
/// The original declares its preloads through Mod.GetPreloadNames(); the Modding
/// API loads those scenes at startup, hands the named objects to Mod.Initialize
/// and unloads them again. BepInEx has no such hook, so this does the same thing:
/// load each scene additively, grab the named child, keep it alive, unload the
/// scene. Objects are stored in CustomKnightHost.GameObjects under the same keys
/// the original uses.
/// </summary>
internal static class Preloads {
  /// <summary>Scene and object path pairs from the original GetPreloadNames.</summary>
  private static readonly(string scene, string path, string key)[] Entries = {
    ("Abyss_10", "higher_being/Dish Plat/Knight Dummy", "Cloak"),
    ("Abyss_12", "Scream 2 Get/Cutscene Knight", "Shriek"),
    ("Abyss_21", "Shiny Item DJ/Knight Cutscene", "Wings"),
    ("Crossroads_50", "Quirrel Lakeside/Sit Region/Knight Sit", "Quirrel"),
    ("Deepnest_East_12", "Hornet Blizzard Return Scene", "Hornet"),
    ("Deepnest_Spider_Town", "RestBench Spider/Webbed Knight", "Webbed"),
    ("Dream_Abyss", "End Cutscene/Dummy", "Birthplace"),
    ("GG_Vengefly", "Boss Scene Controller/Dream Entry/Knight Dream Arrival", "DreamArrival"),
    ("RestingGrounds_07", "Dream Moth/Knight Dummy", "Dreamnail"),
  };

  /// <summary>Scene + object for the Geo default texture (original Initialize).</summary>
  private const string GeoScene = "GG_Vengefly";
  private const string GeoObject = "Giant Buzzer Col";

  private static bool _done;

  internal static void Start(MonoBehaviour runner) {
    if (_done) {
      return;
    }

    _done = true;
    runner.StartCoroutine(LoadAll());
  }

  /// <summary>False until every preload (including the Geo default) is in.</summary>
  internal static bool IsReady { get; private set; }

  private static IEnumerator LoadAll() {
    if (CustomKnightHost.GlobalSettings.Preloads ||
        CustomKnightHost.GlobalSettings.GenerateDefaultSkin) {
      // The Modding API ran preloads only after the game was fully up. Loading
      // an additive game scene before that is fatal: its objects' Awake run
      // without a GameManager and the native engine crashes ("Couldn't find a
      // Game Manager" + crash handler). Wait for the first real scene with a
      // GameManager before touching anything.
      yield return new WaitUntil(() => GameManager.instance != null);

      var generateDefault = CustomKnightHost.GlobalSettings.GenerateDefaultSkin;
      foreach (var entry in Entries) {
        // GG_Vengefly supplies both the Geo default object and DreamArrival;
        // load it once instead of loading the scene twice.
        if (generateDefault && entry.scene == GeoScene && entry.key == "DreamArrival") {
          yield return Guarded(GeoScene, GeoObject, null, true, entry.path, entry.key, false);
        } else {
          yield return Guarded(entry.scene, entry.path, entry.key, false, null, null, false);
        }
      }
    }

    // Original Initialize: PreloadedTk2dSpritesHandler.Unhook(); Enable();
    // i.e. the tagging window closes once the preloads are in (immediately when
    // preloading is disabled).
    PreloadedTk2dSpritesHandler.Unhook();
    PreloadedTk2dSpritesHandler.Enable();

    IsReady = true;
    Plugin.Log.LogInfo($"[Preloads] done, objects={CustomKnightHost.GameObjects.Count}");
  }

  private static IEnumerator Guarded(string sceneName, string path, string key, bool isGeo,
                                     string path2, string key2, bool isGeo2) {
    // Iterators cannot yield from inside try/catch; run the child coroutine and
    // observe it through its own exception guard instead.
    var inner = LoadOne(sceneName, path, key, isGeo, path2, key2, isGeo2);
    while (true) {
      object current;
      try {
        if (!inner.MoveNext()) {
          yield break;
        }

        current = inner.Current;
      } catch (Exception e) {
        Plugin.Log.LogError($"[Preloads] '{sceneName}': {e}");
        yield break;
      }

      yield return current;
    }
  }

  private static IEnumerator LoadOne(string sceneName, string path, string key, bool isGeo,
                                     string path2, string key2, bool isGeo2) {
    var sceneCountBefore = UnityEngine.SceneManagement.SceneManager.sceneCount;
    var op =
        UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
    if (op == null) {
      Plugin.Log.LogWarning($"[Preloads] scene '{sceneName}' could not be loaded");
      yield break;
    }

    while (!op.isDone) {
      yield return null;
    }

    var isolated = UnityEngine.SceneManagement.SceneManager.sceneCount > sceneCountBefore;
    var scene = isolated ? UnityEngine.SceneManagement.SceneManager.GetSceneAt(
                               UnityEngine.SceneManagement.SceneManager.sceneCount - 1)
                         : UnityEngine.SceneManagement.SceneManager.GetSceneByName(sceneName);

    if (!isolated) {
      // The game already had this scene open and the duplicate load was not
      // added. Use the live object as before and leave the scene alone.
      Plugin.Log.LogWarning($"[Preloads] '{sceneName}' was already loaded; using the live object");
      var existing = FindByPath(scene, path);
      if (existing != null) {
        Store(key, existing, isGeo);
      }

      if (path2 != null) {
        var existing2 = FindByPath(scene, path2);
        if (existing2 != null) {
          Store(key2, existing2, isGeo2);
        }
      }

      yield break;
    }

    StoreFromScene(scene, path, key, isGeo);
    if (path2 != null) {
      StoreFromScene(scene, path2, key2, isGeo2);
    }

    var unload = UnityEngine.SceneManagement.SceneManager.UnloadSceneAsync(scene);
    while (unload != null && !unload.isDone) {
      yield return null;
    }
  }

  private static void StoreFromScene(UnityEngine.SceneManagement.Scene scene, string path,
                                     string key, bool isGeo) {
    var found = FindByPath(scene, path);
    if (found == null) {
      Plugin.Log.LogWarning($"[Preloads] '{path}' not found in '{scene.name}'");
      return;
    }

    // Unity only honours DontDestroyOnLoad for root GameObjects. 9 of the 10
    // preload paths are nested, so detach the object before marking it.
    if (found.transform.parent != null) {
      found.transform.SetParent(null, true);
    }

    // The Modding API kept preloaded objects INACTIVE until the mod asked for
    // them. Without this the preloaded dummies (Knight Dummy, Cutscene Knight,
    // ...) keep rendering in every scene as stray knights.
    found.SetActive(false);
    UnityEngine.Object.DontDestroyOnLoad(found);
    Store(key, found, isGeo);
  }

  private static void Store(string key, GameObject go, bool isGeo) {
    if (go == null) {
      return;
    }

    if (isGeo) {
      try {
        var hm = go.GetComponent<HealthManager>();
        var prefab = ReflectionHelper.GetField<HealthManager, GameObject>(hm, "largeGeoPrefab");
        if (SkinManager.Skinables.TryGetValue(Geo.NAME, out var geoSkinable)) {
          (geoSkinable as Geo)?.SetGeoDefaultTexture(prefab);
        }
      } catch (Exception e) {
        Plugin.Log.LogError("[Preloads] Geo default: " + e);
      }

      return;
    }

    if (key != null) {
      CustomKnightHost.GameObjects[key] = go;
    }
  }

  private static GameObject FindByPath(UnityEngine.SceneManagement.Scene scene, string path) {
    var parts = path.Split('/');
    var roots = scene.GetRootGameObjects();
    foreach (var root in roots) {
      var current = root;
      if (current.name != parts[0]) {
        continue;
      }

      for (var i = 1; i < parts.Length && current != null; i++) {
        var child = current.transform.Find(parts[i]);
        current = child != null ? child.gameObject : null;
      }

      if (current != null) {
        return current;
      }
    }

    return null;
  }
}
}
