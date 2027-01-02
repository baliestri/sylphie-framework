// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Assets;

namespace Prototype.Assets.Tests;

public sealed class OptionsTests {
  [Fact]
  public void StartsWithThePackAndTheFirstScene() {
    var options = Options.Parse([]);
    Assert.Equal(("mill", null, null, null, 1920, 1080),
      (options.Scene, options.Originals, options.Texture, options.Measure, options.Width, options.Height));
  }

  [Fact]
  public void ReadsEveryOption() {
    var options = Options.Parse([
      "--scene", "village", "--source", "files", "--originals", "src", "--texture", "rgba8", "--capture", "a.bmp",
      "--size", "640x360", "--panel", "on"
    ]);
    Assert.Equal(("village", "src", TextureFormat.Rgba8Srgb, "a.bmp", 640, 360, true),
      (options.Scene, options.Originals, options.Texture, options.Capture, options.Width, options.Height,
        options.HasPanel));
    Assert.Equal(TextureFormat.Bc7Srgb, Options.Parse(["--texture", "bc7"]).Texture);
    Assert.Equal(20, Options.Parse(["--measure", "20"]).Measure);
  }

  [Theory]
  [InlineData("--scene", "--scene", "city")]
  [InlineData("--scene", "--scene")]
  [InlineData("--source", "--source", "web")]
  [InlineData("--source files", "--source", "files")]
  [InlineData("--originals", "--originals", "src")]
  [InlineData("--texture bc7", "--texture", "bc7", "--source", "files", "--originals", "src")]
  [InlineData("--texture", "--texture", "png")]
  [InlineData("--size", "--size", "1920")]
  [InlineData("--size", "--size", "0x10")]
  [InlineData("--measure", "--measure", "0")]
  [InlineData("--measure", "--measure", "2", "--capture", "a.bmp")]
  [InlineData("--panel", "--panel", "on")]
  [InlineData("--other", "--other", "1")]
  public void SaysWhichOptionIsWrong(string option, params string[] arguments) {
    var error = Assert.Throws<FormatException>(() => Options.Parse(arguments));
    Assert.StartsWith($"{option}: ", error.Message, StringComparison.Ordinal);
  }
}
