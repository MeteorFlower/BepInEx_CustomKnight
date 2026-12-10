namespace BepInEx_CustomKnight {
/// <summary>
/// Translation of CustomKnight's swapper members: the mod-wide SwapManager and
/// DumpManager singletons (original CustomKnight.cs:26,30).
///
/// Constructing them is what installs their hooks, so this must only be touched
/// after BepInEx is up (Plugin.Awake).
/// </summary>
internal static class SwapperHost {
  private static SwapManager _swapManager;
  private static DumpManager _dumpManager;

  internal static SwapManager swapManager {
    get {
      if (_swapManager == null) {
        SwapperHooks.Install();
        _swapManager = new SwapManager();
      }

      return _swapManager;
    }
  }

  internal static DumpManager dumpManager {
    get {
      if (_dumpManager == null) {
        SwapperHooks.Install();
        _dumpManager = new DumpManager();
      }

      return _dumpManager;
    }
  }

  /// <summary>Translation of CustomKnight.toggleSwap.</summary>
  internal static void toggleSwap(bool enable) {
    swapManager.enabled = enable;
    if (!enable) {
      swapManager.Unhook();
      dumpManager.Unhook();
      PreloadedTk2dSpritesHandler.Disable();
    } else {
      swapManager.Hook();
      dumpManager.Hook();
      PreloadedTk2dSpritesHandler.Enable();
    }
  }
}
}
