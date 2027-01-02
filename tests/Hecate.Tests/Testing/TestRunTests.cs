// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using Hecate.Assets;
using Hecate.Hosting;
using Hecate.Input;
using Hecate.Testing;

namespace Hecate.Tests.Testing;

public sealed class TestRunTests {
  private readonly static GameOptions _options = new("Test") { Width = 200, Height = 100 };

  [Fact]
  public void EveryFrameAdvancesTheTimeThatTheTestChose() {
    using var run = Start(new TestOptions { FrameTime = TimeSpan.FromMilliseconds(20) });
    Assert.Equal((0, TimeSpan.Zero), (run.FrameCount, run.Elapsed));
    run.Advance();
    Assert.Equal(new GameTime(0.02f, TimeSpan.FromMilliseconds(20), TimeSpan.FromMilliseconds(20)), run.Game.Time);
    run.Advance(4);
    Assert.Equal((5, TimeSpan.FromMilliseconds(100)), (run.FrameCount, run.Elapsed));
    Assert.Equal((5, 5, run.Elapsed), (run.Game.Updates, run.Game.Draws, run.Game.Time.Total));
  }

  [Fact]
  public void ALongFrameIsLimitedAsInTheRealHost() {
    using var run = Start(new TestOptions { FrameTime = TimeSpan.FromMilliseconds(500) });
    run.Advance();
    Assert.Equal((0.1f, TimeSpan.FromMilliseconds(500)), (run.Game.Time.Seconds, run.Game.Time.Elapsed));
  }

  [Theory]
  [InlineData(0)]
  [InlineData(-1)]
  public void TheTimesMustBePositive(int seconds) {
    Assert.Throws<ArgumentOutOfRangeException>(() => new TestOptions { FrameTime = TimeSpan.FromSeconds(seconds) });
    Assert.Throws<ArgumentOutOfRangeException>(() => new TestOptions { WorkLimit = TimeSpan.FromSeconds(seconds) });
  }

  [Fact]
  public void AMinimizedWindowKeepsTheTimeAndTheLastFrame() {
    using var run = Start();
    Assert.Throws<InvalidOperationException>(() => run.Frame);
    run.Advance();
    var frame = run.Frame;
    run.IsMinimized = true;
    Assert.True(run.IsMinimized);
    run.Advance(100);
    Assert.Equal((101, 1, 101), (run.Game.Updates, run.Game.Draws, run.FrameCount));
    Assert.Equal(new TestOptions().FrameTime * 101, run.Game.Time.Total);
    Assert.Same(frame, run.Frame);
  }

  [Fact]
  [SuppressMessage("ReSharper", "AccessToDisposedClosure",
    Justification = "The condition is only used during the call, before the game is disposed.")]
  public void WaitsInTheTimeOfTheGame() {
    using var run = Start(new TestOptions { FrameTime = TimeSpan.FromMilliseconds(100) });
    run.RunUntil(() => run.IsRunning, TimeSpan.Zero);
    Assert.Equal(0, run.FrameCount);
    run.RunUntil(() => run.Game.Updates == 5, TimeSpan.FromMilliseconds(500)); // Exactly at the limit.
    Assert.Equal(5, run.FrameCount);
  }

  [Fact]
  [SuppressMessage("ReSharper", "AccessToDisposedClosure",
    Justification = "The condition is only used during the call, before the game is disposed.")]
  public void AWaitThatDoesNotEndSaysWhatItWaitedFor() {
    using var run = Start(new TestOptions { FrameTime = TimeSpan.FromMilliseconds(100) });
    run.Advance(3);
    var error = Assert.Throws<TimeoutException>(()
      => run.RunUntil(() => run.Game.Updates < 0, TimeSpan.FromMilliseconds(250)));
    Assert.Equal("This did not happen after 0.3 s of the game, in 3 frames: () => run.Game.Updates < 0", error.Message);
    Assert.True(run.IsRunning);
  }

  [Fact]
  [SuppressMessage("ReSharper", "AccessToDisposedClosure",
    Justification = "The condition is only used during the call, before the game is disposed.")]
  public void AWaitEndsWithTheGame() {
    using var run = Start(onUpdate: (game, _) =>
    {
      if (game.Updates == 2) { game.Context.Exit(); }
    });
    var error = Assert.Throws<InvalidOperationException>(()
      => run.RunUntil(() => run.Game.Updates > 2, TimeSpan.FromSeconds(1)));
    Assert.Contains("ended before this happened, after 0.033 s of the game, in 2 frames", error.Message,
      StringComparison.Ordinal);
    run.RunUntil(() => run.Game.Updates == 2, TimeSpan.FromSeconds(1)); // What is already true needs no game.
  }

