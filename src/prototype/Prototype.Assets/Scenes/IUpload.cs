// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Prototype.Assets.Scenes;

/// <summary>Something that goes to the GPU in parts. Disposing it before it is complete releases what was sent.</summary>
internal interface IUpload<out T> : IDisposable {
  float Progress { get; }

  /// <summary>Sends the next part. Returns true while there is something left to send.</summary>
  bool Advance();

  /// <summary>Returns what was sent, which then belongs to who called.</summary>
  IReadOnlyList<T> Complete();
}
