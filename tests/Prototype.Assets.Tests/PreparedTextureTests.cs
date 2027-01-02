// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Prototype.Assets.Builder;
using Prototype.Images.Tests;

namespace Prototype.Assets.Tests;

/// <summary>What the builder does to the pixels, read by something that is not the builder.</summary>
public sealed class PreparedTextureTests {
  [Theory]
  [InlineData(255, 255, 255)]
  [InlineData(137, 255, 137)] // An opaque color stays as it is.
  [InlineData(255, 128, 188)] // Half of the light, which is not half of the number.
  [InlineData(255, 0, 0)]
  [InlineData(10, 128, 5)] // In the straight part of the curve.
  public void MultipliesTheLightAndNotTheNumber(byte color, byte alpha, byte expected)
    => Assert.Equal([expected, expected, 0, alpha], PreparedColors.Prepare([color, color, 0, alpha]));

  /// <summary>The formula of the contract, for every color with every alpha.</summary>
  [Fact]
  public void FollowsTheContractForEveryColor() {
    for (var pixel = 0; pixel < 256 * 256; pixel++) {
      var (color, alpha) = (pixel % 256, pixel / 256);
      var value = color / 255.0;
      var light = (value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4)) * alpha / 255;
      var expected = 255 * (light <= 0.0031308 ? light * 12.92 : 1.055 * Math.Pow(light, 1 / 2.4) - 0.055);
      var prepared = PreparedColors.Prepare([0, (byte)color, 0, (byte)alpha]);
      Assert.InRange(prepared[1], expected - 0.5001, expected + 0.5001);
    }
  }

  [Fact]
  public void BlocksAreCloseToAnOpaqueGradient() {
    var pixels = Create((x, y) => ((byte)(x * 8), (byte)(y * 8), (byte)(120 + x), 255));
    var read = BlockReader.Read(BlockCompressor.Compress(pixels, 32, 32), 32, 32);
    Assert.All(pixels.Zip(read), pair => Assert.InRange(Math.Abs(pair.First - pair.Second), 0, 20));
    Assert.All(read.Where((_, index) => index % 4 == 3), alpha => Assert.Equal(255, alpha));
  }

  /// <summary>A hole that closes, or an edge that fades, changes what the cutoff of a mesh shows.</summary>
  [Fact]
  public void BlocksKeepTheShapeOfAMask() {
    var pixels = PreparedColors.Prepare(Create((x, y) => (60, 200, 40, (byte)((x * 7 + y * 3) % 5 < 2 ? 0 : 255))));
    var read = BlockReader.Read(BlockCompressor.Compress(pixels, 32, 32), 32, 32);
    for (var index = 0; index < pixels.Length; index += 4) {
      Assert.Equal(pixels[index + 3], read[index + 3]);
      // Nothing shines where there is nothing.
      Assert.All(read[index..(index + 3)], color => Assert.True(pixels[index + 3] > 0 || color == 0));
    }
  }

  [Fact]
  public void BlocksKeepAnAlphaThatChangesLittleByLittle() {
    var pixels = PreparedColors.Prepare(Create((x, _) => (200, 100, 50, (byte)(x * 8))));
    var read = BlockReader.Read(BlockCompressor.Compress(pixels, 32, 32), 32, 32);
    Assert.All(pixels.Zip(read), pair => Assert.InRange(Math.Abs(pair.First - pair.Second), 0, 12));
  }

  [Fact]
  public void BlocksGoFromLeftToRightAndThenDown() {
    byte[] pixels = [
      .. Enumerable.Range(0, 64).SelectMany(index => new[]
        { (byte)(index % 8 < 4 ? 255 : 0), (byte)(index / 32 * 255), (byte)0, (byte)255 })
    ];
    var read = BlockReader.Read(BlockCompressor.Compress(pixels, 8, 8), 8, 8);
    // The channels of a color share their last bit, so a 0 beside a 255 becomes a 1.
    Assert.All(pixels.Zip(read), pair => Assert.InRange(Math.Abs(pair.First - pair.Second), 0, 1));
  }

  private static byte[] Create(Func<int, int, (byte Red, byte Green, byte Blue, byte Alpha)> paint)
    => [
      .. Enumerable.Range(0, 32 * 32).Select(index => paint(index % 32, index / 32))
        .SelectMany(pixel => new[] { pixel.Red, pixel.Green, pixel.Blue, pixel.Alpha })
    ];
}
