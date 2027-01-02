// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Runtime.InteropServices;

namespace Prototype.Assets.Scenes;

/// <summary>What it took to load a scene.</summary>
/// <param name="Read">From the start until everything is in memory, which another thread does.</param>
/// <param name="Upload">What the thread of the window did to send it, without the frames between the parts.</param>
/// <param name="Total">From the start until the scene could be drawn.</param>
[StructLayout(LayoutKind.Auto)]
internal readonly record struct LoadTimes(TimeSpan Read, TimeSpan Upload, TimeSpan Total);
