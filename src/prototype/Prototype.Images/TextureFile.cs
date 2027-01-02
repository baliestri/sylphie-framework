// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Buffers.Binary;
using Hecate.Assets;

namespace Prototype.Images;

/// <summary>
///   Reads the textures that <c>prepare_textures.py</c> writes. The file belongs to this showcase: a header, with the
///   size and the format, and the bytes as the GPU reads them.
/// </summary>
public static class TextureFile {
  private const int HEADER_SIZE = 16;

  /// <summary>Returns the name of the file that a picture has in a format.</summary>
  public static string GetName(PreparedPicture picture, TextureFormat format) {
    var extension = format == TextureFormat.Bc7Srgb ? "bc7" : "rgba8";
    return $"{picture.ToString().ToLowerInvariant()}.{extension}";
  }

  /// <summary>Reads a texture that is already in memory. The renderer checks its size.</summary>
  /// <param name="content">Whole content of the file.</param>
  /// <param name="name">Name of the file, for the message of an error.</param>
  /// <exception cref="AssetException">The content is not one of these files.</exception>
  public static TextureData Read(ReadOnlySpan<byte> content, string name) {
    if (content.Length < HEADER_SIZE ||
        !content.StartsWith("PTX1"u8)) { throw new AssetException($"'{name}' is not a texture of this showcase."); }

    return new TextureData(ReadNumber(content[4..]), ReadNumber(content[8..]), ReadNumber(content[12..]) switch {
      0 => TextureFormat.Rgba8Srgb,
      1 => TextureFormat.Bc7Srgb,
      var format => throw new AssetException($"'{name}' has the format {format}, which does not exist.")
    }, content[HEADER_SIZE..].ToArray());
  }

  private static int ReadNumber(ReadOnlySpan<byte> bytes)
    => BinaryPrimitives.ReadInt32LittleEndian(bytes);
}
