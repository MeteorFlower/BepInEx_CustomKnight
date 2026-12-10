using System;
using System.Collections;
using System.IO;
using Satchel;
using UnityEngine;
using static Satchel.IoUtils;

namespace BepInEx_CustomKnight {
/// <summary>
/// Translation of Skin\Morph\DefaultSkin.cs: dumps the current skinables' vanilla
/// textures into the default skin folder so a "Default" skin exists on disk.
/// </summary>
internal static class DefaultSkin {
  internal static bool isGeneratingDefaultSkin = false;

  // Bound on the per-skinable wait for preload-populated default textures.
  // The original waited forever; additive scene preloads are asynchronous in
  // this translation, so a deadline is still needed, but it must be generous enough
  // that a slow first launch does not silently produce an incomplete skin.
  private const float DefaultTextureTimeoutSeconds = 30f;

  private static IEnumerator GenerateSkin() {
    yield return new WaitWhile(() => HeroController.instance == null ||
                                     CharmIconList.Instance == null);
    foreach (var skinable in SkinManager.Skinables.Values) {
      skinable.Prepare();
    }

    SkinEngine.PullDefaultTexturesForGeneration();
    foreach (var skinable in SkinManager.Skinables.Values) {
      CustomKnightHost.Log($"Trying to generate default skin for {skinable.name}");
      // Original spins until the skinable has a default texture/sprite. That
      // assumes preload population already happened, which the translation cannot
      // guarantee (additive scene loads are async), so bound the wait.
      var deadline = Time.realtimeSinceStartup + DefaultTextureTimeoutSeconds;
      yield return new WaitWhile(() => {
        if (skinable.ckTex.defaultTex == null && skinable.ckTex.defaultSprite == null) {
          skinable.Prepare();
          skinable.SaveTexture();
          return Time.realtimeSinceStartup < deadline;
        }

        return false;
      });

      try {
        DumpDefaultTexture(skinable);
      } catch (Exception ex) {
        CustomKnightHost.Log($"Failed to generate default skin for {skinable.name}");
        CustomKnightHost.Log(ex.ToString());
      }
    }

    isGeneratingDefaultSkin = false;
    // The dumped PNGs are current-build atlases: mark the skin so the atlas
    // remap never touches them on later launches.
    MarkDefaultSkinAsNewSprite();
    CustomKnightHost.GlobalSettings.GenerateDefaultSkin = false;
    SettingsStore.SaveGlobal();
    CustomKnightHost.Log($"Done Generating");
  }

  private static void MarkDefaultSkinAsNewSprite() {
    try {
      foreach (var skin in SkinManager.SkinsList) {
        var staticSkin = skin as StaticSkin;
        if (staticSkin != null && staticSkin.GetId() == SkinManager.DEFAULT_SKIN) {
          staticSkin.MarkNewSprite();
          return;
        }
      }
    } catch (Exception e) {
      CustomKnightHost.Log("[DefaultSkin] could not flag the Default skin: " + e);
    }
  }

  public static void SaveSkin() {
    isGeneratingDefaultSkin = true;
    CoroutineHelper.GetRunner().StartCoroutine(GenerateSkin());
  }

  /// <summary>Translation of Skinable.DumpDefaultTexture.</summary>
  private static void DumpDefaultTexture(Skinable skinable) {
    skinable.SaveTexture();
    if (skinable.ckTex.defaultTex != null) {
      Save(skinable.ckTex.defaultTex, $"{skinable.name}.png");
    } else if (skinable.ckTex.defaultSprite != null) {
      var tex = AssemblyUtils.GetTextureFromResources($"{skinable.name.Replace('/', '.')}.png");
      if (tex == null) {
        tex = SpriteUtils.ExtractTextureFromSprite(skinable.ckTex.defaultSprite);
      } else {
        CustomKnightHost.Log($"Extracting {skinable.name} from Assembly Resource");
      }

      Save(tex, $"{skinable.name}.png");
    } else {
      CustomKnightHost.Log($"Failed to generate default skin for {skinable.name}");
    }
  }

  public static void Save(Texture2D texture, string skinName, string path, bool overwrite = false) {
    var folderPath = Path.Combine(SkinManager.SKINS_FOLDER, skinName);
    var itemPath = Path.Combine(folderPath, path);
    EnsureDirectory(Path.GetDirectoryName(itemPath));
    if (File.Exists(itemPath) && !overwrite) {
      CustomKnightHost.Log($"File exists at {itemPath}, Skipping.");
      return;
    }

    Texture2D dupe = texture.isReadable() ? texture : TextureUtils.duplicateTexture(texture);
    if (dupe == null) {
      return;
    }

    var texBytes = ImageConversion.EncodeToPNG(dupe);
    if (dupe != texture) {
      UnityEngine.Object.Destroy(dupe);
    }

    try {
      File.WriteAllBytes(itemPath, texBytes);
    } catch (IOException e) {
      CustomKnightHost.Log(e.ToString());
    }
  }

  public static void Save(Texture2D texture, string path) {
    Save(texture, SkinManager.DEFAULT_SKIN, path, true);
  }
}
}
