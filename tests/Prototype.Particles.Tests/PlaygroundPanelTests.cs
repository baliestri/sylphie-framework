// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Hecate.Input;

namespace Prototype.Particles.Tests;

public sealed class PlaygroundPanelTests {
  private const float RATE = 469;
  private const float SPEED = 537;
  private const float LEFT = 44;

  private const float RIGHT = 443;

  // Places in a window of 1920 by 1080, from a capture of the panel.
  private readonly static Vector2 _altar = new(346, 300);
  private readonly static Vector2 _day = new(108, 579);
  private readonly static Vector2 _pause = new(141, 629);
  private readonly static Vector2 _reset = new(346, 629);
  private readonly static Vector2 _scene = new(1200, 500);

  [Fact]
  public void ThePointerUsesEveryControl() {
    using var run = Showcase.Start();
    run.Click(_altar);
    Assert.Equal(ParticlePreset.Altar, run.Game.Playground.Preset.Value);
    run.Click(_day);
    Assert.Equal(SceneLight.Day, run.Game.Playground.Light.Value);
    run.Click(new Vector2(RIGHT, RATE));
    Assert.Equal(2, run.Game.Playground.Rate.Value, 3);
    run.Click(new Vector2(LEFT, SPEED));
    Assert.Equal(0, run.Game.Playground.Speed.Value, 3);
    run.Click(_pause);
    Assert.True(run.Game.Playground.IsPaused.Value);
    Assert.True(run.Game.Playground.Stage.AliveCount > 0);
    run.Click(_reset);
    Assert.Equal(0, run.Game.Playground.Stage.AliveCount); // The time is stopped, so no one is born.
  }

  [Fact]
  public void TheKeyboardUsesEveryControl() {
    using var run = Showcase.Start();
    // From the current preset, the buttons and the sliders follow each other from the top to the bottom.
    run.Press(Key.Down, Key.Right, Key.Enter);
    Assert.Equal(ParticlePreset.Altar, run.Game.Playground.Preset.Value);
    run.Press(Key.Down, Key.Down, Key.Down, Key.Right);
    Assert.Equal(1.05f, run.Game.Playground.Rate.Value, 3);
    run.Press(Key.Down, Key.Left);
    Assert.Equal(0.9f, run.Game.Playground.Speed.Value, 3);
    run.Press(Key.Down, Key.Left, Key.Left, Key.Enter);
    Assert.Equal(SceneLight.Day, run.Game.Playground.Light.Value);
    run.Press(Key.Down, Key.Enter);
    Assert.True(run.Game.Playground.IsPaused.Value);
    run.Press(Key.Right, Key.Enter);
    Assert.Equal(0, run.Game.Playground.Stage.AliveCount);
  }

  [Fact]
  public void TheControllerUsesEveryControl() {
    using var run = Showcase.Start();
    run.Change(state => state.SetGamepad(true));
    run.Advance();
    run.Press(GamepadButton.DpadDown, GamepadButton.DpadRight, GamepadButton.South);
    Assert.Equal(ParticlePreset.Altar, run.Game.Playground.Preset.Value);
    run.Press(GamepadButton.DpadDown, GamepadButton.DpadDown, GamepadButton.DpadDown, GamepadButton.DpadRight);
    Assert.Equal(1.05f, run.Game.Playground.Rate.Value, 3);
    run.Press(GamepadButton.DpadDown, GamepadButton.DpadLeft);
    Assert.Equal(0.9f, run.Game.Playground.Speed.Value, 3);
    run.Press(GamepadButton.DpadDown, GamepadButton.DpadLeft, GamepadButton.DpadLeft, GamepadButton.South);
    Assert.Equal(SceneLight.Day, run.Game.Playground.Light.Value);
    run.Press(GamepadButton.DpadDown, GamepadButton.South);
    Assert.True(run.Game.Playground.IsPaused.Value);
    run.Press(GamepadButton.DpadRight, GamepadButton.South);
    Assert.Equal(0, run.Game.Playground.Stage.AliveCount);
  }

  [Fact]
  public void TheStickMovesTheFocus() {
    using var run = Showcase.Start();
    run.Change(state => state.SetGamepad(true));
    run.Advance();
    run.Change(state => state.SetAxis(GamepadAxis.LeftX, 1));
    run.Advance();
    run.Change(state => state.SetAxis(GamepadAxis.LeftX, 0));
    run.Advance();
    run.Press(GamepadButton.South);
    Assert.Equal(ParticlePreset.Sparks, run.Game.Playground.Preset.Value);
  }

