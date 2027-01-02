// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Prototype.Assets.Scenes;

/// <summary>Has the stage of the scene that is in the GPU now.</summary>
internal sealed class SceneView(SceneSwitcher switcher) {
  private LoadedScene? _scene;

  /// <summary>
  ///   What to draw, or null while there is no scene. Ask for it right before the frame is filled: the panel can ask for
  ///   another scene, which removes the meshes of this one.
  /// </summary>
  public SceneStage? Stage {
    get
    {
      if (_scene == switcher.Current) { return field; }

      _scene = switcher.Current;
      return field = _scene is null ? null : new SceneStage(_scene);
    }
  }
}
