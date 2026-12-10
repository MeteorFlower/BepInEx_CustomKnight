using UnityEngine;

namespace BepInEx_CustomKnight {
internal static class GameObjectUtil {
  internal static GameObject FindGameObjectInChildren(this GameObject go, string name) {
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

  internal static SpriteRenderer FindSpriteRenderer(GameObject root, string name) {
    if (root == null) {
      return null;
    }

    foreach (var renderer in root.GetComponentsInChildren<SpriteRenderer>(true)) {
      if (renderer != null && renderer.name == name) {
        return renderer;
      }
    }

    return null;
  }

  internal static tk2dSprite FindTk2dSprite(GameObject root, string name) {
    if (root == null) {
      return null;
    }

    foreach (var sprite in root.GetComponentsInChildren<tk2dSprite>(true)) {
      if (sprite != null && sprite.name == name) {
        return sprite;
      }
    }

    return null;
  }
}
}
