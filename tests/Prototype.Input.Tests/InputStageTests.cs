// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Input;
using Hecate.Testing;

namespace Prototype.Input.Tests;

public sealed class InputStageTests : ShowcaseTest {
  private readonly TestRun<InputGame> _run;

  public InputStageTests()
    => _run = Start();

  [Fact]
  public void EscapeQuits() {
    Assert.False(_run.Game.Stage.IsQuitting);
    _run.Press(Key.Escape);
    Assert.True(_run.Game.Stage.IsQuitting);
  }

  [Fact]
  public void ThePieceMovesOnTheScreen() {
    var before = _run.Frame.Overlay.ToArray();
    Assert.NotEmpty(before);
    _run.Change(state => state.AddWheel(1));
    _run.Advance();
    Assert.NotEqual(before, _run.Frame.Overlay.ToArray());
  }

  [Fact]
  public void TheCommandsFollowTheFamilyThatThePlayerPrefers() {
    _run.Change(state => state.SetGamepad(true, GamepadFamily.Xbox));
    _run.Advance();
    _run.Press(GamepadButton.LeftStick);
    var before = _run.Frame.Overlay.ToArray();
    _run.Game.Player.PreferredGamepadFamily = GamepadFamily.PlayStation;
    _run.Advance();
    Assert.NotEqual(before, _run.Frame.Overlay.ToArray());
    _run.Game.Player.PreferredGamepadFamily = null;
    _run.Advance();
    Assert.Equal(before, _run.Frame.Overlay.ToArray());
  }

  [Theory]
  [InlineData(SimulatedDevice.Keyboard, InputDevice.KeyboardAndMouse)]
  [InlineData(SimulatedDevice.Gamepad, InputDevice.Gamepad)]
  public void TheSimulationUsesItsDevice(SimulatedDevice device, InputDevice expected) {
    _run.Change(state => Simulation.Press(state, device));
    _run.Advance(10);
    Assert.Equal(expected, _run.Game.Player.Device);
    Assert.True(_run.Game.Stage.Piece.Position.X > 0);
  }
}
