// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Hecate.Assets;

/// <summary>How a <see cref="TextureData" /> has its pixels, which is how the GPU reads them.</summary>
public enum TextureFormat {
  /// <summary>Red, green, blue, and alpha of each pixel, with one byte for each. Every graphics card reads it.</summary>
  Rgba8Srgb,

  /// <summary>
  ///   Blocks of 4 by 4 pixels in BC7, with 16 bytes for each one, which is a quarter of <see cref="Rgba8Srgb" />. The
  ///   sides of the texture are multiples of 4.
  /// </summary>
  Bc7Srgb
}
