// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Assets;

namespace Prototype.Assets.Scenes;

/// <summary>A texture of a scene that is ready to send, and where it came from.</summary>
/// <param name="Name">Name that the panel shows.</param>
/// <param name="Filter">How it is stretched.</param>
/// <param name="Prepared">The texture of a pack, or null.</param>
/// <param name="Original">The image of an original file, or null.</param>
/// <param name="Available">Formats in which the pack has it.</param>
/// <param name="StoredSize">Bytes that the chosen one takes in the pack, or 0 when it came from an original file.</param>
internal sealed record SceneTexture(
  string Name,
  ImageFilter Filter,
  TextureData? Prepared,
  ModelImage? Original,
  IReadOnlyList<TextureFormat> Available,
  int StoredSize
) {
  internal TextureFormat Format => Prepared?.Format ?? TextureFormat.Rgba8Srgb;

  /// <summary>Bytes that go to the GPU.</summary>
  internal int Size => Prepared?.Content.Length ?? Original!.Pixels.Length;
}
