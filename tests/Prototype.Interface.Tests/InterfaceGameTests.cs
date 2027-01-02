// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Graphics;
using Hecate.Input;

namespace Prototype.Interface.Tests;

/// <summary>Plays the whole program, from its loading screen to its end.</summary>
public sealed class InterfaceGameTests {
  [Fact]
  public void OpensAndCloses() {
    using var run = Showcase.Open(Page.Buttons);
    run.Advance(60);
    Assert.NotEqual(0, run.Frame.Overlay.Length);
    run.Press(Key.Right, Key.Up, Key.Enter);
    Assert.Equal(1, run.Game.Stage.Buttons.Count);
    run.Press(Key.Escape, Key.Right, Key.Enter);
    Assert.False(run.IsRunning);
  }

  [Fact]
  public void TheSameStepsGiveTheSameFrames() {
    Assert.Equal(Play(), Play());

    static List<OverlayQuad[]> Play() {
      List<OverlayQuad[]> frames = [];
      using var run = Showcase.Start(Page.Buttons);
      for (var step = 0; step < 8; step++) {
        run.Press(Key.Down, Key.Enter);
        frames.Add(run.Frame.Overlay.ToArray());
      }

      return frames;
    }
  }
}
