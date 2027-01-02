// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Input;

namespace Prototype.Audio.Tests;

/// <summary>Plays the whole program, from its loading screen to its end.</summary>
public sealed class AudioGameTests {
  [Fact]
  public void OpensPlaysAndCloses() {
    using var run = Showcase.Open();
    run.Advance(60);
    Assert.NotEqual(0, run.Frame.Overlay.Length);
    run.Press(Key.Enter);
    Assert.True(run.Audio.ContainsAnyExcept(0));
    run.Press(Key.Escape);
    Assert.False(run.IsRunning);
  }

  [Fact]
  public void TheSameStepsGiveTheSameFrames() {
    Assert.Equal(Play(), Play());

    static List<float[]> Play() {
      List<float[]> frames = [];
      using var run = Showcase.Start();
      for (var step = 0; step < 8; step++) {
        run.Press(Key.Down, Key.Enter);
        frames.Add(run.Audio.ToArray());
      }

      return frames;
    }
  }
}