  [Fact]
  public void DraggingTheRateOnlyChangesTheEmittersAtTheEnd() {
    using var run = Showcase.Start();
    var emitter = run.Game.Playground.Stage.Emitters[0];
    run.Point(new Vector2((LEFT + RIGHT) / 2, RATE));
    run.Point(new Vector2((LEFT + RIGHT) / 2, RATE), true);
    run.Point(new Vector2(RIGHT, RATE), true);
    Assert.Same(emitter, run.Game.Playground.Stage.Emitters[0]);
    run.Point(new Vector2(RIGHT, RATE));
    Assert.NotSame(emitter, run.Game.Playground.Stage.Emitters[0]);
    Assert.Equal(2, run.Game.Playground.Rate.Value, 3);
  }

  [Fact]
  public void HiddenItTakesNothingFromThePlayer() {
    using var run = Showcase.Start();
    Assert.True(run.Game.Panel.HasFocus);
    run.Press(Key.F1);
    Assert.False(run.Game.Panel.IsVisible);
    Assert.False(run.Game.Panel.HasFocus);
    Assert.Equal(0, run.Frame.Overlay.Length);

    run.Press(Key.Right, Key.Enter, Key.Down, Key.Enter);
    run.Click(_altar);
    Assert.False(run.Game.Panel.IsPointerOver);
    Assert.Equal(ParticlePreset.Fire, run.Game.Playground.Preset.Value);
    run.Change(state => state.SetGamepad(true));
    run.Advance();
    run.Press(GamepadButton.DpadRight, GamepadButton.South);
    Assert.Equal(ParticlePreset.Fire, run.Game.Playground.Preset.Value);
    Assert.False(run.Game.Panel.IsQuitting);
  }

  [Fact]
  public void TheFocusComesBackToWhereItWas() {
    using var run = Showcase.Start();
    run.Press(Key.Down, Key.Down, Key.Right);
    run.Press(Key.F1, Key.Down, Key.F1, Key.Enter);
    Assert.Equal(ParticlePreset.Order, run.Game.Playground.Preset.Value);
  }

  [Fact]
  public void HidingItInTheMiddleOfADragLeavesTheRate() {
    using var run = Showcase.Start();
    run.Point(new Vector2((LEFT + RIGHT) / 2, RATE), true);
    run.Point(new Vector2(RIGHT, RATE), true);
    run.Press(Key.F1);
    run.Point(new Vector2(RIGHT, RATE));
    run.Press(Key.F1);
    Assert.Equal(1, run.Game.Playground.Rate.Value, 3);
    // The slider starts from there too.
    run.Click(new Vector2((LEFT + RIGHT) / 2, RATE));
    Assert.Equal(1, run.Game.Playground.Rate.Value, 3);
  }

  [Theory]
  [InlineData(true)]
  [InlineData(false)]
  public void EscapeClosesTheProgram(bool isVisible) {
    using var run = Showcase.Start("--panel", isVisible ? "on" : "off");
    run.Press(Key.Escape);
    Assert.True(run.Game.Panel.IsQuitting);
  }

  [Fact]
  public void TheControllerLeavesThePanelAndNotTheProgram() {
    using var run = Showcase.Start();
    run.Change(state => state.SetGamepad(true));
    run.Advance();
    run.Press(GamepadButton.East);
    Assert.False(run.Game.Panel.IsVisible);
    run.Press(GamepadButton.East);
    Assert.False(run.Game.Panel.IsQuitting);
    run.Press(GamepadButton.Start);
    Assert.True(run.Game.Panel.IsVisible);
  }

  [Fact]
  public void TheWheelOverThePanelIsNotForTheCamera() {
    using var run = Showcase.Start();
    var height = run.Game.Playground.Camera.Height;
    run.Point(_reset);
    run.Change(state => state.AddWheel(-2));
    run.Advance();
    run.Advance(40);
    Assert.Equal(height, run.Game.Playground.Camera.Height, 3);
    run.Point(_scene);
    run.Change(state => state.AddWheel(-2));
    run.Advance();
    run.Advance(40);
    Assert.NotEqual(height, run.Game.Playground.Camera.Height, 3);
  }
}
