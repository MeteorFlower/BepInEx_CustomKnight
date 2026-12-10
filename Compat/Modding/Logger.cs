using System;
using System.Collections.Generic;
using UnityEngine;

namespace Modding {
/// <summary>
/// Shim for Modding.Logger. The original mod logs through Modding.Logger.Log
/// in a few places; route it to BepInEx.
/// </summary>
public static class Logger {
  private static BepInEx.Logging.ManualLogSource _log;

  private static BepInEx.Logging.ManualLogSource LogSource =>
      _log ?? (_log = BepInEx.Logging.Logger.CreateLogSource("CustomKnight"));

  public static void Log(string message) => LogSource.LogInfo(message);

  public static void Log(object message) => LogSource.LogInfo(message);
}
}
