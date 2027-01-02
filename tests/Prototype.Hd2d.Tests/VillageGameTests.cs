// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Graphics;
using Hecate.Input;

namespace Prototype.Hd2d.Tests;

/// <summary>Plays the whole program, from its loading screen to its end.</summary>
public sealed class VillageGameTests {
  [Fact]
  public void OpensAndCloses() {
    using var run = Showcase.Open();
    run.Advance(60);
    Assert.NotEmpty(run.Frame.Meshes);
    var start = run.Game.Stage.Walker.Feet;
    run.Change(input => input.SetKey(Key.D, true));
    run.Advance(30);
    Assert.NotEqual(start, run.Game.Stage.Walker.Feet);
    run.Press(Key.Escape);
    Assert.False(run.IsRunning);
  }

  [Fact]
  public void TheSameStepsGiveTheSameFrames() {
    Assert.Equal(Play(), Play());

    static List<OverlayQuad[]> Play() {
      List<OverlayQuad[]> frames = [];
      using var run = Showcase.Start("--panel", "scene");
      for (var step = 0; step < 8; step++) {
        run.Press(Key.Down, Key.Enter);
        frames.Add(run.Frame.Overlay.ToArray());
      }

      return frames;
    }
  }
}
