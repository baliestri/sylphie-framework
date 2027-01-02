// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Assets;

namespace Prototype.Assets.Scenes;

/// <summary>What the panel says about a texture, without its pixels.</summary>
/// <param name="Name">Name of the texture.</param>
/// <param name="Available">Formats in which the pack has it, or none when it came from an original file.</param>
/// <param name="Format">Format that went to the GPU.</param>
/// <param name="StoredSize">Bytes that it takes in the pack, or 0.</param>
/// <param name="Size">Bytes that went to the GPU.</param>
internal sealed record TextureReport(
  string Name,
  IReadOnlyList<TextureFormat> Available,
  TextureFormat Format,
  int StoredSize,
  int Size
);
