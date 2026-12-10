using UnityEngine;

namespace BepInEx_CustomKnight {
/// <summary>
/// Translation of Skinable_Single: a Skinable that owns one Material.
/// </summary>
internal abstract class Skinable_Single : Skinable {
  internal Skinable_Single(string name) : base(name) {}

  private Material _material;

  /// <summary>Current material to skin.</summary>
  internal Material material {
    get {
      if (_material == null) {
        try {
          _material = GetMaterial();
        } catch (System.Exception e) {
          Plugin.Log.LogError($"[Skinable_Single] {name}: {e}");
        }
      }

      return _material;
    }
    set => _material = value;
  }

  /// <summary>Returns the material this skinable writes to.</summary>
  internal abstract Material GetMaterial();

  internal override void Prepare() {
    try {
      material = GetMaterial();
    } catch (System.Exception e) {
      Plugin.Log.LogError($"[Skinable_Single] {name}: {e}");
    }
  }
}
}
