// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Assets;

namespace Prototype.Images.Tests;

public sealed class ImageOptionsTests {
  [Fact]
  public void UsesDefaults() {
    var options = ImageOptions.Parse([]);
    Assert.Equal((1600, 900, ImagePreset.Walk), (options.Width, options.Height, options.Preset));
    Assert.Equal((0, 0, 1, ImageCost.Shadow), (options.Turns, options.Zoom, options.Opacity, options.Cost));
    Assert.Equal((null, null, 3000), (options.Capture, options.BenchmarkSeconds, options.CaptureMilliseconds));
    Assert.False(options.Sun.IsNight);
  }

  [Fact]
  public void ReadsEveryOption() {
    var options = ImageOptions.Parse([
      "--size", "1920x1080", "--preset", "many", "--cost", "mask", "--light", "night", "--sun", "370x60", "--opacity",
      "0.25", "--turns", "3", "--zoom", "-2", "--capture", "many.png", "--time", "700", "--benchmark", "15"
    ]);
    Assert.Equal((1920, 1080, ImagePreset.Many), (options.Width, options.Height, options.Preset));
    Assert.Equal((3, -2, 0.25f, ImageCost.Mask), (options.Turns, options.Zoom, options.Opacity, options.Cost));
    Assert.Equal(("many.png", 15, 700), (options.Capture, options.BenchmarkSeconds, options.CaptureMilliseconds));
    Assert.Equal(new Sunlight(10, 60, true), options.Sun);
  }

  [Fact]
  public void ReadsEachName() {
    Assert.All(Enum.GetValues<ImagePreset>(),
      preset => Assert.Equal(preset, ImageOptions.Parse(["--preset", preset.ToString().ToLowerInvariant()]).Preset));
    Assert.All(Enum.GetValues<ImageCost>(),
      cost => Assert.Equal(cost, ImageOptions.Parse(["--cost", cost.ToString().ToLowerInvariant()]).Cost));
  }

  [Fact]
  public void ReadsTheFormatOfTheTextures() {
    Assert.Equal(TextureFormat.Bc7Srgb, ImageOptions.Parse([]).Texture);
    Assert.Equal(TextureFormat.Bc7Srgb, ImageOptions.Parse(["--texture", "bc7"]).Texture);
    Assert.Equal(TextureFormat.Rgba8Srgb, ImageOptions.Parse(["--texture", "rgba8"]).Texture);
  }

  [Fact]
  public void ReadsTheCamera() {
    Assert.True(ImageOptions.Parse(["--camera", "perspective"]).HasPerspective);
    Assert.False(ImageOptions.Parse(["--camera", "orbit"]).HasPerspective);
    Assert.False(ImageOptions.Parse([]).HasPerspective);
  }

  [Theory]
  [InlineData("--size", "1920")]
  [InlineData("--size", "0x1080")]
  [InlineData("--preset", "snow")]
  [InlineData("--texture", "bc1")]
  [InlineData("--preset", "Walk")]
  [InlineData("--cost", "all")]
  [InlineData("--light", "dusk")]
  [InlineData("--sun", "40")]
  [InlineData("--sun", "0x4")]
  [InlineData("--sun", "0x91")]
  [InlineData("--opacity", "1.1")]
  [InlineData("--opacity", "-0.1")]
  [InlineData("--opacity", "NaN")]
  [InlineData("--camera", "free")]
  [InlineData("--turns", "-1")]
  [InlineData("--zoom", "far")]
  [InlineData("--time", "-1")]
  [InlineData("--benchmark", "0")]
  [InlineData("--capture")]
  [InlineData("--unknown", "1")]
  public void RejectsInvalidArguments(params string[] arguments) {
    var error = Assert.Throws<FormatException>(() => ImageOptions.Parse(arguments));
    Assert.Contains(arguments[0], error.Message, StringComparison.Ordinal);
  }
}
