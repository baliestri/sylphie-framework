// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Assets;

namespace Prototype.Assets.Scenes;

/// <summary>Everything of a scene, in the memory of the program. It is the same from a pack and from original files.</summary>
/// <param name="Name">Name of the scene.</param>
/// <param name="Meshes">Meshes, which point to their textures.</param>
/// <param name="Nodes">Nodes, which point to their meshes.</param>
/// <param name="Textures">Textures.</param>
/// <param name="ReadBytes">Bytes that were read from the disk for it.</param>
internal sealed record SceneContent(
  string Name,
  IReadOnlyList<MeshData> Meshes,
  IReadOnlyList<ModelNode> Nodes,
  IReadOnlyList<SceneTexture> Textures,
  long ReadBytes
);
