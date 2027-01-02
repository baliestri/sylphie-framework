// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Text;
using Hecate.Assets;

namespace Prototype.Images.Tests;

public sealed class TextureFileTests {
  private readonly static (PreparedPicture Picture, string File)[] _files = [
    (PreparedPicture.Fern, "fern.png"), (PreparedPicture.Plants, "plants.png"),
    (PreparedPicture.Fence, Path.Combine("Models", "fence.png"))
  ];

  public static TheoryData<PreparedPicture> Pictures => [.. Enum.GetValues<PreparedPicture>()];

  [Theory]
  [MemberData(nameof(Pictures))]
  public void EachFormatHasTheSizeOfTheImageAndTheBytesOfIt(PreparedPicture picture) {
    var image = Load(picture);
    var (plain, blocks) = (Read(picture, TextureFormat.Rgba8Srgb), Read(picture, TextureFormat.Bc7Srgb));
    Assert.Equal((TextureFormat.Rgba8Srgb, TextureFormat.Bc7Srgb), (plain.Format, blocks.Format));
    Assert.Equal((image.Width, image.Height, image.Pixels.Length), (plain.Width, plain.Height, plain.Content.Length));
    Assert.Equal((image.Width, image.Height, image.Pixels.Length / 4),
      (blocks.Width, blocks.Height, blocks.Content.Length));
  }

  /// <summary>
  ///   The linear colors are multiplied by the alpha. The loader rounds them multiplied in another way, so only what is
  ///   opaque or empty is known exactly, and the rest is between what gives the same rounded color.
  /// </summary>
  [Theory]
  [MemberData(nameof(Pictures))]
  public void TheColorsFollowTheContract(PreparedPicture picture) {
    var (image, texture) = (Load(picture).Pixels, Read(picture, TextureFormat.Rgba8Srgb).Content);
    for (var index = 0; index < image.Length; index++) {
      var alpha = image[index | 3];
      if ((index & 3) == 3 ||
          alpha is 0 or 255) { Assert.Equal(image[index], texture[index]); }
      else {
        var least = Multiply((image[index] - 0.5f) / alpha, alpha);
        var greatest = Multiply((image[index] + 0.5f) / alpha, alpha);
        Assert.InRange(texture[index], MathF.Floor(least), MathF.Ceiling(greatest));
      }
    }
  }

  /// <summary>Pixels that are only empty or opaque stay so, which keeps the shape of a mask in every cutoff.</summary>
  [Theory]
  [InlineData(PreparedPicture.Plants)]
  [InlineData(PreparedPicture.Fence)]
  public void CompressionKeepsTheMask(PreparedPicture picture) {
    var (plain, blocks) = (Read(picture, TextureFormat.Rgba8Srgb), Read(picture, TextureFormat.Bc7Srgb));
    var found = BlockReader.Read(blocks.Content, blocks.Width, blocks.Height);
    for (var index = 0; index < found.Length; index += 4) {
      Assert.Equal(plain.Content[index + 3], found[index + 3]);
      // The color of what is empty would be added to what is behind it.
      if (found[index + 3] == 0) { Assert.Equal(0, found[index] + found[index + 1] + found[index + 2]); }
    }
  }

  [Theory]
  [InlineData(PreparedPicture.Fern, 4)]
  [InlineData(PreparedPicture.Plants, 10)]
  [InlineData(PreparedPicture.Fence, 10)]
  public void CompressionKeepsTheColorsClose(PreparedPicture picture, double limit) {
    var (plain, blocks) = (Read(picture, TextureFormat.Rgba8Srgb), Read(picture, TextureFormat.Bc7Srgb));
    var found = BlockReader.Read(blocks.Content, blocks.Width, blocks.Height);
    var error = Math.Sqrt(plain.Content.Zip(found, (a, b) => (double)(a - b) * (a - b)).Average());
    Assert.True(error <= limit, $"The error is {error:0.00}.");
  }

  [Theory]
  [InlineData("")]
  [InlineData("PTX1")]
  [InlineData("PNG1            ")]
  [InlineData("PTX1            ")] // The format would be a large number.
  public void RefusesAnotherFile(string content) {
    var error = Assert.Throws<AssetException>(() => TextureFile.Read(Encoding.ASCII.GetBytes(content),
      "wrong.bc7"));
    Assert.Contains("wrong.bc7", error.Message, StringComparison.Ordinal);
  }

  /// <summary>Encodes a color after its linear value is multiplied by the alpha.</summary>
  private static float Multiply(float color, byte alpha) {
    var value = Math.Clamp(color, 0, 1);
    var linear = (value <= 0.04045f ? value / 12.92f : MathF.Pow((value + 0.055f) / 1.055f, 2.4f)) * alpha / 255;
    return (linear <= 0.0031308f ? linear * 12.92f : 1.055f * MathF.Pow(linear, 1 / 2.4f) - 0.055f) * 255;
  }

  private static ImageData Load(PreparedPicture picture)
    => ImageLoader.Load(Path.Combine(AppContext.BaseDirectory, "Assets",
      Array.Find(_files, file => file.Picture == picture).File));

  private static TextureData Read(PreparedPicture picture, TextureFormat format) {
    var name = TextureFile.GetName(picture, format);
    return TextureFile.Read(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Assets", "Prepared", name)),
      name);
  }
}
