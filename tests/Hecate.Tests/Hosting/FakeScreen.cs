// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using Hecate.Assets;
using Hecate.Graphics;
using Hecate.Hosting;

namespace Hecate.Tests.Hosting;

/// <summary>A loading screen that keeps what it was asked to draw.</summary>
internal sealed class FakeScreen : ILoadingScreen {
  public static ImageData Image { get; } = new(1, 1, [255, 255, 255, 255]);
  public List<float> Shown { get; } = [];
  public List<float> Opacities { get; } = [];
  public Vector4 Background => Vector4.One;

  public ImageData LoadImage()
    => Image;

  public void Draw(ICollection<OverlayQuad> quads, Vector2 size, float progress, float opacity) {
    Shown.Add(progress);
    Opacities.Add(opacity);
    var area = new RectangleF(0, 0, 10, 10);
    quads.Add(new OverlayQuad(area, RectangleF.Empty, new Vector4(1, 1, 1, opacity), area));
  }
}
