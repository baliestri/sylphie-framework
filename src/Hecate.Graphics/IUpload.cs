// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Hecate.Graphics;

/// <summary>Sends resources to the GPU in parts, while the game goes on.</summary>
/// <remarks>
///   Call <see cref="Advance" /> while it returns true, such as once in each frame, and then <see cref="Complete" />.
///   Disposing before <see cref="Complete" /> releases what was sent.
/// </remarks>
/// <typeparam name="T">What identifies each resource.</typeparam>
public interface IUpload<out T> : IDisposable {
  /// <summary>Part of the bytes that were sent, from 0 to 1.</summary>
  float Progress { get; }

  /// <summary>Sends the next part. Returns true while there is something left to send.</summary>
  bool Advance();

  /// <summary>Gives the resources to the renderer, and returns them in the order in which they came.</summary>
  /// <exception cref="InvalidOperationException">Something is left to send, or this was already called.</exception>
  IReadOnlyList<T> Complete();
}
