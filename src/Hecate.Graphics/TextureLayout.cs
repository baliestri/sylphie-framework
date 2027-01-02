// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Runtime.InteropServices;
using Hecate.Assets;
using SDL;

namespace Hecate.Graphics;

/// <summary>How the GPU has the pixels of a format: in blocks, which are single pixels without compression.</summary>
/// <param name="Format">Format in SDL.</param>
/// <param name="BlockSide">Pixels of each side of a block.</param>
/// <param name="BlockSize">Bytes of a block.</param>
[StructLayout(LayoutKind.Auto)]
internal readonly record struct TextureLayout(SDL_GPUTextureFormat Format, int BlockSide, int BlockSize) {
  /// <summary>The one of every image that the renderer converts.</summary>
  internal static TextureLayout Rgba8 { get; } =
    new(SDL_GPUTextureFormat.SDL_GPU_TEXTUREFORMAT_R8G8B8A8_UNORM_SRGB, 1, 4);

  private static TextureLayout Bc7 { get; } =
    new(SDL_GPUTextureFormat.SDL_GPU_TEXTUREFORMAT_BC7_RGBA_UNORM_SRGB, 4, 16);

  /// <exception cref="ArgumentOutOfRangeException">There is no such format.</exception>
  internal static TextureLayout Get(TextureFormat format, string parameter)
    => format switch {
      TextureFormat.Rgba8Srgb => Rgba8,
      TextureFormat.Bc7Srgb => Bc7,
      var _ => throw new ArgumentOutOfRangeException(parameter, format, "There is no such format.")
    };

  /// <summary>Returns the rows of blocks of a texture, whose sides are multiples of the one of a block.</summary>
  internal ImageRows GetRows(int width, int height)
    => new(width / BlockSide * BlockSize, height / BlockSide);

  /// <summary>Returns how many pixels a row has, with what completes it.</summary>
  internal int GetPixels(int pitch)
    => pitch / BlockSize * BlockSide;
}
