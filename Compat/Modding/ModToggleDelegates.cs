namespace Modding {
/// <summary>
/// Shim for Modding.ModToggleDelegates, handed to a Mod's GetMenuScreen so a
/// pause-menu entry can enable/disable the mod.
/// </summary>
public struct ModToggleDelegates {
  public System.Action EnableMod;
  public System.Action DisableMod;
  public System.Func<bool> GetModEnabled;

  public void Toggle() {
    if (GetModEnabled != null && GetModEnabled()) {
      DisableMod?.Invoke();
    } else {
      EnableMod?.Invoke();
    }
  }
}
}
