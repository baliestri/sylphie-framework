// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Assets;
using Prototype.Assets.Interface;
using Prototype.Assets.Scenes;

namespace Prototype.Assets.Tests;

public sealed class TextsTests {
  [Fact]
  public void SaysWhatThePackHasAndWhatWasChosen() {
    var texture = new TextureReport("mill/ground", [TextureFormat.Rgba8Srgb, TextureFormat.Bc7Srgb],
      TextureFormat.Bc7Srgb, 512, 3 * 1024 * 1024 / 2);
    Assert.Equal("pack: RGBA8 and BC7, 0.5 KB stored, 1.5 MB in the GPU", Texts.Describe(texture));
    Assert.Equal("from the model, 1.5 MB in the GPU", Texts.Describe(texture with { Available = [] }));
    Assert.Equal("12 ms", Texts.GetTime(TimeSpan.FromMilliseconds(12.4)));
  }
}
