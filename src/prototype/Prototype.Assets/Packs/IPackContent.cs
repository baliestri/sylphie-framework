// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Prototype.Assets.Packs;

/// <summary>Bytes that can be read from any place, by more than one thread.</summary>
internal interface IPackContent {
  long Length { get; }

  /// <summary>Fills the whole buffer, or throws when the content ends before it.</summary>
  ValueTask ReadAsync(long offset, Memory<byte> buffer, CancellationToken cancellation);
}
