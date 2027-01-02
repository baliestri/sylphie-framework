// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Prototype.Assets.Format;

/// <summary>Where an asset is in the pack, and what it has.</summary>
/// <param name="Name">Name of the asset. Only two versions of one texture share it.</param>
/// <param name="Kind">What it is.</param>
/// <param name="First">Width in pixels, or number of vertices, or 0.</param>
/// <param name="Second">Height in pixels, or number of indices, or 0.</param>
/// <param name="Size">Bytes when it is in memory.</param>
/// <param name="IsCompressed">Whether it is stored in Brotli.</param>
/// <param name="Offset">Where it starts, from the start of the file.</param>
/// <param name="StoredSize">Bytes that it takes in the file.</param>
/// <param name="Hash">SHA-256 of what is stored.</param>
internal sealed record PackEntry(
  string Name,
  PackKind Kind,
  int First,
  int Second,
  int Size,
  bool IsCompressed,
  long Offset,
  int StoredSize,
  byte[] Hash
);
