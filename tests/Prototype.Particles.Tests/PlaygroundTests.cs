// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Input;

namespace Prototype.Particles.Tests;

public sealed class PlaygroundTests {
  [Fact]
  public void TheNumbersChooseThePresets() {
    using var run = Showcase.Start();
    for (var index = 0; index < Playground.Presets.Count; index++) {
      run.Press(Key.Digit1 + index);
      Assert.Equal(Playground.Presets[index], run.Game.Playground.Preset.Value);
      Assert.Equal(Playground.Presets[index], run.Game.Playground.Stage.Preset);
      Assert.Equal(ParticleStage.GetDefaultLight(Playground.Presets[index]), run.Game.Playground.Light.Value);
    }
  }

  [Fact]
  public void TheOtherShortcutsWorkWithThePanelAndWithout() {
    foreach (var panel in new[] { "on", "off" }) {
      using var run = Showcase.Start("--panel", panel);
      run.Press(Key.L);
      Assert.Equal(SceneLight.Day, run.Game.Playground.Light.Value); // After the night comes the first one.
      run.Press(Key.L);
      Assert.Equal(SceneLight.Overcast, run.Game.Playground.Light.Value);
      run.Press(Key.T);
      Assert.True(run.Game.Playground.IsStopped.Value && run.Game.Playground.Stage.IsStopped);
      run.Press(Key.T);
      Assert.False(run.Game.Playground.IsStopped.Value || run.Game.Playground.Stage.IsStopped);
      run.Press(Key.Space);
      Assert.True(run.Game.Playground.IsPaused.Value);
      var yaw = run.Game.Playground.Camera.Yaw;
      run.Press(Key.E);
      Assert.NotEqual(yaw, run.Game.Playground.Camera.Yaw);
    }
  }

  [Fact]
  public void TheControllerHasShortcutsToo() {
    using var run = Showcase.Start("--panel", "off");
    run.Change(state => state.SetGamepad(true));
    run.Advance();
    run.Press(GamepadButton.West);
    Assert.True(run.Game.Playground.IsStopped.Value);
    run.Press(GamepadButton.North);
    Assert.True(run.Game.Playground.IsPaused.Value);
    var yaw = run.Game.Playground.Camera.Yaw;
    run.Press(GamepadButton.LeftShoulder);
    Assert.NotEqual(yaw, run.Game.Playground.Camera.Yaw);
  }

  [Fact]
  public void ResetOnlyStartsTheEmittersAgain() {
    using var run = Showcase.Start("--preset", "rain");
    var playground = run.Game.Playground;
    playground.ChangeRate(0.5f);
    playground.Speed.Value = 0.3f;
    playground.Light.Value = SceneLight.Night;
    playground.Toggle();
    var stage = playground.Stage;
    playground.Restart();
    Assert.Same(stage, playground.Stage);
    Assert.Equal(0, stage.AliveCount);
    Assert.Equal((ParticlePreset.Rain, 0.5f, 0.3f, SceneLight.Night, false),
      (playground.Preset.Value, playground.Rate.Value, playground.Speed.Value, playground.Light.Value,
        playground.IsStopped.Value));
    playground.Update(0.1f);
    Assert.True(stage.AliveCount > 0);
  }

  [Fact]
  public void AnotherPresetKeepsTheRateAndTheSpeed() {
    using var run = Showcase.Start();
    var playground = run.Game.Playground;
    playground.ChangeRate(2);
    playground.Speed.Value = 0.5f;
    playground.Show(ParticlePreset.Rain);
    Assert.Equal((2, 0.5f), (playground.Rate.Value, playground.Speed.Value));
    Assert.Equal(Effects.Rain.Rate * 2, playground.Stage.Emitters[0].Effect.Rate);
  }

  [Fact]
  public void TheSpeedChangesHowMuchTimePasses() {
    using var first = Showcase.Start("--preset", "rain");
    using var second = Showcase.Start("--preset", "rain");
    var (slow, normal) = (first.Game.Playground, second.Game.Playground);
    slow.Speed.Value = 0.5f;
    for (var step = 0; step < 8; step++) {
      slow.Update(0.05f);
      normal.Update(0.025f);
    }

    Assert.Equal(normal.Stage.AliveCount, slow.Stage.AliveCount);
    slow.Speed.Value = 0;
    var alive = slow.Stage.Emitters[0].Particles.ToArray();
    slow.Update(1);
    Assert.Equal(alive, slow.Stage.Emitters[0].Particles.ToArray());
  }

  [Fact]
  public void TheCameraMovesWhileTheTimeIsStopped() {
    using var run = Showcase.Start();
    run.Press(Key.Space, Key.E);
    var alive = run.Game.Playground.Stage.AliveCount;
    run.Advance(10);

    Assert.Equal(alive, run.Game.Playground.Stage.AliveCount);
    Assert.Equal(run.Game.Playground.Camera.Direction, run.Game.Playground.Stage.Viewer);
  }
}
