// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Hecate.Assets;
using Hecate.Graphics;

namespace Hecate.Hosting;

/// <summary>
///   Draws the plain rectangles of an overlay without a graphics card, as the renderer would: no gradients, corners, or
///   shadows, and no part of the source outside of its image.
/// </summary>
/// <param name="image">Image of the overlay.</param>
internal sealed class OverlayPicture(ImageData image) {
  private uint[] _pixels = [];

  /// <summary>Width of the last picture.</summary>
  public int Width { get; private set; }

  /// <summary>Height of the last picture.</summary>
  public int Height { get; private set; }

  /// <summary>The last picture, in rows from the top, with four bytes for each pixel.</summary>
  public ReadOnlySpan<byte> Pixels => MemoryMarshal.AsBytes(_pixels.AsSpan(0, Width * Height));

  /// <summary>Draws the rectangles over black, each one over the previous ones.</summary>
  /// <param name="size">Size of the picture, in pixels.</param>
  /// <param name="quads">Rectangles, whose areas are in whole pixels.</param>
  public void Draw(Vector2 size, IReadOnlyList<OverlayQuad> quads) {
    (Width, Height) = ((int)size.X, (int)size.Y);
    if (_pixels.Length < Width * Height) { _pixels = new uint[Width * Height]; }

    _pixels.AsSpan(0, Width * Height).Fill(0xFF000000);
    foreach (var quad in quads) Draw(quad);
  }

  // It runs only a few times, so nothing would optimize it before the end.
  [MethodImpl(MethodImplOptions.AggressiveOptimization)]
  private void Draw(OverlayQuad quad) {
    if (quad.Color.W <= 0) { return; }

    var (left, top) = (Math.Max((int)quad.Area.Left, 0), Math.Max((int)quad.Area.Top, 0));
    var (right, bottom) = (Math.Min((int)quad.Area.Right, Width), Math.Min((int)quad.Area.Bottom, Height));
    var color = quad.Color with { W = 1 } * quad.Color.W;
    if (quad.Source.IsEmpty &&
        quad.Color.W >= 1) {
      var solid = Pack(Read(0, 0) * color);
      for (var y = top; y < bottom; y++) _pixels.AsSpan(y * Width + left, Math.Max(right - left, 0)).Fill(solid);

      return;
    }

    var source = new RectangleF(quad.Source.X * image.Width, quad.Source.Y * image.Height,
      quad.Source.Width * image.Width, quad.Source.Height * image.Height);
    var (stepX, stepY) = (source.Width / quad.Area.Width, source.Height / quad.Area.Height);
    for (var y = top; y < bottom; y++) {
      var row = source.Y + (y - quad.Area.Y + 0.5f) * stepY - 0.5f;
      for (var x = left; x < right; x++) {
        var above = Sample(source.X + (x - quad.Area.X + 0.5f) * stepX - 0.5f, row) * color;
        if (above.W <= 0) { continue; }

        ref var pixel = ref _pixels[y * Width + x];
        pixel = Pack(above + Unpack(pixel) * (1 - above.W));
      }
    }
  }

  /// <summary>Mixes the four pixels around a point, as the graphics card does.</summary>
  [MethodImpl(MethodImplOptions.AggressiveOptimization)]
  private Vector4 Sample(float x, float y) {
    var (left, top) = ((int)MathF.Floor(x), (int)MathF.Floor(y));
    var (right, bottom) = (x - left, y - top);
    return Vector4.Lerp(Vector4.Lerp(Read(left, top), Read(left + 1, top), right),
      Vector4.Lerp(Read(left, top + 1), Read(left + 1, top + 1), right), bottom);
  }

  [MethodImpl(MethodImplOptions.AggressiveInlining)]
  private Vector4 Read(int x, int y)
    => Unpack(MemoryMarshal.Cast<byte, uint>(image.Pixels)[
      Math.Clamp(y, 0, image.Height - 1) * image.Width + Math.Clamp(x, 0, image.Width - 1)]);

  [MethodImpl(MethodImplOptions.AggressiveInlining)]
  private static Vector4 Unpack(uint pixel)
    => new Vector4(pixel & 0xFF, pixel >> 8 & 0xFF, pixel >> 16 & 0xFF, pixel >> 24) / 255;

  [MethodImpl(MethodImplOptions.AggressiveInlining)]
  private static uint Pack(Vector4 color) {
    var bytes = Vector4.Clamp(color, Vector4.Zero, Vector4.One) * 255 + new Vector4(0.5f);
    return (uint)bytes.X | (uint)bytes.Y << 8 | (uint)bytes.Z << 16 | (uint)bytes.W << 24;
  }
}
