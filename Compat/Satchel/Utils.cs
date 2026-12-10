namespace Satchel {
/// <summary>
/// Shim for Satchel.Utils menu navigation helpers.
/// </summary>
public static class Utils {
  /// <summary>Returns to a previously built menu screen.</summary>
  public static void GoToMenuScreen(MenuScreen screen) {
    if (screen == null) {
      return;
    }

    if (screen is BetterMenus.BetterMenuScreen) {
      BetterMenus.BetterMenuNavigator.Show(screen);
      return;
    }

    if (screen.gameObject != null) {
      screen.gameObject.SetActive(true);
    }
  }
}
}
