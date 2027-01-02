// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Assets;
using Hecate.Graphics;

namespace Prototype.Assets.Scenes;

/// <summary>Gives a scene to the graphics card.</summary>
internal sealed class RendererGpu(IGraphicsResources graphics) : ISceneGpu {
  public IUpload<ImageId> BeginTextures(IReadOnlyList<SceneTexture> textures)
    => textures[0].Original is null
      ? graphics.BeginImageUpload(textures.Select(texture => texture.Prepared!), textures[0].Filter)
      : graphics.BeginImageUpload(textures.Select(texture => texture.Original!));

  public IUpload<MeshId> BeginMeshes(IReadOnlyList<MeshData> meshes, IReadOnlyList<ImageId> images)
    => graphics.BeginUpload(meshes, images);

  public void Remove(ImageId image)
    => graphics.RemoveImage(image);

  public void Remove(MeshId mesh)
    => graphics.RemoveMesh(mesh);
}
