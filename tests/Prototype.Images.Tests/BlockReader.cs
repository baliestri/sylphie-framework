// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Buffers.Binary;

namespace Prototype.Images.Tests;

/// <summary>Reads the two modes of BC7 that <c>prepare_textures.py</c> writes, apart from it, to check its blocks.</summary>
internal static class BlockReader {
  private readonly static int[] _four = [0, 21, 43, 64];
  private readonly static int[] _sixteen = [0, 4, 9, 13, 17, 21, 26, 30, 34, 38, 43, 47, 51, 55, 60, 64];

  /// <summary>Returns the red, green, blue, and alpha of each pixel of a texture.</summary>
  internal static byte[] Read(byte[] blocks, int width, int height) {
    var pixels = new byte[width * height * 4];
    for (var index = 0; index < blocks.Length / 16; index++) {
      var (row, column) = Math.DivRem(index, width / 4);
      var block = ReadBlock(blocks.AsSpan(index * 16, 16));
      for (var line = 0; line < 4; line++)
        block.AsSpan(line * 16, 16).CopyTo(pixels.AsSpan(((row * 4 + line) * width + column * 4) * 4));
    }

    return pixels;
  }

  private static byte[] ReadBlock(ReadOnlySpan<byte> bytes) {
    var rest = BinaryPrimitives.ReadUInt128LittleEndian(bytes);
    var mode = (int)UInt128.TrailingZeroCount(rest);
    Take(mode + 1);
    var (first, second, result) = (new int[4], new int[4], new byte[64]);
    switch (mode) {
      case 5:
        Assert.Equal(0, Take(2)); // No channel changes places with the alpha.
        for (var part = 0; part < 3; part++) (first[part], second[part]) = (Widen(Take(7)), Widen(Take(7)));

        (first[3], second[3]) = (Take(8), Take(8));
        for (var pixel = 0; pixel < 16; pixel++) Fill(pixel, 0, 3, _four[Take(pixel == 0 ? 1 : 2)]);

        for (var pixel = 0; pixel < 16; pixel++) Fill(pixel, 3, 4, _four[Take(pixel == 0 ? 1 : 2)]);

        break;
      case 6:
        for (var part = 0; part < 4; part++) (first[part], second[part]) = (Take(7) * 2, Take(7) * 2);

        var (low, high) = (Take(1), Take(1));
        for (var part = 0; part < 4; part++) (first[part], second[part]) = (first[part] + low, second[part] + high);

        for (var pixel = 0; pixel < 16; pixel++) Fill(pixel, 0, 4, _sixteen[Take(pixel == 0 ? 3 : 4)]);

        break;
      default:
        Assert.Fail($"The tool does not write the mode {mode}.");
        break;
    }

    return result;

    int Take(int bits) {
      var value = (int)(rest & (UInt128.One << bits) - 1);
      rest >>= bits;
      return value;
    }

    void Fill(int pixel, int from, int end, int weight) {
      for (var part = from; part < end; part++)
        result[pixel * 4 + part] = (byte)((64 - weight) * first[part] + weight * second[part] + 32 >> 6);
    }
  }

  private static int Widen(int value)
    => value << 1 | value >> 6;
}
