// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Runtime.InteropServices;

namespace Hecate.Hosting;

/// <summary>Where a frame will be seen.</summary>
/// <param name="Size">Size of the window, in pixels.</param>
/// <param name="Interpolation">
///   Part of the next fixed step that already passed, from 0 to 1, to draw what moves between two steps. It is always 0
///   without <see cref="GameOptions.FixedStepsPerSecond" />.
/// </param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct FrameView(Vector2 Size, float Interpolation) {
  /// <summary>Width divided by height, for the projection of a camera.</summary>
  public float Aspect => Size.X / Size.Y;
}
