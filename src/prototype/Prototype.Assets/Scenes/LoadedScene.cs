// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Assets;
using Hecate.Graphics;

namespace Prototype.Assets.Scenes;

/// <summary>A scene in the GPU, which belongs to who has this.</summary>
internal sealed class LoadedScene(
  ISceneGpu gpu,
  SceneContent content,
  IReadOnlyList<ImageId> images,
  IReadOnlyList<MeshId> meshes,
  LoadTimes times
) : IDisposable {
  private bool _isReleased;

  /// <summary>Name of the scene.</summary>
  public string Name { get; } = content.Name;

  /// <summary>Meshes, in the order that the nodes use.</summary>
  public IReadOnlyList<MeshId> Meshes { get; } = meshes;

  public IReadOnlyList<ModelNode> Nodes { get; } = content.Nodes;

  /// <summary>The pixels and the vertices are only in the GPU now, so this keeps none of them.</summary>
  public IReadOnlyList<TextureReport> Textures { get; } = [
    .. content.Textures.Select(texture
      => new TextureReport(texture.Name, texture.Available, texture.Format, texture.StoredSize, texture.Size))
  ];

  public long ReadBytes { get; } = content.ReadBytes;
  public LoadTimes Times { get; } = times;

  /// <summary>Removes the scene from the renderer: first the meshes, which use the images.</summary>
  public void Dispose() {
    if (_isReleased) { return; }

    _isReleased = true;
    foreach (var mesh in Meshes) gpu.Remove(mesh);

    foreach (var image in images) gpu.Remove(image);
  }
}
