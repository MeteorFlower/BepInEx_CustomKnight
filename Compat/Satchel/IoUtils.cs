using System;
using System.IO;
using System.Linq;
using System.Reflection;

namespace Satchel {
/// <summary>
/// Shim for Satchel.IoUtils.
/// </summary>
public static class IoUtils {
  /// <summary>
  /// Creates the directory if it does not exist yet.
  /// </summary>
  public static void EnsureDirectory(string path) {
    if (string.IsNullOrEmpty(path)) {
      return;
    }

    try {
      Directory.CreateDirectory(path);
    } catch (Exception e) {
      Modding.Logger.Log($"[IoUtils.EnsureDirectory] '{path}': {e.Message}");
    }
  }

  /// <summary>
  /// True when the directory exists, and either has a file matching the
  /// pattern or (pattern null/empty) is non-empty.
  /// </summary>
  public static bool DirectoryHas(string directory, string pattern,
                                  SearchOption option = SearchOption.TopDirectoryOnly) {
    if (directory == null || !Directory.Exists(directory)) {
      return false;
    }

    try {
      if (string.IsNullOrEmpty(pattern)) {
        return Directory.EnumerateFileSystemEntries(directory).Any();
      }

      return Directory.EnumerateFiles(directory, pattern, option).Any();
    } catch (Exception) {
      return false;
    }
  }

  /// <summary>
  /// Copies every file from source into destination, exactly like Satchel
  /// v0.9.1: <paramref name="create"/> allows creating the destination, the
  /// copy never overwrites (File.Copy without overwrite), recursion is opt-in,
  /// and one failing file is logged without aborting the rest.
  /// </summary>
  public static void DirectoryCopyAllFiles(string source, string destination, bool create = false,
                                           bool recursive = false) {
    if (source == null || !Directory.Exists(source) ||
        (!create && !Directory.Exists(destination))) {
      return;
    }

    EnsureDirectory(destination);

    try {
      foreach (var file in Directory.GetFiles(source)) {
        try {
          File.Copy(file, Path.Combine(destination, Path.GetFileName(file)));
        } catch (Exception e) {
          Modding.Logger.Log($"[IoUtils.DirectoryCopyAllFiles] '{file}': {e.Message}");
        }
      }

      if (recursive) {
        foreach (var subDir in Directory.GetDirectories(source)) {
          DirectoryCopyAllFiles(subDir, Path.Combine(destination, Path.GetFileName(subDir)), create,
                                recursive);
        }
      }
    } catch (Exception e) {
      Modding.Logger.Log(
          $"[IoUtils.DirectoryCopyAllFiles] '{source}' to '{destination}': {e.Message}");
    }
  }

  /// <summary>
  /// Opens the folder in the system file browser.
  /// </summary>
  public static void OpenDefault(string path) {
    try {
      if (Directory.Exists(path)) {
        System.Diagnostics.Process.Start("explorer.exe", path.Replace('/', '\\'));
      }
    } catch (Exception e) {
      Modding.Logger.Log($"[IoUtils.OpenDefault] '{path}': {e.Message}");
    }
  }
}

/// <summary>
/// Shim for the parts of Satchel.AssemblyUtils the mod uses (embedded
/// resources and the mod's own directory).
/// </summary>
public static class AssemblyUtils {
  /// <summary>
  /// Directory of the assembly that carries Custom Knight's resources.
  /// </summary>
  public static string getCurrentDirectory() {
    try {
      var assembly = Assembly.GetExecutingAssembly();
      var pluginDir = Path.GetDirectoryName(assembly.Location);
      if (string.IsNullOrEmpty(pluginDir)) {
        return string.Empty;
      }

      // The original mod ran from its own Mods\<name> folder. This translation's DLL
      // sits directly in BepInEx\plugins, so keep the mod's own data
      // (hashcache.json, aliases.json, Swap, Dump) in the plugin's subfolder
      // instead of scattering it over the plugins root.
      return Path.Combine(pluginDir, "BepInEx_CustomKnight");
    } catch (Exception) {
      return string.Empty;
    }
  }

  /// <summary>
  /// Reads an embedded resource by suffix, the way Satchel's AssemblyUtils does:
  /// any manifest name ending in <paramref name="name"/> matches, so callers can
  /// pass "SaveHud.geoIcon.png" regardless of the resource's logical namespace.
  /// </summary>
  public static byte[] GetBytesFromResources(string name) {
    try {
      var assembly = Assembly.GetExecutingAssembly();
      foreach (var resourceName in assembly.GetManifestResourceNames()) {
        if (!resourceName.EndsWith(name)) {
          continue;
        }

        using (var stream = assembly.GetManifestResourceStream(resourceName)) {
          if (stream == null) {
            continue;
          }

          var bytes = new byte[stream.Length];
          stream.Read(bytes, 0, bytes.Length);
          return bytes;
        }
      }

      return null;
    } catch (Exception e) {
      Modding.Logger.Log($"[AssemblyUtils.GetBytesFromResources] '{name}': {e.Message}");
      return null;
    }
  }

  public static UnityEngine.Texture2D GetTextureFromResources(string name) {
    var bytes = GetBytesFromResources(name);
    if (bytes == null) {
      return null;
    }

    return BepInEx_CustomKnight.TextureLoader.Load(bytes, name);
  }

  public static string Version =>
      Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? "0.0.0.0";

  public static string GetAssemblyVersionHash() {
    var version = Assembly.GetExecutingAssembly().GetName().Version;
    return version != null ? version.GetHashCode().ToString("x8") : "00000000";
  }
}
}
