// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Assets;

namespace Hecate.Graphics;

// Who has the renderer gets the types of the uploads themselves. The rest of the interface is in the other parts.
public sealed partial class SceneRenderer : IGraphicsResources {
  bool IGraphicsResources.Supports(TextureFormat format)
    => _device.Supports(format);

  IUpload<MeshId> IGraphicsResources.BeginUpload(IEnumerable<MeshData> meshes, int bytesPerFrame)
    => BeginUpload(meshes, bytesPerFrame);

  IUpload<MeshId> IGraphicsResources.BeginUpload(IEnumerable<MeshData> meshes, IReadOnlyList<ImageId> images,
    int bytesPerFrame)
    => BeginUpload(meshes, images, bytesPerFrame);

  IUpload<ImageId> IGraphicsResources.BeginImageUpload(IEnumerable<ModelImage> images, int bytesPerFrame)
    => BeginImageUpload(images, bytesPerFrame);

  IUpload<ImageId> IGraphicsResources.BeginImageUpload(IEnumerable<ImageData> images, ImageFilter filter,
    int bytesPerFrame)
    => BeginImageUpload(images, filter, bytesPerFrame);

  IUpload<ImageId> IGraphicsResources.BeginImageUpload(IEnumerable<TextureData> textures, ImageFilter filter,
    int bytesPerFrame)
    => BeginImageUpload(textures, filter, bytesPerFrame);
}
