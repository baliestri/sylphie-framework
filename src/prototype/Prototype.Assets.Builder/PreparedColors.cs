// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Prototype.Assets.Builder;

/// <summary>Turns the colors of an image into the ones that <c>TextureData</c> asks for.</summary>
public static class PreparedColors {
  private readonly static byte[] _multiplied = CreateTable();

  /// <summary>Returns a copy whose linear colors are multiplied by the alpha, and encoded in sRGB again.</summary>
  public static byte[] Prepare(ReadOnlySpan<byte> pixels) {
    var prepared = pixels.ToArray();
    for (var index = 0; index < prepared.Length; index++)
      if ((index & 3) != 3) { prepared[index] = _multiplied[prepared[index | 3] << 8 | prepared[index]]; }

    return prepared;
  }

  /// <summary>Returns every color with every alpha.</summary>
  private static byte[] CreateTable() {
    var table = new byte[256 * 256];
    for (var index = 0; index < table.Length; index++) {
      var (alpha, color) = Math.DivRem(index, 256);
      var value = color / 255.0;
      var linear = value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
      linear *= alpha / 255.0;
      table[index] =
        (byte)Math.Round((linear <= 0.0031308 ? linear * 12.92 : 1.055 * Math.Pow(linear, 1 / 2.4) - 0.055) * 255);
    }

    return table;
  }
}
