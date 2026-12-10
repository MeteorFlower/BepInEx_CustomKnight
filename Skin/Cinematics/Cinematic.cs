using UnityEngine.Video;

namespace BepInEx_CustomKnight {
/// <summary>
/// Translation of Skin\Cinematics\Cinematic.cs: one replaceable cinematic.
/// </summary>
public class Cinematic {
  /// <summary>Name of the current cinematic.</summary>
  public string ClipName { get; private set; }

  internal VideoClip OriginalVideo = null;

  internal TeamCherry.Cinematics.EmbeddedCinematicVideoPlayer player = null;

  public Cinematic(string ClipName) {
    this.ClipName = ClipName;
  }
}
}
