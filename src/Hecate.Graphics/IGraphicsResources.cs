// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Assets;

namespace Hecate.Graphics;

/// <summary>
///   What a game sends to the graphics card and removes from it. It does not draw, which belongs to who has the
///   <see cref="SceneRenderer" />, so a game that only knows this also runs where there is no graphics card.
/// </summary>
public interface IGraphicsResources {
  /// <summary>Returns whether the graphics card reads a format, so that a game can choose which textures to load.</summary>
  /// <exception cref="ArgumentOutOfRangeException">There is no such format.</exception>
  bool Supports(TextureFormat format);

  /// <inheritdoc cref="SceneRenderer.AddMesh(MeshData)" />
  MeshId AddMesh(MeshData mesh);

  /// <inheritdoc cref="SceneRenderer.AddMesh(MeshData, ImageId)" />
  MeshId AddMesh(MeshData mesh, ImageId image);

  /// <inheritdoc cref="SceneRenderer.BeginUpload(IEnumerable{MeshData}, int)" />
  IUpload<MeshId> BeginUpload(IEnumerable<MeshData> meshes, int bytesPerFrame = MeshUpload.DEFAULT_BYTES_PER_FRAME);

  /// <inheritdoc cref="SceneRenderer.BeginUpload(IEnumerable{MeshData}, IReadOnlyList{ImageId}, int)" />
  IUpload<MeshId> BeginUpload(IEnumerable<MeshData> meshes, IReadOnlyList<ImageId> images,
    int bytesPerFrame = MeshUpload.DEFAULT_BYTES_PER_FRAME);

  /// <inheritdoc cref="SceneRenderer.RemoveMesh" />
  void RemoveMesh(MeshId mesh);

  /// <inheritdoc cref="SceneRenderer.AddImage(ImageData, ImageFilter)" />
  ImageId AddImage(ImageData image, ImageFilter filter = ImageFilter.Linear);

  /// <inheritdoc cref="SceneRenderer.AddImage(ModelImage)" />
  ImageId AddImage(ModelImage image);

  /// <inheritdoc cref="SceneRenderer.AddImage(TextureData, ImageFilter)" />
  ImageId AddImage(TextureData texture, ImageFilter filter = ImageFilter.Linear);

  /// <inheritdoc cref="SceneRenderer.BeginImageUpload(IEnumerable{ModelImage}, int)" />
  IUpload<ImageId> BeginImageUpload(IEnumerable<ModelImage> images,
    int bytesPerFrame = ImageUpload.DEFAULT_BYTES_PER_FRAME);

  /// <inheritdoc cref="SceneRenderer.BeginImageUpload(IEnumerable{ImageData}, ImageFilter, int)" />
  IUpload<ImageId> BeginImageUpload(IEnumerable<ImageData> images, ImageFilter filter = ImageFilter.Linear,
    int bytesPerFrame = ImageUpload.DEFAULT_BYTES_PER_FRAME);

  /// <inheritdoc cref="SceneRenderer.BeginImageUpload(IEnumerable{TextureData}, ImageFilter, int)" />
  IUpload<ImageId> BeginImageUpload(IEnumerable<TextureData> textures, ImageFilter filter = ImageFilter.Linear,
    int bytesPerFrame = ImageUpload.DEFAULT_BYTES_PER_FRAME);

  /// <inheritdoc cref="SceneRenderer.RemoveImage" />
  void RemoveImage(ImageId image);

  /// <inheritdoc cref="SceneRenderer.AddColorTable" />
  ColorTableId AddColorTable(ColorTableData table);

  /// <inheritdoc cref="SceneRenderer.RemoveColorTable" />
  void RemoveColorTable(ColorTableId table);

  /// <inheritdoc cref="SceneRenderer.Prepare" />
  void Prepare(RenderFrame frame, bool hasTransparent = true, bool hasLiquids = false);

  /// <inheritdoc cref="SceneRenderer.ReleaseUnusedTextures" />
  void ReleaseUnusedTextures();
}
