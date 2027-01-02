// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Runtime.InteropServices;
using Hecate.Graphics;

namespace Prototype.Hd2d;

/// <summary>What one frame cost.</summary>
[StructLayout(LayoutKind.Auto)]
public readonly record struct FrameSample {
  /// <summary>Time from the start of the frame to the start of the next one.</summary>
  public TimeSpan Frame { get; init; }

  /// <summary>
  ///   Time that the CPU took to prepare the frame, from the update to the commands, without waiting for the screen.
  /// </summary>
  public TimeSpan Preparation { get; init; }

  /// <summary>Managed memory that the whole frame took, with the panel, in bytes.</summary>
  public long Allocated { get; init; }

  /// <summary>Particles alive.</summary>
  public int Alive { get; init; }

  /// <summary>What the renderer did.</summary>
  public RenderStatistics Statistics { get; init; }
}
