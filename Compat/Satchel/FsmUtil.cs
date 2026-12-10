using System;
using HutongGames.PlayMaker;
using UnityEngine;

namespace Satchel {
/// <summary>
/// Shim for Satchel.FsmUtil, the helpers the original mod uses to read and
/// rewrite PlayMaker FSM actions (charm icons, equipment lists, spell levels).
/// </summary>
public static class FsmUtil {
  /// <summary>
  /// Returns the action at the given index of the named state, cast to T.
  /// </summary>
  public static T GetAction<T>(this PlayMakerFSM fsm, string stateName, int index)
      where T : FsmStateAction {
    if (fsm == null || fsm.Fsm == null) {
      return null;
    }

    var state = fsm.Fsm.GetState(stateName);
    if (state?.Actions == null || index < 0 || index >= state.Actions.Length) {
      return null;
    }

    return state.Actions[index] as T;
  }

  /// <summary>
  /// Returns the action at the given index of the named state.
  /// </summary>
  public static FsmStateAction GetAction(this PlayMakerFSM fsm, string stateName, int index) {
    return GetAction<FsmStateAction>(fsm, stateName, index);
  }

  /// <summary>
  /// Returns the first action of the given type in the named state.
  /// </summary>
  public static T GetFirstActionOfType<T>(this PlayMakerFSM fsm, string stateName)
      where T : FsmStateAction {
    if (fsm == null || fsm.Fsm == null) {
      return null;
    }

    var state = fsm.Fsm.GetState(stateName);
    if (state?.Actions == null) {
      return null;
    }

    foreach (var action in state.Actions) {
      if (action is T typed) {
        return typed;
      }
    }

    return null;
  }

  /// <summary>
  /// Returns a named variable from the FSM's variable set. PlayMaker exposes a
  /// typed GetFsmX accessor per variable kind and no generic one, so the concrete
  /// accessors are used when available.
  /// </summary>
  public static T GetVariable<T>(this PlayMakerFSM fsm, string name)
      where T : NamedVariable {
    var vars = fsm?.FsmVariables;
    if (vars == null) {
      return null;
    }

    var type = typeof(T);
    if (type == typeof(FsmGameObject)) {
      return vars.GetFsmGameObject(name) as T;
    }
    if (type == typeof(FsmInt)) {
      return vars.GetFsmInt(name) as T;
    }
    if (type == typeof(FsmBool)) {
      return vars.GetFsmBool(name) as T;
    }
    if (type == typeof(FsmFloat)) {
      return vars.GetFsmFloat(name) as T;
    }
    if (type == typeof(FsmString)) {
      return vars.GetFsmString(name) as T;
    }
    if (type == typeof(FsmVector2)) {
      return vars.GetFsmVector2(name) as T;
    }
    if (type == typeof(FsmVector3)) {
      return vars.GetFsmVector3(name) as T;
    }
    if (type == typeof(FsmRect)) {
      return vars.GetFsmRect(name) as T;
    }
    if (type == typeof(FsmQuaternion)) {
      return vars.GetFsmQuaternion(name) as T;
    }
    if (type == typeof(FsmColor)) {
      return vars.GetFsmColor(name) as T;
    }
    if (type == typeof(FsmObject)) {
      return vars.GetFsmObject(name) as T;
    }
    if (type == typeof(FsmMaterial)) {
      return vars.GetFsmMaterial(name) as T;
    }
    if (type == typeof(FsmTexture)) {
      return vars.GetFsmTexture(name) as T;
    }

    return vars.GetVariable(name) as T;
  }

  /// <summary>
  /// Overwrites the action at the given index with a different instance.
  /// </summary>
  public static void SetAction(this PlayMakerFSM fsm, string stateName, int index,
                               FsmStateAction action) {
    if (fsm == null || fsm.Fsm == null) {
      return;
    }

    var state = fsm.Fsm.GetState(stateName);
    if (state?.Actions == null || index < 0 || index >= state.Actions.Length) {
      return;
    }

    state.Actions[index] = action;
  }

  /// <summary>
  /// Inserts an action immediately after the given index.
  /// </summary>
  public static void AddAction(this PlayMakerFSM fsm, string stateName, int index,
                               FsmStateAction action) {
    if (fsm == null || fsm.Fsm == null || action == null) {
      return;
    }

    var state = fsm.Fsm.GetState(stateName);
    if (state?.Actions == null || index < 0 || index > state.Actions.Length) {
      return;
    }

    var actions = new FsmStateAction[state.Actions.Length + 1];
    Array.Copy(state.Actions, 0, actions, 0, index + 1);
    actions[index + 1] = action;
    Array.Copy(state.Actions, index + 1, actions, index + 2, state.Actions.Length - index - 1);
    state.Actions = actions;
  }

  /// <summary>
  /// Removes the action at the given index.
  /// </summary>
  public static void RemoveAction(this PlayMakerFSM fsm, string stateName, int index) {
    if (fsm == null || fsm.Fsm == null) {
      return;
    }

    var state = fsm.Fsm.GetState(stateName);
    if (state?.Actions == null || index < 0 || index >= state.Actions.Length) {
      return;
    }

    var actions = new FsmStateAction[state.Actions.Length - 1];
    Array.Copy(state.Actions, 0, actions, 0, index);
    Array.Copy(state.Actions, index + 1, actions, index, state.Actions.Length - index - 1);
    state.Actions = actions;
  }

  /// <summary>
  /// Gives the FSM a chance to apply the changes before the next update.
  /// </summary>
  public static void SaveActions(this PlayMakerFSM fsm) {
    try {
      fsm?.Fsm?.SaveActions();
    } catch (Exception) {
      // PlayMaker may not be initialised yet; changes still take effect
      // the next time the state runs.
    }
  }
}
}
