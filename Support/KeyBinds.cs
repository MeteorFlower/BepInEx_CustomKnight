using InControl;

namespace BepInEx_CustomKnight {
/// <summary>
/// Translation of Skin\Settings\KeyBinds.cs: stores the mod's hotkeys.
/// </summary>
public class KeyBinds : PlayerActionSet {
  /// <summary>Keybind to open the skin list.</summary>
  public PlayerAction OpenSkinList;

  /// <summary>Keybind to reload the skins.</summary>
  public PlayerAction ReloadSkins;

  public KeyBinds() {
    // The Modding API (MappableKey patch) configured every mod action set this
    // way: one binding per device type, cross-action duplicates removed, mouse
    // buttons allowed, gamepad not. Without it ListenForBinding appends a second
    // binding and the original default stays active.
    ListenOptions = new BindingListenOptions {
      MaxAllowedBindingsPerType = 1,
      UnsetDuplicateBindingsOnSet = true,
      IncludeMouseButtons = true,
      IncludeControllers = false,
    };

    OpenSkinList = CreatePlayerAction("OpenSkinList");
    ReloadSkins = CreatePlayerAction("ReloadSkins");
    DefaultBinds();
  }

  private void DefaultBinds() {
    OpenSkinList.AddDefaultBinding(Key.Delete);
    ReloadSkins.AddDefaultBinding(Key.None);
  }
}
}
