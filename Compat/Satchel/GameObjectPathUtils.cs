using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Satchel {
/// <summary>
/// Shim for the Satchel GameObject path helpers the swapper uses to key objects
/// by their hierarchy path.
/// </summary>
public static class GameObjectPathUtils {
  /// <summary>
  /// Full hierarchy path from the scene root, e.g. "Scene/root/child".
  /// </summary>
  public static string GetPath(this GameObject go, bool useBaseName = false) {
    if (go == null) {
      return null;
    }

    var parts = go.GetPathAsList(useBaseName);
    var builder = new StringBuilder();
    for (var i = parts.Count - 1; i >= 0; i--) {
      if (builder.Length > 0) {
        builder.Append('/');
      }

      builder.Append(parts[i]);
    }

    return builder.ToString();
  }

  /// <summary>
  /// Hierarchy names from the object up to the scene root, child first and
  /// scene root last. GetPath reverses this to build the "Scene/root/child"
  /// form.
  /// </summary>
  public static List<string> GetPathAsList(this GameObject go, bool useBaseName = false) {
    var parts = new List<string>();
    if (go == null) {
      return parts;
    }

    var current = go.transform;
    while (current != null) {
      parts.Add(useBaseName ? GetName(current.gameObject, true) : current.name);
      current = current.parent;
    }

    return parts;
  }

  /// <summary>
  /// The object's own name, optionally normalized the way Satchel v0.9.1 does:
  /// lowercase it, strip "(N)" groups and trailing digit runs. The hashcache
  /// shipped with the original mod stores base names in exactly that form.
  /// </summary>
  public static string GetName(this GameObject go, bool useBaseName = false) {
    if (go == null) {
      return null;
    }

    return useBaseName ? BaseName(go.name) : go.name;
  }

  /// <summary>
  /// Satchel's GameObjects.GetName(useBaseName:true) naming scheme: lowercase,
  /// strip "(N)" groups and trailing digit runs, trimming around each step. The
  /// hashcache shipped with the original mod stores base names in this form.
  /// </summary>
  internal static string BaseName(string name) {
    if (string.IsNullOrEmpty(name)) {
      return name;
    }

    // Satchel v0.9.1's exact order: lowercase, Trim, first regex, Trim, second
    // regex, Trim. The Trim between the two regexes matters: removing "(1)" can
    // leave a trailing space that would otherwise stop the end-anchored digit
    // strip, so "Charm 36 (1)" becomes "charm", not "charm 36".
    var ret = name.ToLower().Trim();
    ret = System.Text.RegularExpressions.Regex.Replace(ret, @"\([0-9+]+\)", "").Trim();
    ret = System.Text.RegularExpressions.Regex.Replace(ret, @"[0-9+]+$", "").Trim();
    return ret;
  }

  /// <summary>
  /// A stable hash for a texture, matching Satchel v0.9.1: the SHA1 of the
  /// PNG-encoded pixels. The bundled hashcache and every skin's
  /// Swap/Global/&lt;hash&gt;.png use this scheme, so the bytes must match.
  /// </summary>
  public static string getHash(this Texture2D texture) {
    if (texture == null) {
      return null;
    }

    byte[] data;
    try {
      data = UnityEngine.ImageConversion.EncodeToPNG(texture);
    } catch (Exception e) {
      Modding.Logger.Log($"[getHash] EncodeToPNG failed for '{texture.name}': {e.Message}");
      return null;
    }

    if (data == null) {
      return null;
    }

    using (var sha = System.Security.Cryptography.SHA1.Create()) {
      var bytes = sha.ComputeHash(data);
      var builder = new StringBuilder(bytes.Length * 2);
      foreach (var b in bytes) {
        builder.Append(b.ToString("X2"));
      }

      return builder.ToString();
    }
  }
}
}
