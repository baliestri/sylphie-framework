// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Microsoft.Win32.SafeHandles;

namespace Prototype.Assets.Packs;

/// <summary>A pack in the disk, which stays open.</summary>
internal sealed class PackFile(string path) : IPackContent, IDisposable {
  private readonly SafeFileHandle _file =
    File.OpenHandle(path, options: FileOptions.Asynchronous | FileOptions.RandomAccess);

  public void Dispose()
    => _file.Dispose();

  public long Length => RandomAccess.GetLength(_file);

  public async ValueTask ReadAsync(long offset, Memory<byte> buffer, CancellationToken cancellation) {
    while (buffer.Length > 0) {
      var count = await RandomAccess.ReadAsync(_file, buffer, offset, cancellation).ConfigureAwait(false);
      if (count == 0) { throw new EndOfStreamException("The file ends too early."); }

      (offset, buffer) = (offset + count, buffer[count..]);
    }
  }
}
