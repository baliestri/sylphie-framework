// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Assets;
using Hecate.Graphics;

namespace Prototype.Assets.Scenes;

/// <summary>The few things that a scene asks from the renderer, so that the tests need no graphics card.</summary>
internal interface ISceneGpu {
  /// <param name="textures">Textures that have the same filter and come from the same source.</param>
  IUpload<ImageId> BeginTextures(IReadOnlyList<SceneTexture> textures);

  IUpload<MeshId> BeginMeshes(IReadOnlyList<MeshData> meshes, IReadOnlyList<ImageId> images);

  void Remove(ImageId image);

  void Remove(MeshId mesh);
}
