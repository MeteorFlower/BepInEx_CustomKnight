using InControl;

namespace Satchel {
/// <summary>
/// Shim for the Satchel InControl helpers used by the BetterMenus KeyBind
/// widget.
///
/// Satchel's GetKeyOrMouseBinding returns the bound key so callers can print it;
/// InControl exposes a KeyBindingSource whose Control is a KeyCombo, so this
/// unwraps the first key of that combo.
/// </summary>
public static class InControlExtras {
  public struct KeyOrMouseBinding {
    public Key Key;
  }

  /// <summary>The key or mouse binding currently bound to the action.</summary>
  public static KeyOrMouseBinding GetKeyOrMouseBinding(this PlayerAction action) {
    if (action != null) {
      foreach (var binding in action.Bindings) {
        var keySource = binding as KeyBindingSource;
        if (keySource == null) {
          continue;
        }

        var combo = keySource.Control;
        if (combo != null && combo.Count > 0) {
          return new KeyOrMouseBinding { Key = combo.GetInclude(0) };
        }
      }
    }

    return new KeyOrMouseBinding { Key = Key.None };
  }
}
}
