// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Hecate.Audio;
using Hecate.Input;
using Hecate.Testing;

namespace Prototype.Audio.Tests;

public sealed class AudioStageTests : IDisposable {
  private readonly TestRun<AudioGame> _run = Showcase.Start();

  public void Dispose()
    => _run.Dispose();

  [Fact]
  public void EscapeQuits() {
    Assert.False(_run.Game.Stage.IsQuitting);
    _run.Press(Key.Escape);
    Assert.True(_run.Game.Stage.IsQuitting);
  }

  [Fact]
  public void TheFirstButtonPlaysTheFirstSound() {
    _run.Press(Key.Enter);
    Assert.Equal(1, _run.Game.Board.Playing);
  }

  [Fact]
  public void TheButtonsBelowPlayManyAndStop() {
    _run.Press(Key.Down, Key.Enter);
    Listen();
    // The click of the button is louder, so it has one of the places.
    Assert.Equal(AudioMixer.MAXIMUM_VOICES - 1, _run.Game.Board.Playing);
    _run.Press(Key.Right, Key.Enter);
    Listen();
    Assert.Equal(0, _run.Game.Board.Playing);
  }

  [Fact]
  public void TheButtonsOfTheDiscTurnItOnAndOff() {
    _run.Press(Key.Down, Key.Down, Key.Enter);
    Assert.True(_run.Game.Board.IsHumming);
    _run.Press(Key.Right, Key.Enter);
    Assert.True(_run.Game.Board.IsPlaced);
    _run.Press(Key.Enter, Key.Left, Key.Enter);
    Assert.False(_run.Game.Board.IsHumming);
    Assert.False(_run.Game.Board.IsPlaced);
  }

  [Fact]
  public void TheButtonsOfTheMusicChangeItAndStopIt() {
    _run.Press(Key.Down, Key.Down, Key.Down, Key.Enter);
    Assert.Equal(Tune.Calm, _run.Game.Board.Tune);
    _run.Press(Key.Right, Key.Enter);
    Assert.Equal(Tune.Lively, _run.Game.Board.Tune);
    _run.Press(Key.Right, Key.Enter);
    Assert.Null(_run.Game.Board.Tune);
  }

  [Fact]
  public void ShowsTheMusicThatPlays() {
    var before = _run.Frame.Overlay.ToArray();
    _run.Game.Board.PlayMusic(Tune.Lively);
    _run.Advance();
    Assert.NotEqual(before, _run.Frame.Overlay.ToArray());
  }

  [Fact]
  public void TheSoundsFollowTheFloor() {
    var before = _run.Game.Board.Mixer.Listener.Right;
    _run.Press(Key.D, Key.E);
    _run.Advance(10);

    Assert.NotEqual(Vector3.Zero, _run.Game.Stage.Floor.Disc);
    Assert.Equal(_run.Game.Stage.Floor.Disc, _run.Game.Board.Disc);
    Assert.Equal(0, Vector3.Dot(before, _run.Game.Board.Mixer.Listener.Right), 4);
  }

  [Fact]
  public void ThePointerCarriesTheDisc() {
    var (center, meter) = AudioStage.FindFloor(_run.Size);
    _run.Point(center + new Vector2(2, -3) * meter, true);
    AssertDisc(new Vector2(2, 3));
    // Outside the floor, it goes to the edge.
    _run.Point(center + new Vector2(50, 0) * meter, true);
    AssertDisc(new Vector2(Floor.LIMIT, 0));
    _run.Point(center);
    _run.Point(center + new Vector2(1, 1) * meter);
    AssertDisc(new Vector2(Floor.LIMIT, 0));
  }

  [Fact]
  public void APressOnThePanelLeavesTheDiscAlone() {
    var before = _run.Game.Stage.Floor.Disc;
    _run.Point(new Vector2(200, 540), true);
    _run.Point(AudioStage.FindFloor(_run.Size).Center, true);
    Assert.Equal(before, _run.Game.Stage.Floor.Disc);
  }

  [Theory]
  [InlineData(1920, 1080)]
  [InlineData(1440, 1080)]
  [InlineData(3440, 1440)]
  public void TheFloorFitsBesideThePanel(float width, float height) {
    var (center, meter) = AudioStage.FindFloor(new Vector2(width, height));
    var edge = Floor.LIMIT * meter;
    Assert.InRange(center.X - edge, AudioStage.PANEL_WIDTH * height / 1080, width);
    Assert.InRange(center.X + edge, 0, width);
    Assert.InRange(center.Y - edge, 0, height);
    Assert.InRange(center.Y + edge, 0, height);
  }

  [Fact]
  public void TheVolumesChangeInSteps() {
    _run.Press(Key.Down, Key.Down, Key.Down, Key.Down, Key.Left, Key.Left);
    Assert.Equal((0.9f, 1, 1, 1), GetVolumes());
    _run.Press(Key.Down, Key.Left, Key.Left, Key.Left, Key.Right);
    Assert.Equal((0.9f, 0.9f, 1, 1), GetVolumes());
    _run.Press(Key.Down, Key.Left, Key.Down, Key.Left, Key.Left, Key.Left);
    Assert.Equal((0.9f, 0.9f, 0.95f, 0.85f), GetVolumes());
  }

  [Fact]
  public void TheVolumesStayBetweenZeroAndOne() {
    _run.Press([Key.Down, Key.Down, Key.Down, Key.Down, .. Enumerable.Repeat(Key.Left, 22)]);
    Assert.Equal(0, _run.Game.Board.Mixer.Volume);
    _run.Press([.. Enumerable.Repeat(Key.Right, 22)]);
    Assert.Equal(1, _run.Game.Board.Mixer.Volume);
  }

  [Fact]
  public void TheEndOfAChangeMakesASound() {
    _run.Press(Key.Down, Key.Down, Key.Down, Key.Down);
    Listen();
    Assert.True(IsSilent());
    // Nothing changes at the limit.
    _run.Press(Key.Right);
    Assert.True(IsSilent());
    _run.Press(Key.Left);
    Assert.False(IsSilent());
  }

  [Fact]
  public void ShowsTheVolumes() {
    var before = _run.Frame.Overlay.ToArray();
    Assert.NotEmpty(before);
    _run.Game.Board.Mixer.Volume = 0.5f;
    _run.Advance();
    Assert.NotEqual(before, _run.Frame.Overlay.ToArray());
  }

  /// <summary>Lets the sounds go on for 0.6 s, and returns them.</summary>
  private float[] Listen() {
    List<float> samples = [];
    for (var frame = 0; frame < 12; frame++) {
      _run.Advance();
      samples.AddRange(_run.Audio);
    }

    return [.. samples];
  }

  private bool IsSilent()
    => Listen().All(sample => sample == 0);

  private void AssertDisc(Vector2 expected) {
    var floor = _run.Game.Stage.Floor;
    Assert.True(Vector2.Distance(expected, floor.GetPlace(floor.Disc)) < 0.01f);
  }

  private (float Mixer, float Music, float Effects, float Interface) GetVolumes()
    => (_run.Game.Board.Mixer.Volume, _run.Game.Board.Mixer.Music.Volume, _run.Game.Board.Effects.Volume,
      _run.Game.Board.Interface.Volume);
}
