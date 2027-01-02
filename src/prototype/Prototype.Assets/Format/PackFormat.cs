// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Runtime.InteropServices;
using Hecate.Assets;

namespace Prototype.Assets.Format;

/// <summary>
///   What the builder writes and the program reads. Every number is little-endian. The file has a header, a vertex with
///   known values, the index, and then each asset by itself:
///   <code>
///     4 bytes   HPAK
///     4 bytes   version of the format
///     4 bytes   size of a vertex
///     4 bytes   size of the index
///     32 bytes  SHA-256 of the vertex and of the index
///   </code>
/// </summary>
internal static class PackFormat {
  /// <summary>Changes with anything that the vertex does not show, such as the meaning of a field.</summary>
  internal const int VERSION = 1;

  internal const int HEADER_SIZE = 48;
  internal const int HASH_SIZE = 32;

  /// <summary>Most bytes of the index, and of an asset in memory. What is small in the file can say that it is huge.</summary>
  internal const int MOST_INDEX_BYTES = 1 << 20;

  internal const int MOST_ASSET_BYTES = 64 << 20;
  private const int GREATEST_SIDE = 16384;
  private const int BLOCK_SIDE = 4;

  internal static ReadOnlySpan<byte> Magic => "HPAK"u8;

  internal static int VertexSize { get; } = Marshal.SizeOf<MeshVertex>();

  /// <summary>
  ///   Returns a vertex as it is in memory, with another value in each number. When the fields of the framework change
  ///   their size or their order, or on a computer with another order of bytes, it is not the one of the file.
  /// </summary>
  internal static byte[] CreateSample() {
    var sample = new MeshVertex(new Vector3(1, 2, 3), new Vector3(4, 5, 6), new Vector4(7, 8, 9, 10)) {
      TextureCoordinate = new Vector2(11, 12)
    };
    return MemoryMarshal.AsBytes(new ReadOnlySpan<MeshVertex>(in sample)).ToArray();
  }

  /// <summary>Returns the bytes that an asset has in memory, or null when only the file knows it.</summary>
  /// <exception cref="InvalidDataException">There is no such kind, or its measures are not valid.</exception>
  internal static long? GetSize(PackKind kind, int first, int second) {
    switch (kind) {
      case PackKind.Scene or PackKind.Font when first == 0 && second == 0:
        return null;
      case PackKind.Mesh when first > 0 && second > 0 && second % 3 == 0:
        return (long)first * VertexSize + (long)second * sizeof(uint);
      case PackKind.TextureBc7 when IsSide(first) && IsSide(second) && first % BLOCK_SIDE == 0 &&
                                    second % BLOCK_SIDE == 0:
        return (long)first * second;
      case PackKind.TextureRgba8 or PackKind.Picture when IsSide(first) && IsSide(second):
        return (long)first * second * 4;
      default:
        throw new InvalidDataException($"The kind {(int)kind} cannot have the measures {first} and {second}.");
    }
  }

  private static bool IsSide(int value)
    => value is > 0 and <= GREATEST_SIDE;
}
