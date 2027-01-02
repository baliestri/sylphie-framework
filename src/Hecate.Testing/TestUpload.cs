// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Graphics;

namespace Hecate.Testing;

/// <summary>Counts the same parts as an upload to the graphics card, and sends nothing.</summary>
internal sealed class TestUpload<T>(
  TestBackend backend,
  Action next,
  Func<bool> isComplete,
  Func<float> getProgress,
  Func<IReadOnlyList<T>> add
) : IUpload<T> {
  private bool _isClosed;

  public float Progress => getProgress();

  public void Dispose()
    => _isClosed = true;

  public bool Advance() {
    Verify();
    if (isComplete()) { return false; }

    next();
    return !isComplete();
  }

  public IReadOnlyList<T> Complete() {
    Verify();
    if (!isComplete()) { throw new InvalidOperationException("The upload is not complete. Call Advance."); }

    var result = add();
    _isClosed = true;
    return result;
  }

  private void Verify() {
    backend.VerifyThread();
    if (_isClosed) { throw new InvalidOperationException("The upload was already completed or disposed."); }
  }
}
