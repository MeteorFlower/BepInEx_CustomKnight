using System;
using System.Reflection;

namespace Modding {
/// <summary>
/// Shim for Modding.ReflectionHelper: typed field access by name, used by the
/// original mod to read HealthManager.largeGeoPrefab.
/// </summary>
public static class ReflectionHelper {
  public static F GetField<T, F>(T instance, string fieldName) {
    if (instance == null) {
      return default(F);
    }

    try {
      var field =
          typeof(T).GetField(fieldName, BindingFlags.Instance | BindingFlags.Public |
                                            BindingFlags.NonPublic | BindingFlags.FlattenHierarchy);
      if (field == null) {
        Modding.Logger.Log($"[ReflectionHelper] field '{fieldName}' not found on {typeof(T).Name}");
        return default(F);
      }

      return (F)field.GetValue(instance);
    } catch (Exception e) {
      Modding.Logger.Log($"[ReflectionHelper.GetField] {typeof(T).Name}.{fieldName}: {e.Message}");
      return default(F);
    }
  }

  public static void SetField<T, F>(T instance, string fieldName, F value) {
    if (instance == null) {
      return;
    }

    try {
      var field =
          typeof(T).GetField(fieldName, BindingFlags.Instance | BindingFlags.Public |
                                            BindingFlags.NonPublic | BindingFlags.FlattenHierarchy);
      field?.SetValue(instance, value);
    } catch (Exception e) {
      Modding.Logger.Log($"[ReflectionHelper.SetField] {typeof(T).Name}.{fieldName}: {e.Message}");
    }
  }
}
}
