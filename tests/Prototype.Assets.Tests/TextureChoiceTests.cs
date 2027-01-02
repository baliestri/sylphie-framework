// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Assets;
using Prototype.Assets.Scenes;

namespace Prototype.Assets.Tests;

public sealed class TextureChoiceTests {
  private const TextureFormat PIXELS = TextureFormat.Rgba8Srgb;
  private const TextureFormat BLOCKS = TextureFormat.Bc7Srgb;

  [Theory]
  [InlineData(null, true, BLOCKS)]
  [InlineData(null, false, PIXELS)]
  [InlineData(PIXELS, true, PIXELS)]
  [InlineData(PIXELS, false, PIXELS)]
  [InlineData(BLOCKS, true, BLOCKS)]
  public void TakesTheFormatThatTheCardReads(TextureFormat? asked, bool readsBlocks, TextureFormat expected) {
    var choose = TextureChoice.Create(asked, format => format == PIXELS || readsBlocks);
    Assert.Equal(expected, choose([PIXELS, BLOCKS]));
    Assert.Equal(PIXELS, choose([PIXELS])); // A small texture only has pixels.
  }

  [Fact]
  public void SaysThatTheCardDoesNotReadWhatWasAskedFor() {
    var error = Assert.Throws<NotSupportedException>(() => TextureChoice.Create(BLOCKS, format => format == PIXELS));
    Assert.Contains("does not read Bc7Srgb", error.Message, StringComparison.Ordinal);
  }
}
