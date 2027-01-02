// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Runtime.InteropServices;

namespace Hecate.Hosting;

/// <summary>Time of a frame.</summary>
/// <param name="Seconds">
///   How much the game advances, which is never more than <see cref="GameOptions.LONGEST_FRAME_SECONDS" />.
/// </param>
/// <param name="Elapsed">Time since the previous frame, without a limit, such as to measure it.</param>
/// <param name="Total">Time since the end of the loading, without a limit.</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct GameTime(float Seconds, TimeSpan Elapsed, TimeSpan Total);
