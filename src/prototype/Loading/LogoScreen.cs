// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Diagnostics.CodeAnalysis;
using System.Drawing;
using System.Numerics;
using Hecate.Assets;
using Hecate.Graphics;
using Hecate.Hosting;

namespace Prototype.Loading;

/// <summary>The logo of the framework, whose head is made of blocks that fall while a showcase loads.</summary>
/// <param name="load">Returns the content of <c>loading.png</c>.</param>
internal sealed class LogoScreen(Func<ImageData> load) : ILoadingScreen {
  private HeadAssembly? _head;

  /// <summary>Reads the picture from its file.</summary>
  [SuppressMessage("ReSharper", "UnusedMember.Global",
    Justification = "Each showcase has its own copy, and one of them gives the picture.")]
  public LogoScreen()
    : this(() => ImageLoader.Load(Path.Combine(AppContext.BaseDirectory, "Assets", "loading.png"))) {
  }

  public Vector4 Background { get; } = new(0x2C / 255f, 0x31 / 255f, 0x45 / 255f, 1); // As in the brand.

  public ImageData LoadImage() {
    var image = load();
    _head = new HeadAssembly(image, LoadingImage.Head);
    return image;
  }

  public void Draw(ICollection<OverlayQuad> quads, Vector2 size, float progress, float opacity) {
    var layout = LoadingLayout.Create(size);
    _head!.Draw(quads, layout.Head, progress, opacity);
    quads.Add(new OverlayQuad(layout.Name, GetSource(LoadingImage.Name), new Vector4(1, 1, 1, opacity), layout.Name));
  }

  /// <summary>Returns a part of the image as the overlay asks for it, from 0 to 1.</summary>
  private static RectangleF GetSource(Rectangle part)
    => new((float)part.X / LoadingImage.Size.Width, (float)part.Y / LoadingImage.Size.Height,
      (float)part.Width / LoadingImage.Size.Width, (float)part.Height / LoadingImage.Size.Height);
}
