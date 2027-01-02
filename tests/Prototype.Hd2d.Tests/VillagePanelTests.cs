// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Hecate.Input;
using Hecate.Testing;

namespace Prototype.Hd2d.Tests;

public sealed class VillagePanelTests {
  private const float AMOUNT = 281;
  private const float CAMERA = 356;
  private const float LEFT = 44;

  private const float RIGHT = 403;

  // Places in a window of 1920 by 1080, from a capture of the panel.
  private readonly static Vector2 _night = new(315, 159);
  private readonly static Vector2 _rain = new(315, 204);
  private readonly static Vector2 _scene = new(1200, 500);
  private readonly static Vector2 _scenePage = new(135, 105);
  private readonly static Vector2 _effectsPage = new(315, 105);

  [Fact]
  public void ThePointerUsesEveryControl() {
    using var run = Showcase.Start("--panel", "scene");
    run.Click(_night);
    Assert.True(run.Game.Stage.IsNight);
    run.Click(_rain);
    Assert.True(run.Game.Stage.Effects.IsRaining);
    run.Click(new Vector2(RIGHT, AMOUNT));
    Assert.Equal(2, run.Game.Stage.Effects.Amount, 3);
    run.Click(new Vector2(LEFT, AMOUNT));
    Assert.Equal(0, run.Game.Stage.Effects.Amount, 3);
    Assert.Equal(0, run.Game.Stage.Effects.AliveCount);
    run.Click(new Vector2(315, CAMERA));
    Assert.True(run.Game.Camera.HasPerspective);
    run.Click(new Vector2(130, CAMERA));
    Assert.False(run.Game.Camera.HasPerspective);
  }

  [Fact]
  public void TheKeyboardUsesEveryControl() {
    using var run = Showcase.Start("--panel", "scene");
    run.Press(Key.Right, Key.Enter);
    Assert.True(run.Game.Stage.IsNight);
    run.Press(Key.Down, Key.Enter);
    Assert.True(run.Game.Stage.Effects.IsRaining);
    run.Press(Key.Down, Key.Right);
    Assert.Equal(1.05f, run.Game.Stage.Effects.Amount, 3);
    run.Press(Key.Down, Key.Right, Key.Enter);
    Assert.True(run.Game.Camera.HasPerspective);
  }

  [Fact]
  public void TheControllerUsesEveryControl() {
    using var run = Showcase.Start("--panel", "scene");
    run.Change(state => state.SetGamepad(true));
    run.Advance();
    run.Press(GamepadButton.DpadRight, GamepadButton.South);
    Assert.True(run.Game.Stage.IsNight);
    run.Press(GamepadButton.DpadDown, GamepadButton.South);
    Assert.True(run.Game.Stage.Effects.IsRaining);
    run.Press(GamepadButton.DpadDown, GamepadButton.DpadRight);
    Assert.Equal(1.05f, run.Game.Stage.Effects.Amount, 3);
    run.Press(GamepadButton.DpadDown, GamepadButton.DpadRight, GamepadButton.South);
    Assert.True(run.Game.Camera.HasPerspective);
  }

  /// <summary>Each button changes its own effect, and the village shows it in the same frame.</summary>
  [Fact]
  public void ThePointerUsesEveryEffect() {
    using var run = Showcase.Start("--panel", "scene");
    run.Click(_effectsPage);
    foreach (var effect in Enum.GetValues<ImageEffect>()) {
      var (row, column) = Math.DivRem((int)effect, 2);
      var button = new Vector2(130 + column * 185, 158 + row * 46);
      run.Click(button);
      Assert.Equal([effect], GetOff(run));
      run.Click(button);
      Assert.Empty(GetOff(run));
    }

    run.Click(new Vector2(RIGHT, 327));
    run.Click(new Vector2(LEFT, 395));
    Assert.Equal((2, 0), (run.Game.Stage.Image.Bloom, run.Game.Stage.Image.Fog));
    run.Click(new Vector2(346, 470));
    Assert.Equal(PixelSize.Large, run.Game.Stage.Image.Pixels);
    run.Click(new Vector2(223, 470));
    Assert.Equal(PixelSize.Half, run.Game.Stage.Image.Pixels);
    run.Click(_scenePage);
    run.Click(_night);
    Assert.True(run.Game.Stage.IsNight);
    Assert.Empty(GetOff(run));
  }

