// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Input;

namespace Prototype.Interface.Tests;

public sealed class InterfaceStageTests {
  [Fact]
  public void TheMenuChangesThePage() {
    using var run = Showcase.Start(Page.Buttons);
    var before = run.GetQuads();
    run.Press(Key.Down, Key.Enter);
    Assert.Equal(Page.Values, run.Game.Stage.Page);
    Assert.NotEqual(before, run.GetQuads());
  }

  [Theory]
  [InlineData(Page.Buttons)]
  [InlineData(Page.Layout)]
  [InlineData(Page.Text)]
  [InlineData(Page.Surfaces)]
  [InlineData(Page.Values)]
  [InlineData(Page.Drag)]
  [InlineData(Page.Settings)]
  [InlineData(Page.Hud)]
  public void TheMenuStartsAtThePage(Page page) {
    using var run = Showcase.Start(page);
    run.Press(Key.Enter);
    Assert.Equal(page, run.Game.Stage.Page);
  }

  [Fact]
  public void EscapeAsksBeforeQuitting() {
    using var run = Showcase.Start(Page.Buttons);
    run.Press(Key.Escape);
    Assert.False(run.Game.Stage.IsQuitting);
    run.Press(Key.Escape, Key.Escape, Key.Enter);
    Assert.False(run.Game.Stage.IsQuitting);
    run.Press(Key.Escape, Key.Right, Key.Enter);
    Assert.True(run.Game.Stage.IsQuitting);
    Assert.False(run.IsRunning);
  }

  [Fact]
  public void TheMenuTurnsTheMotionOnAndOff() {
    using var run = Showcase.Start(Page.Buttons);
    for (var page = 0; page < Enum.GetValues<Page>().Length; page++) run.Press(Key.Down);

    run.Press(Key.Enter);
    Assert.True(run.Game.Stage.IsAnimated);
    run.Press(Key.Enter);
    Assert.False(run.Game.Stage.IsAnimated);
  }

  [Theory]
  [InlineData(InputDevice.KeyboardAndMouse)]
  [InlineData(InputDevice.Gamepad)]
  public void TheSimulationUsesItsDevice(InputDevice device) {
    foreach (var page in Enum.GetValues<Page>()) {
      using var run = Showcase.Start(page);
      var before = run.GetQuads();
      for (var frame = 0; frame < Simulation.FRAMES; frame++) {
        var current = frame;
        run.Change(state => Simulation.Play(state, page, device, current));
        run.Advance();
      }

      Assert.Equal(device, run.Game.Player.Device);
      Assert.Equal(page, run.Game.Stage.Page);
      Assert.NotEqual(before, run.GetQuads());
    }
  }
}
