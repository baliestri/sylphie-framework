// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Prototype.Assets.Format;

/// <summary>
///   What an asset of the pack is. The numbers belong to the format, and not to an enumeration of the framework, which can
///   change.
/// </summary>
internal enum PackKind : byte {
  /// <summary>Nodes of a model, and how its meshes use their textures.</summary>
  Scene = 1,

  /// <summary>Vertices, and then indices.</summary>
  Mesh = 2,

  /// <summary>Texture with four bytes for each pixel, ready for the GPU.</summary>
  TextureRgba8 = 3,

  /// <summary>Texture in blocks of BC7, ready for the GPU.</summary>
  TextureBc7 = 4,

  /// <summary>File of a font, as it was. The interface draws it for each height of the window.</summary>
  Font = 5,

  /// <summary>Image of the interface, with its colors multiplied by the alpha, as <c>ImageData</c> has them.</summary>
  Picture = 6
}