  /// <summary>From the first control, up to the pages, and then down to the last control.</summary>
  [Fact]
  public void TheKeyboardReachesEveryEffect() {
    using var run = Showcase.Start("--panel", "scene");
    run.Press(Key.Right, Key.Up, Key.Enter);
    run.Press(Key.Down, Key.Enter);
    Assert.Equal([ImageEffect.Bloom], GetOff(run));
    run.Press(Key.Enter, Key.Left, Key.Down, Key.Down, Key.Enter);
    Assert.Equal([ImageEffect.Focus], GetOff(run));
    run.Press(Key.Down, Key.Right, Key.Down, Key.Left);
    Assert.Equal((1.05f, 0.95f), (run.Game.Stage.Image.Bloom, run.Game.Stage.Image.Fog));
    run.Press(Key.Down, Key.Right, Key.Right, Key.Enter);
    Assert.Equal(PixelSize.Large, run.Game.Stage.Image.Pixels);
  }

  [Fact]
  public void TheControllerReachesEveryEffect() {
    using var run = Showcase.Start("--panel", "scene");
    var (start, yaw) = (run.Game.Stage.Walker.Feet, run.Game.Camera.Yaw);
    run.Change(state => state.SetGamepad(true));
    run.Advance();
    run.Press(GamepadButton.DpadRight, GamepadButton.DpadUp, GamepadButton.South, GamepadButton.DpadDown,
      GamepadButton.DpadDown, GamepadButton.South);
    Assert.Equal([ImageEffect.Air], GetOff(run));
    run.Press(GamepadButton.DpadDown, GamepadButton.DpadDown, GamepadButton.DpadRight);
    Assert.Equal(1.05f, run.Game.Stage.Image.Bloom);
    run.Press(GamepadButton.DpadDown, GamepadButton.DpadDown, GamepadButton.South);
    Assert.NotEqual(PixelSize.Window, run.Game.Stage.Image.Pixels);
    Assert.Equal((start, yaw), (run.Game.Stage.Walker.Feet, run.Game.Camera.Yaw));
  }

  /// <summary>On the button of another page, the focus would look like the page that is open.</summary>
  [Fact]
  public void StartsWithTheFocusOnAControlOfThePage() {
    using var run = Showcase.Start("--panel", "effects");
    run.Press(Key.Enter);
    Assert.False(run.Game.Stage.Image.IsOn(ImageEffect.Occlusion));
  }

  [Fact]
  public void TheShortcutsDoTheSameAsThePanel() {
    using var run = Showcase.Start();
    run.Press(Key.L, Key.R, Key.K);
    Assert.True(run.Game is { Stage: { IsNight: true, Effects.IsRaining: true }, Camera.HasPerspective: true });
    run.Press(Key.L, Key.R, Key.K);
    Assert.True(run.Game is { Stage: { IsNight: false, Effects.IsRaining: false }, Camera.HasPerspective: false });
  }

  /// <summary>The left stick is for the panel or for the character, and never for both.</summary>
  [Fact]
  public void TheStickIsNeverForBoth() {
    using var run = Showcase.Start("--panel", "scene");
    var start = run.Game.Stage.Walker.Feet;
    run.Change(state => state.SetGamepad(true));
    run.Advance();
    run.Change(state => state.SetAxis(GamepadAxis.LeftX, 1));
    run.Advance(6);
    Assert.Equal(start, run.Game.Stage.Walker.Feet);
    run.Change(state => state.SetAxis(GamepadAxis.LeftX, 0));
    run.Advance();
    // It moved the focus to the second button.
    run.Press(GamepadButton.South);
    Assert.True(run.Game.Stage.IsNight);

    run.Press(GamepadButton.Start);
    Assert.False(run.Game.Panel.IsVisible);
    run.Change(state => state.SetAxis(GamepadAxis.LeftX, 1));
    run.Advance(6);
    Assert.True(Vector3.Distance(start, run.Game.Stage.Walker.Feet) > 0.3f);
  }

  /// <summary>What is held while the panel closes was for the panel.</summary>
  [Fact]
  public void NoButtonOfThePanelDoesAnythingInTheVillage() {
    using var run = Showcase.Start("--panel", "scene");
    run.Change(state => state.SetGamepad(true));
    run.Advance();
    var (start, yaw, height) = (run.Game.Stage.Walker.Feet, run.Game.Camera.Yaw, run.Game.Camera.Height);
    run.Press(GamepadButton.DpadDown, GamepadButton.DpadUp, GamepadButton.DpadRight, GamepadButton.DpadLeft,
      GamepadButton.South, GamepadButton.East);
    Assert.False(run.Game.Panel.IsVisible);
    Assert.Equal((start, yaw, height), (run.Game.Stage.Walker.Feet, run.Game.Camera.Yaw, run.Game.Camera.Height));
    Assert.False(run.Game.Choices.IsStopped.Value);
  }

