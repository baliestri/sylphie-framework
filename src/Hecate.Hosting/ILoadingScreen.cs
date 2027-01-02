// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Hecate.Assets;
using Hecate.Graphics;

namespace Hecate.Hosting;

/// <summary>
///   What the window shows while a game loads. The host decides how much is loaded, fills the background, and hides the
///   screen at the end.
/// </summary>
/// <remarks>
///   Before there is a graphics card, the host draws the rectangles by itself. It only knows their area, their source, and
///   their color, and the areas must be in whole pixels.
/// </remarks>
public interface ILoadingScreen {
  /// <summary>Color behind everything, which also covers the first frames of the game while it disappears.</summary>
  Vector4 Background { get; }

  /// <summary>
  ///   Returns the image of the rectangles, whose first pixel is white. It is called once, before the window appears.
  /// </summary>
  /// <exception cref="AssetException">The image is missing or is not valid.</exception>
  ImageData LoadImage();

  /// <summary>Adds the rectangles of the screen to a list, over the background.</summary>
  /// <param name="quads">List that receives them.</param>
  /// <param name="size">Size of the window, in pixels.</param>
  /// <param name="progress">How much is loaded, from 0 to 1, without jumps.</param>
  /// <param name="opacity">Opacity of everything, which goes to 0 at the end.</param>
  void Draw(ICollection<OverlayQuad> quads, Vector2 size, float progress, float opacity);
}
