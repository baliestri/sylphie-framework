// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Assets;
using Hecate.Hosting;

namespace Hecate.Testing;

/// <summary>Takes the samples that a sound card would play in the time of each frame, in the thread of the game.</summary>
internal sealed class TestSound(Action<Span<float>> read) : IGameSound {
  private const int CHANNELS = 2;

  private const int
    BLOCK = SoundData.SAMPLE_RATE / 100 * CHANNELS; // Most samples at once, as the real output asks for.

  private bool _isOver;
  private long _played;
  private float[] _samples = [];
  private TimeSpan _time;

  /// <summary>Samples of the last frame.</summary>
  internal ReadOnlySpan<float> Samples => _samples;

  public Exception? Failure { get; private set; }

  public void Dispose()
    => _isOver = true;

  internal void Play(TimeSpan time) {
    if (_isOver) { return; }

    // From the start, so that what does not complete a sample is never lost.
    _time += time;
    var end = _time.Ticks * SoundData.SAMPLE_RATE / TimeSpan.TicksPerSecond * CHANNELS;
    _samples = new float[end - _played];
    _played = end;
    try {
      for (var start = 0; start < _samples.Length; start += BLOCK)
        read(_samples.AsSpan(start, Math.Min(BLOCK, _samples.Length - start)));
    }
    catch (Exception error) { (Failure, _isOver) = (error, true); } // The host ends the game, as with the real output.
  }
}
