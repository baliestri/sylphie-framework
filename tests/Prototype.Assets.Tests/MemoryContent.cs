// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Prototype.Assets.Packs;

namespace Prototype.Assets.Tests;

/// <summary>A pack in memory, which a test can damage, and which remembers what was read.</summary>
internal sealed class MemoryContent(byte[] content) : IPackContent {
  public List<(long Offset, int Length)> Reads { get; } = [];

  public long Length => content.Length;

  public ValueTask ReadAsync(long offset, Memory<byte> buffer, CancellationToken cancellation) {
    cancellation.ThrowIfCancellationRequested();
    Reads.Add((offset, buffer.Length));
    content.AsMemory(checked((int)offset), buffer.Length).CopyTo(buffer);
    return ValueTask.CompletedTask;
  }
}
