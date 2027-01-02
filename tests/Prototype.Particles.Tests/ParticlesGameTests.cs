// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Graphics;
using Hecate.Input;

namespace Prototype.Particles.Tests;

/// <summary>Plays the whole program, from its loading screen to its end.</summary>
public sealed class ParticlesGameTests {
  [Fact]
  public void OpensAndCloses() {
    using var run = Showcase.Open("--preset", "rain");
    run.Advance(60);
    Assert.True(run.Game.Playground.Stage.AliveCount > 0);
    run.Press(Key.I, Key.I); // Without the image of the particles, and with it again.
    Assert.True(run.IsRunning);
    run.Press(Key.Escape);
    Assert.False(run.IsRunning);
  }

  [Fact]
  public void TheSameStepsGiveTheSameFrames() {
    Assert.Equal(Play(), Play());

    static List<OverlayQuad[]> Play() {
      List<OverlayQuad[]> frames = [];
      using var run = Showcase.Start("--preset", "rain");
      for (var step = 0; step < 8; step++) {
        run.Press(Key.Down, Key.Right);
        frames.Add(run.Frame.Overlay.ToArray());
      }

      return frames;
    }
  }
}