  [Fact]
  public void APressHasAFrameForEachChange() {
    List<string> seen = [];
    using var run = Start(onUpdate: (game, _) =>
    {
      var input = game.Context.Input;
      seen.Add($"{input.WasPressed(Key.R)} {input.WasReleased(Key.R)} {input.Modifiers} {input.WasPressed(Key.A)}");
    });
    run.Press(Key.R.With(Modifiers.Control), Key.A);
    Assert.Equal([
      "True False Control False", "False True None False", "False False None True",
      "False False None False"
    ], seen);
  }

  [Fact]
  public void TheControllerConnectsAndItsTriggersFollowTheirAxes() {
    List<(bool, bool, float)> seen = [];
    using var run = Start(onUpdate: (game, _) =>
    {
      var input = game.Context.Input;
      seen.Add((input.IsGamepadConnected, input.IsDown(GamepadButton.South), input.RightTrigger));
    });
    run.Press(GamepadButton.South, GamepadButton.RightTrigger);
    Assert.Equal([(true, true, 0), (true, false, 0), (true, false, 1), (true, false, 0)], seen);
  }

  [Fact]
  public void EndingInTheMiddleOfAPressIsNotAnError() {
    var run = StartAndExitWith(Key.Escape);
    run.Press(Key.Escape, Key.Enter);
    Assert.Equal((false, 1, 1), (run.IsRunning, run.FrameCount, run.Game.Closes));
    Assert.Throws<InvalidOperationException>(() => run.Press(Key.Enter));
    Assert.Throws<InvalidOperationException>(() => run.Advance());
    Assert.Throws<InvalidOperationException>(() => run.Click(Vector2.One));
    Assert.Throws<InvalidOperationException>(() => run.Change(_ => { }));
    run.Close();
    run.Dispose();
    Assert.Equal(1, run.Game.Closes);
  }

  [Theory]
  [InlineData(1)]
  [InlineData(2)]
  [InlineData(3)]
  public void EndingInTheMiddleOfAClickOrOfManyFramesIsNotAnError(int frame) {
    using var clicked = Start(onUpdate: End);
    clicked.Click(Vector2.One);
    using var advanced = Start(onUpdate: End);
    advanced.Advance(10);
    Assert.Equal((false, frame), (clicked.IsRunning, clicked.FrameCount));
    Assert.Equal((false, frame), (advanced.IsRunning, advanced.FrameCount));

    void End(ScriptedGame game, GameTime _) {
      if (game.Updates == frame) { game.Context.Exit(); }
    }
  }

  [Fact]
  public void ThePointerFollowsTheSizeOfTheWindow() {
    List<(Vector2, bool, bool)> seen = [];
    using var run = Start(onUpdate: (game, _) =>
    {
      var input = game.Context.Input;
      seen.Add((input.Pointer, input.IsDown(PointerButton.Left), input.IsDragging(PointerButton.Left)));
    });
    Assert.Equal(new Vector2(200, 100), run.Size);
    run.Size = new Vector2(400, 200);
    run.Click(new Vector2(100, 100));
    run.Point(new Vector2(100, 100), true);
    run.Point(new Vector2(200, 100), true);
    var (first, second) = (new Vector2(0.25f, 0.5f), new Vector2(0.5f, 0.5f));
    Assert.Equal([
      (first, false, false), (first, true, false), (first, false, false), (first, true, false), (second, true, true)
    ], seen);
    Assert.Equal(new Vector2(400, 200), run.Game.Context.Size);
    Assert.Throws<ArgumentOutOfRangeException>(() => run.Size = new Vector2(0, 1));
  }

  [Fact]
  public void TextNeedsAGameThatAsksForIt() {
    var text = "";
    using var run = Start(onUpdate: (game, _) => text += game.Context.Input.Text);
    Assert.Throws<InvalidOperationException>(() => run.Type("no"));
    run.Game.Context.SetTextInput(true);
    run.Type("a");
    run.Type("b");
    Assert.Equal("ab", text);
  }

