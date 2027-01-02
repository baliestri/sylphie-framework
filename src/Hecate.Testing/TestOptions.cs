// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Hecate.Testing;

/// <summary>How a test runs a game.</summary>
public sealed record TestOptions {
  /// <summary>Time that each frame advances, whatever the computer takes. It is 1/60 s when nothing else is asked for.</summary>
  /// <exception cref="ArgumentOutOfRangeException">The value is not positive.</exception>
  public TimeSpan FrameTime {
    get;
    init
    {
      ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(value, TimeSpan.Zero);
      field = value;
    }
  } = TimeSpan.FromSeconds(1) / 60;

  /// <summary>
  ///   Most time of the computer that a work of the loading can take in another thread, so that a test never waits
  ///   forever. It is the only time that is real.
  /// </summary>
  /// <exception cref="ArgumentOutOfRangeException">The value is not positive.</exception>
  public TimeSpan WorkLimit {
    get;
    init
    {
      ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(value, TimeSpan.Zero);
      field = value;
    }
  } = TimeSpan.FromSeconds(30);
}
