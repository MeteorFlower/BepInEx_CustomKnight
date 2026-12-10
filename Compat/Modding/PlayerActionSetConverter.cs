using System;
using System.Collections.Generic;
using InControl;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Modding.Converters {
/// <summary>
/// Shim for Modding.Converters.PlayerActionSetConverter, which the original
/// settings file uses to persist InControl key bindings. The real converter lives
/// in the Modding API; this one stores the default bindings by key name so the
/// settings file stays readable and round-trips.
/// </summary>
public sealed class PlayerActionSetConverter : JsonConverter {
  public override bool CanConvert(Type objectType) {
    return typeof(PlayerActionSet).IsAssignableFrom(objectType);
  }

  public override object ReadJson(JsonReader reader, Type objectType, object existingValue,
                                  JsonSerializer serializer) {
    var target =
        existingValue as PlayerActionSet ?? Activator.CreateInstance(objectType) as PlayerActionSet;
    if (target == null) {
      return null;
    }

    JToken token;
    try {
      token = JToken.Load(reader);
    } catch (Exception) {
      return target;
    }

    var data = token as JObject;
    if (data == null) {
      return target;
    }

    foreach (var property in data.Properties()) {
      try {
        ApplyBinding(target, property.Name, ValueAsString(property.Value));
      } catch (Exception) {
        // A single bad entry must not discard the rest of the settings file.
      }
    }

    return target;
  }

  private static string ValueAsString(JToken value) {
    if (value == null || value.Type == JTokenType.Null) {
      return null;
    }

    if (value.Type == JTokenType.String) {
      return value.Value<string>();
    }

    return value.ToString();
  }

  /// <summary>
  /// Applies one persisted binding. The Modding API's converter understood
  /// both keyboard keys and mouse buttons (and the literal "None" to clear);
  /// this translation's keybinds allow mouse buttons too, so both enum names are
  /// parsed. Unknown/controller names are ignored and the default stays.
  /// </summary>
  private static void ApplyBinding(PlayerActionSet target, string actionName, string bindingName) {
    if (bindingName == null) {
      return;
    }

    PlayerAction action = null;
    foreach (var candidate in target.Actions) {
      if (candidate.Name == actionName) {
        action = candidate;
        break;
      }
    }

    if (action == null) {
      return;
    }

    if (bindingName.Length == 0 || bindingName == "None") {
      action.ClearBindings();
      return;
    }

    Key key;
    if (Enum.TryParse(bindingName, true, out key)) {
      action.ClearBindings();
      action.AddDefaultBinding(key);
      return;
    }

    Mouse mouse;
    if (Enum.TryParse(bindingName, true, out mouse)) {
      action.ClearBindings();
      action.AddDefaultBinding(mouse);
    }
  }

  public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer) {
    var set = value as PlayerActionSet;
    var data = new Dictionary<string, string>();
    if (set != null) {
      foreach (var action in set.Actions) {
        data[action.Name] = FirstBindingName(action) ?? "None";
      }
    }

    serializer.Serialize(writer, data);
  }

  /// <summary>
  /// The bound key's or mouse button's enum name without going through
  /// BindingSource.Name. For keyboard bindings, KeyCombo.ToString() asks
  /// InControl's KeyboardProvider for a display name, which is null before the
  /// input system is up (during Plugin.Awake) and throws; reading the Key enum
  /// straight off the combo avoids that window. Mouse buttons persist as their
  /// Mouse enum name so the Modding API converter's format round-trips.
  /// </summary>
  private static string FirstBindingName(PlayerAction action) {
    foreach (var binding in action.Bindings) {
      if (binding == null) {
        continue;
      }

      var keySource = binding as KeyBindingSource;
      if (keySource != null) {
        var combo = keySource.Control;
        if (combo != null) {
          try {
            if (combo.IncludeCount > 0) {
              return combo.GetInclude(0).ToString();
            }
          } catch (Exception) {
            return "None";
          }
        }

        return "None";
      }

      var mouseSource = binding as MouseBindingSource;
      if (mouseSource != null) {
        return mouseSource.Control.ToString();
      }

      // Non-key/non-mouse bindings (controller) keep their own name.
      try {
        return binding.Name ?? "None";
      } catch (Exception) {
        return "None";
      }
    }

    return "None";
  }
}
}