  [Fact]
  public void SeveralChangesAreSeenInTheSameFrame() {
    var seen = (0f, false);
    using var run = Start(onUpdate: (game, _)
      => seen = (game.Context.Input.Wheel, game.Context.Input.IsDown(Key.LeftShift)));
    run.Change(input => input.AddWheel(2));
    run.Change(input => input.SetKey(Key.LeftShift, true));
    Assert.Equal(0, run.FrameCount);
    run.Advance();
    Assert.Equal((2, true), seen);
  }

  [Fact]
  public void AnErrorOfTheGameGoesThroughAfterItCloses() {
    var run = Start(onUpdate: (_, _) => throw new FormatException("update"),
      onClose: () => throw new FormatException("close"));
    Assert.Equal("update", Assert.Throws<FormatException>(() => run.Advance()).Message);
    Assert.Equal((false, 1), (run.IsRunning, run.Game.Closes));
    run.Dispose();
  }

  [Fact]
  public void AnErrorWhileClosingIsSeenOnce() {
    var run = Start(onClose: () => throw new FormatException("close"));
    Assert.Throws<FormatException>(run.Close);
    run.Close();
    run.Dispose();
    Assert.Equal(1, run.Game.Closes);
  }

  [Fact]
  public void AGameCanEndWhileItLoads() {
    using var run = TestHost.Start(_options,
      context => new ScriptedGame(context) { OnLoad = context.Exit });
    Assert.Equal((false, 0, 1), (run.IsRunning, run.Game.Updates, run.Game.Closes));
  }

  [Fact]
  public void TheSoundHasTheSamplesOfEachFrameAndLosesNone() {
    var next = 0;
    using var run = Start(new TestOptions { FrameTime = TimeSpan.FromSeconds(1) / 144 });
    Assert.True(run.Audio.IsEmpty);
    run.Game.Context.PlaySound(block =>
    {
      Assert.InRange(block.Length, 2, 960);
      foreach (ref var sample in block) sample = next++;
    });
    List<float> heard = [];
    for (var frame = 0; frame < 144 * 5; frame++) {
      run.Advance();
      Assert.InRange(run.Audio.Length, 666, 668);
      heard.AddRange(run.Audio);
    }

    Assert.Equal((int)(run.Elapsed.TotalSeconds * SoundData.SAMPLE_RATE) * 2, heard.Count);
    Assert.Equal(Enumerable.Range(0, heard.Count).Select(number => (float)number), heard);
  }

  [Fact]
  public void AnErrorOfTheSoundEndsTheGame() {
    using var run = Start();
    run.Game.Context.PlaySound(_ => throw new FormatException("sound"));
    Assert.IsType<FormatException>(Assert.Throws<InvalidOperationException>(() => run.Advance()).InnerException);
    Assert.False(run.IsRunning);
  }

  [Fact]
  public void ACaptureNeedsAGraphicsCard() {
    using var run = Start();
    run.Advance();
    Assert.Throws<NotSupportedException>(() => run.Game.Context.Capture(run.Frame, 1, 1, "file"));
  }

  [Fact]
  public async Task GamesThatRunAtTheSameTimeDoNotSeeEachOther() {
    var runs = await Task.WhenAll(Enumerable.Range(1, 8).Select(number => Task.Run(() =>
    {
      var steps = 0;
      using var run = Start(onUpdate: (game, _) => steps += game.Context.Input.IsDown(Key.Space) ? number : 0);
      run.Change(input => input.SetKey(Key.Space, true));
      run.Advance(1000);
      return (steps, run.Elapsed);
    }, TestContext.Current.CancellationToken)));
    Assert.Equal(Enumerable.Range(1, 8).Select(number => (number * 1000, new TestOptions().FrameTime * 1000)), runs);
  }

  private static TestRun<ScriptedGame> StartAndExitWith(Key key)
    => Start(onUpdate: (game, _) =>
    {
      if (game.Context.Input.WasPressed(key)) { game.Context.Exit(); }
    });

  [SuppressMessage("ReSharper", "AccessToModifiedClosure",
    Justification = "The game only updates after it is created.")]
  private static TestRun<ScriptedGame> Start(TestOptions? settings = null,
    Action<ScriptedGame, GameTime>? onUpdate = null, Action? onClose = null) {
    ScriptedGame? game = null;
    return TestHost.Start(_options,
      context => game = new ScriptedGame(context)
        { OnUpdate = time => onUpdate?.Invoke(game!, time), OnClose = onClose },
      settings);
  }
}
