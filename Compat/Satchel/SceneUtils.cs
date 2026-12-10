using System.Collections.Generic;
using UnityEngine;

namespace Satchel {
/// <summary>
/// Shim for Satchel.SceneUtils: scene enumeration helpers the swapper needs.
/// SceneManager here is the game's own type, so Unity's is fully qualified.
/// </summary>
public static class SceneUtils {
  /// <summary>Every loaded scene.</summary>
  public static List<UnityEngine.SceneManagement.Scene> GetAllLoadedScenes(
      bool includeDontDestroyScene = false) {
    // Satchel v0.9.1 adds every scene SceneManager knows about (it does not
    // filter on isLoaded) and appends the DontDestroyOnLoad pseudo-scene only
    // when asked; SwapManager relies on that exact set and ordering.
    var scenes = new List<UnityEngine.SceneManagement.Scene>();
    for (var i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++) {
      scenes.Add(UnityEngine.SceneManagement.SceneManager.GetSceneAt(i));
    }

    if (includeDontDestroyScene) {
      scenes.Add(GetDontDestroyOnLoadScene());
    }

    return scenes;
  }

  private static GameObject _dontDestroyOnLoadObj;

  /// <summary>
  /// The special DontDestroyOnLoad pseudo-scene, where the game keeps its
  /// persistent objects (_GameManager, _GameCameras, ...). Satchel caches one
  /// probe object for the whole session; mirror that instead of creating and
  /// destroying one per call.
  /// </summary>
  public static UnityEngine.SceneManagement.Scene GetDontDestroyOnLoadScene() {
    if (_dontDestroyOnLoadObj == null) {
      _dontDestroyOnLoadObj = new GameObject("__ck_ddol_probe");
      UnityEngine.Object.DontDestroyOnLoad(_dontDestroyOnLoadObj);
    }

    return _dontDestroyOnLoadObj.scene;
  }

  /// <summary>
  /// Every root GameObject in <paramref name="scene"/>.
  /// </summary>
  public static List<GameObject> GetAllGameObjectsInScene(UnityEngine.SceneManagement.Scene scene) {
    // Satchel: each root, then every direct child of that root, then recurse
    // into each child (breadth per level). GetComponentsInChildren's DFS order
    // differs, and DumpManager's output order follows this list.
    var all = new List<GameObject>();
    foreach (var root in scene.GetRootGameObjects()) {
      all.Add(root);
      FindAllChildren(root, all);
    }

    return all;
  }

  private static void FindAllChildren(GameObject go, List<GameObject> allGoList) {
    for (var i = 0; i < go.transform.childCount; i++) {
      allGoList.Add(go.transform.GetChild(i).gameObject);
    }

    for (var i = 0; i < go.transform.childCount; i++) {
      FindAllChildren(go.transform.GetChild(i).gameObject, allGoList);
    }
  }
}
}
