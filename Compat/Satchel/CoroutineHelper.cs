using System;
using System.Collections;
using UnityEngine;

namespace Satchel {
/// <summary>
/// Shim for Satchel.CoroutineHelper: a persistent runner for coroutines that
/// must survive scene loads.
/// </summary>
public static class CoroutineHelper {
  private static CoroutineRunner _runner;

  public static CoroutineRunner GetRunner() {
    if (_runner != null) {
      return _runner;
    }

    var go = new GameObject("BepInEx_CustomKnight.CoroutineRunner");
    UnityEngine.Object.DontDestroyOnLoad(go);
    _runner = go.AddComponent<CoroutineRunner>();
    return _runner;
  }

  /// <summary>Runs a callback after a number of frames.</summary>
  public static Coroutine WaitForFramesBeforeInvoke(int frames, Action action) {
    return GetRunner().StartCoroutine(FramesRoutine(frames, action));
  }

  private static IEnumerator FramesRoutine(int frames, Action action) {
    for (var i = 0; i < frames; i++) {
      yield return null;
    }

    action?.Invoke();
  }

  /// <summary>Runs a callback after a delay in seconds.</summary>
  public static Coroutine WaitForSecondsBeforeInvoke(float seconds, Action action) {
    return GetRunner().StartCoroutine(SecondsRoutine(seconds, action));
  }

  private static IEnumerator SecondsRoutine(float seconds, Action action) {
    yield return new WaitForSeconds(seconds);
    action?.Invoke();
  }
}

public sealed class CoroutineRunner : MonoBehaviour {
  private void Awake() {
    UnityEngine.Object.DontDestroyOnLoad(gameObject);
  }
}

/// <summary>
/// Shim for Satchel.Futils (FSM action convenience helpers).
/// </summary>
public static class Futils {
  /// <summary>
  /// Adds an action to a state and, optionally, leaves the FSM able to run it.
  /// </summary>
  public static void AddAction(this PlayMakerFSM fsm, string stateName,
                               HutongGames.PlayMaker.FsmStateAction action) {
    FsmUtil.AddAction(fsm, stateName, (fsm.Fsm.GetState(stateName)?.Actions?.Length ?? 0) - 1,
                      action);
  }
}
}
