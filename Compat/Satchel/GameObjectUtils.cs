using System.Collections.Generic;
using UnityEngine;

namespace Satchel {
/// <summary>
/// Shim for Satchel.GameObjectUtils. The original mod uses these as extension
/// methods via using static Satchel.GameObjectUtils;.
/// </summary>
public static class GameObjectUtils {
  /// <summary>
  /// Depth-first search through every descendant, active or not.
  /// </summary>
  public static GameObject FindGameObjectInChildren(this GameObject go, string name) {
    if (go == null || string.IsNullOrEmpty(name)) {
      return null;
    }

    foreach (var transform in go.GetComponentsInChildren<Transform>(true)) {
      if (transform != null && transform.name == name) {
        return transform.gameObject;
      }
    }

    return null;
  }

  public static GameObject FindGameObjectInChildren(this GameObject go, string name,
                                                    bool includeInactive) {
    return FindGameObjectInChildren(go, name);
  }

  /// <summary>
  /// PlayMaker FSM lookup, equivalent to the game's own
  /// gameObject.LocateMyFSM(name) extension.
  /// </summary>
  public static PlayMakerFSM LocateMyFSM(this GameObject go, string fsmName) {
    if (go == null) {
      return null;
    }

    foreach (var fsm in go.GetComponents<PlayMakerFSM>()) {
      if (fsm != null && fsm.FsmName == fsmName) {
        return fsm;
      }
    }

    foreach (var fsm in go.GetComponentsInChildren<PlayMakerFSM>(true)) {
      if (fsm != null && fsm.FsmName == fsmName) {
        return fsm;
      }
    }

    return null;
  }

  public static List<GameObject> GetChildren(this GameObject go) {
    var children = new List<GameObject>();
    if (go == null) {
      return children;
    }

    var transform = go.transform;
    for (var i = 0; i < transform.childCount; i++) {
      children.Add(transform.GetChild(i).gameObject);
    }

    return children;
  }

  /// <summary>
  /// Recursive child lookup, matching Satchel's GameObject.Find extension:
  /// direct children are tested first, then each child is searched in turn.
  /// (Unity's instance Transform.Find shadows an extension on Transform, so this
  /// is the form the translation calls: hd.transform.FindRecursive(...) is not needed,
  /// callers pass the GameObject.)
  /// </summary>
  public static GameObject FindRecursive(this GameObject go, string name) {
    if (go == null) {
      return null;
    }

    var t = go.transform;
    for (var i = 0; i < t.childCount; i++) {
      var child = t.GetChild(i);
      if (child.name == name) {
        return child.gameObject;
      }
    }

    for (var i = 0; i < t.childCount; i++) {
      var found = t.GetChild(i).gameObject.FindRecursive(name);
      if (found != null) {
        return found;
      }
    }

    return null;
  }

  /// <summary>
  /// Every descendant with the given name, active or not. When
  /// <paramref name="useBaseName"/> is true the comparison uses the same
  /// normalization as Satchel v0.9.1 (lowercase, strip "(N)" and trailing
  /// digits), which is how the swapper's child lookup matches clones.
  /// </summary>
  public static List<GameObject> FindGameObjectsInChildren(this GameObject go, string name,
                                                           bool useBaseName = false) {
    var found = new List<GameObject>();
    if (go == null || string.IsNullOrEmpty(name)) {
      return found;
    }

    foreach (var t in go.GetComponentsInChildren<Transform>(true)) {
      if (t == null) {
        continue;
      }

      var candidate = useBaseName ? GameObjectPathUtils.BaseName(t.name) : t.name;
      if (candidate == name) {
        found.Add(t.gameObject);
      }
    }

    return found;
  }

  /// <summary>
  /// Direct-child lookup. Kept separate because Unity's own Transform.Find wins
  /// for Transform-typed receivers and this documents the difference.
  /// </summary>
  public static GameObject FindDirect(this Transform t, string name) {
    if (t == null) {
      return null;
    }

    for (var i = 0; i < t.childCount; i++) {
      var child = t.GetChild(i);
      if (child.name == name) {
        return child.gameObject;
      }
    }

    return null;
  }

  /// <summary>
  /// Satchel's GetAddComponent: returns the existing component or adds one.
  /// </summary>
  public static T GetAddComponent<T>(this GameObject go)
      where T : Component {
    if (go == null) {
      return null;
    }

    var component = go.GetComponent<T>();
    return component != null ? component : go.AddComponent<T>();
  }

  /// <summary>
  /// Satchel's GetAddComponent on a Transform (works on the Transform itself,
  /// which is a Component).
  /// </summary>
  public static T GetAddComponent<T>(this Transform t)
      where T : Component {
    if (t == null) {
      return null;
    }

    var component = t.GetComponent<T>();
    return component != null ? component : t.gameObject.AddComponent<T>();
  }
}
}