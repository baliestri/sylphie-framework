// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Hecate.Engine;
using Hecate.Graphics;

namespace Prototype.Assets.Scenes;

/// <summary>Draws a loaded scene, and has its camera.</summary>
internal sealed class SceneStage {
  private readonly (MeshId Mesh, MeshInstance Instance)[] _instances;
  private readonly SceneLook _look;

  public SceneStage(LoadedScene scene) {
    var details = SceneDetails.Get(scene.Name);
    _look = details.Look;
    Camera = _look.CreateCamera();
    _instances = [
      .. details.Place(scene.Nodes).Select(part => (scene.Meshes[part.Mesh],
        new MeshInstance(part.World, new Vector4(part.Tone, part.Tone, part.Tone, 1))))
    ];
  }

  public OrbitCamera Camera { get; }

  /// <summary>Adds the scene to a frame that is empty.</summary>
  public void Fill(RenderFrame frame) {
    _look.Apply(frame);
    foreach (var (mesh, instance) in _instances) frame.AddInstance(mesh, instance);
  }
}