  [Fact]
  public void TheKeysThatWalkStillWalkWithThePanel() {
    using var run = Showcase.Start("--panel", "scene");
    var start = run.Game.Stage.Walker.Feet;
    run.Change(state => state.SetKey(Key.D, true));
    run.Advance(6);
    Assert.True(Vector3.Distance(start, run.Game.Stage.Walker.Feet) > 0.3f);
    run.Change(state => state.SetKey(Key.D, false));
    run.Advance();
    run.Press(Key.Enter);
    Assert.False(run.Game.Stage.IsNight); // The focus is still on the first button.
  }

  /// <summary>While the time is stopped, the panel and the camera go on.</summary>
  [Fact]
  public void StoppingTheTimeStopsOnlyTheVillage() {
    using var run = Showcase.Start("--panel", "scene");
    run.Press(Key.Space);
    var (start, yaw) = (run.Game.Stage.Walker.Feet, run.Game.Camera.Yaw);
    var particle = run.Game.Stage.Effects.Emitters[0].Particles[0].Position;
    run.Change(state => state.SetKey(Key.D, true));
    run.Advance();
    run.Press(Key.E);
    run.Advance(10);
    Assert.Equal(start, run.Game.Stage.Walker.Feet);
    Assert.Equal(particle, run.Game.Stage.Effects.Emitters[0].Particles[0].Position);
    Assert.NotEqual(yaw, run.Game.Camera.Yaw);
    run.Click(_night);
    Assert.True(run.Game.Stage.IsNight);
  }

  [Fact]
  public void DraggingOnlyChangesTheEmittersAtTheEnd() {
    using var run = Showcase.Start("--panel", "scene");
    var emitter = run.Game.Stage.Effects.Emitters[0];
    run.Point(new Vector2((LEFT + RIGHT) / 2, AMOUNT));
    run.Point(new Vector2((LEFT + RIGHT) / 2, AMOUNT), true);
    run.Point(new Vector2(RIGHT, AMOUNT), true);
    Assert.Same(emitter, run.Game.Stage.Effects.Emitters[0]);
    run.Point(new Vector2(RIGHT, AMOUNT));
    Assert.NotSame(emitter, run.Game.Stage.Effects.Emitters[0]);
  }

  [Fact]
  public void HiddenItTakesNothingFromThePlayer() {
    using var run = Showcase.Start();
    Assert.False(run.Game.Panel.HasFocus);
    Assert.Equal(0, run.Frame.Overlay.Length);
    run.Press(Key.Right, Key.Enter);
    run.Click(_night);
    Assert.False(run.Game.Panel.IsPointerOver);
    Assert.False(run.Game.Stage.IsNight);
    run.Press(Key.F1);
    Assert.True(run.Game.Panel is { IsVisible: true, HasFocus: true });
    Assert.True(run.Frame.Overlay.Length > 0);
  }

  [Theory]
  [InlineData("scene")]
  [InlineData("off")]
  public void EscapeClosesTheProgram(string panel) {
    using var run = Showcase.Start("--panel", panel);
    run.Press(Key.Escape);
    Assert.True(run.Game.Panel.IsQuitting);
  }

  [Fact]
  public void TheControllerLeavesThePanelAndNotTheProgram() {
    using var run = Showcase.Start("--panel", "scene");
    run.Change(state => state.SetGamepad(true));
    run.Advance();
    run.Press(GamepadButton.East);
    Assert.False(run.Game.Panel.IsVisible);
    run.Press(GamepadButton.East);
    Assert.False(run.Game.Panel.IsQuitting);
  }

  [Fact]
  public void TheWheelOverThePanelIsNotForTheCamera() {
    using var run = Showcase.Start("--panel", "scene");
    var height = run.Game.Camera.Height;
    run.Point(_rain);
    run.Change(state => state.AddWheel(2));
    run.Advance();
    run.Advance(40);
    Assert.Equal(height, run.Game.Camera.Height, 3);
    run.Point(_scene);
    run.Change(state => state.AddWheel(2));
    run.Advance();
    run.Advance(40);
    Assert.NotEqual(height, run.Game.Camera.Height, 3);
  }

  private static ImageEffect[] GetOff(TestRun<VillageGame> run)
    => [.. Enum.GetValues<ImageEffect>().Where(effect => !run.Game.Stage.Image.IsOn(effect))];
}
