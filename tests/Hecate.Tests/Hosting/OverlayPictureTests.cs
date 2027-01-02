// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using Hecate.Assets;
using Hecate.Graphics;
using Hecate.Hosting;

namespace Hecate.Tests.Hosting;

public sealed class OverlayPictureTests {
  /// <summary>White, red, and half of a green, which is already multiplied by its alpha.</summary>
  private readonly static ImageData _image =
    new(3, 1, [255, 255, 255, 255, 255, 0, 0, 255, 0, 128, 0, 128]);

  private readonly OverlayPicture _picture = new(_image);

  [Fact]
  public void StartsBlackAndOpaque() {
    Draw();
    Assert.Equal((2, 2), (_picture.Width, _picture.Height));
    Assert.Equal([0, 0, 0, 255], Read(1, 1));
  }

  [Fact]
  public void FillsAnAreaWithTheWhiteCorner() {
    Draw(Create(new RectangleF(1, 0, 1, 2), RectangleF.Empty, new Vector4(0.2f, 0.4f, 0.6f, 1)));
    Assert.Equal([0, 0, 0, 255], Read(0, 1));
    Assert.Equal([51, 102, 153, 255], Read(1, 1));
  }

  [Fact]
  public void MixesWhatIsNotOpaqueWithWhatIsBelow() {
    var all = new RectangleF(0, 0, 2, 2);
    Draw(Create(all, RectangleF.Empty, Vector4.One), Create(all, GetPixel(1), new Vector4(1, 1, 1, 0.5f)));
    Assert.Equal([255, 128, 128, 255], Read(0, 0));
    Draw(Create(all, RectangleF.Empty, Vector4.One), Create(all, GetPixel(2), Vector4.One));
    Assert.Equal([127, 255, 127, 255], Read(0, 0));
  }

  [Fact]
  public void LeavesOutWhatIsOutsideOfThePicture() {
    Draw(Create(new RectangleF(-5, -5, 6, 6), GetPixel(1), Vector4.One));
    Assert.Equal([255, 0, 0, 255], Read(0, 0));
    Assert.Equal([0, 0, 0, 255], Read(1, 1));
  }

  [Fact]
  public void DrawsASmallerPictureAfterALargerOne() {
    _picture.Draw(new Vector2(9, 9), []);
    Draw();
    Assert.Equal(2 * 2 * 4, _picture.Pixels.Length);
  }

  private static OverlayQuad Create(RectangleF area, RectangleF source, Vector4 color)
    => new(area, source, color, area);

  /// <summary>The center of a pixel, without what is around it.</summary>
  private static RectangleF GetPixel(int index)
    => new((index + 0.5f) / 3, 0.5f, 0.0001f, 0.0001f);

  private void Draw(params OverlayQuad[] quads)
    => _picture.Draw(new Vector2(2, 2), quads);

  private byte[] Read(int x, int y)
    => _picture.Pixels.Slice((y * _picture.Width + x) * 4, 4).ToArray();
}
