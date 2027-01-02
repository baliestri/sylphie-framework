// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Assets;
using Hecate.Graphics;

namespace Hecate.Tests.Graphics;

public sealed class TextureLayoutTests {
  /// <summary>SDL asks for the length of a row in pixels, and a row of blocks has four of them for each 16 bytes.</summary>
  [Theory]
  [InlineData(TextureFormat.Rgba8Srgb, 61, 256, 64)]
  [InlineData(TextureFormat.Bc7Srgb, 60, 256, 64)]
  [InlineData(TextureFormat.Bc7Srgb, 68, 512, 128)]
  public void ARowIsAsLongAsWhatCompletesIt(TextureFormat format, int width, int pitch, int pixels) {
    var layout = TextureLayout.Get(format, "format");
    Assert.Equal(pitch, ImageUploadPlan.GetPitch(layout.GetRows(width, 4).RowSize));
    Assert.Equal(pixels, layout.GetPixels(pitch));
  }

  /// <summary>A new format cannot be forgotten, nor share the one of another.</summary>
  [Fact]
  public void EveryFormatHasItsOwn()
    => Assert.Distinct(Enum.GetValues<TextureFormat>()
      .Select(format => TextureLayout.Get(format, "format").Format.ToString()), StringComparer.Ordinal);
}
