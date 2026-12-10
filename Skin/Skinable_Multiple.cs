using System.Collections.Generic;
using UnityEngine;

namespace BepInEx_CustomKnight {
/// <summary>
/// Translation of Skinable_Multiple: a Skinable that owns a list of materials.
/// </summary>
internal abstract class Skinable_Multiple : Skinable {
  internal Skinable_Multiple(string name) : base(name) {}

  private List<Material> _materials;

  /// <summary>List of materials that must be skinned.</summary>
  internal List<Material> materials {
    get {
      if (_materials == null) {
        try {
          _materials = GetMaterials();
        } catch (System.Exception e) {
          Plugin.Log.LogError($"[Skinable_Multiple] {name}: {e}");
        }
      }

      return _materials;
    }
    set => _materials = value;
  }

  /// <summary>Returns the list of materials this skinable writes to.</summary>
  internal abstract List<Material> GetMaterials();

  internal override void Prepare() {
    var m = GetMaterials();
    // Original: commit only when no entry is null, otherwise keep the old list.
    if (m != null && !m.Exists(i => i == null)) {
      materials = m;
    }
  }
}
}
