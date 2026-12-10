using System;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Satchel {
/// <summary>
/// Shim for Satchel.JsonConverters.ColorConverter: skin-config.json stores
/// colours as hex strings (e.g. "FFFFFF"), while SkinConfig exposes UnityEngine.Color.
/// </summary>
public sealed class ColorConverter : JsonConverter {
  public override bool CanConvert(Type objectType) {
    return objectType == typeof(Color);
  }

  public override object ReadJson(JsonReader reader, Type objectType, object existingValue,
                                  JsonSerializer serializer) {
    if (reader.TokenType == JsonToken.Null) {
      return existingValue ?? default(Color);
    }

    if (reader.TokenType == JsonToken.String) {
      return ParseHex((string)reader.Value);
    }

    var token = JToken.Load(reader);
    if (token.Type == JTokenType.Object) {
      return new Color(ReadFloat(token, "r"), ReadFloat(token, "g"), ReadFloat(token, "b"),
                       ReadFloat(token, "a"));
    }

    if (token.Type == JTokenType.Array) {
      var array = (JArray)token;
      return new Color(array.Count > 0 ? array[0].Value<float>() : 1f,
                       array.Count > 1 ? array[1].Value<float>() : 1f,
                       array.Count > 2 ? array[2].Value<float>() : 1f,
                       array.Count > 3 ? array[3].Value<float>() : 1f);
    }

    return existingValue ?? default(Color);
  }

  public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer) {
    var color = (Color)value;
    writer.WriteValue(
        $"{Mathf.RoundToInt(color.r * 255f):X2}{Mathf.RoundToInt(color.g * 255f):X2}{Mathf.RoundToInt(color.b * 255f):X2}");
  }

  private static float ReadFloat(JToken token, string key) {
    var value = token[key];
    return value != null && value.Type != JTokenType.Null ? value.ToObject<float>() : 1f;
  }

  private static Color ParseHex(string hex) {
    if (string.IsNullOrEmpty(hex)) {
      return Color.white;
    }

    hex = hex.TrimStart('#');
    try {
      if (hex.Length == 6) {
        return new Color(Convert.ToInt32(hex.Substring(0, 2), 16) / 255f,
                         Convert.ToInt32(hex.Substring(2, 2), 16) / 255f,
                         Convert.ToInt32(hex.Substring(4, 2), 16) / 255f, 1f);
      }

      if (hex.Length == 8) {
        return new Color(Convert.ToInt32(hex.Substring(0, 2), 16) / 255f,
                         Convert.ToInt32(hex.Substring(2, 2), 16) / 255f,
                         Convert.ToInt32(hex.Substring(4, 2), 16) / 255f,
                         Convert.ToInt32(hex.Substring(6, 2), 16) / 255f);
      }
    } catch (Exception) {
      // fall through to white
    }

    return Color.white;
  }
}
}
