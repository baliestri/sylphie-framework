// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Globalization;
using Hecate.Assets;
using Prototype.Assets.Scenes;

namespace Prototype.Assets.Interface;

/// <summary>Writes the numbers of the panel.</summary>
internal static class Texts {
  private const double KILOBYTE = 1024;

  public static string GetSize(long bytes)
    => bytes < KILOBYTE * KILOBYTE
      ? Format($"{bytes / KILOBYTE:0.0} KB")
      : Format($"{bytes / (KILOBYTE * KILOBYTE):0.0} MB");

  public static string GetTime(TimeSpan time)
    => Format($"{time.TotalMilliseconds:0} ms");

  public static string GetFormat(TextureFormat format)
    => format switch {
      TextureFormat.Rgba8Srgb => "RGBA8",
      TextureFormat.Bc7Srgb => "BC7",
      var _ => format.ToString()
    };

  /// <summary>Says which formats there are, and the sizes of the one that was chosen.</summary>
  public static string Describe(TextureReport texture)
    => texture.Available.Count == 0
      ? Format($"from the model, {GetSize(texture.Size)} in the GPU")
      : Format(
          $"pack: {string.Join(" and ", texture.Available.Select(GetFormat))}, {GetSize(texture.StoredSize)} stored, ") +
        Format($"{GetSize(texture.Size)} in the GPU");

  private static string Format(FormattableString text)
    => text.ToString(CultureInfo.InvariantCulture);
}
