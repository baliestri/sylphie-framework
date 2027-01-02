// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Globalization;
using Hecate.Hosting;
using Hecate.Input;

namespace Hecate.Tests.Hosting;

public sealed class GameLoopTests {
  private readonly FakeBackend _backend = new();

  [Fact]
  public void LimitsTheTimeOfAFrameButNotWhatIsMeasured() {
    var times = new List<GameTime>();
    using var run = Start(game => game.OnUpdate = times.Add);
    run.Advance();
    _backend.FrameTime = TimeSpan.FromSeconds(3);
    run.Advance(2);
    Assert.Equal([0, 0.01f, 0.1f], times.Select(time => time.Seconds));
    Assert.Equal(3, times[2].Elapsed.TotalSeconds);
    Assert.Equal(3.01, times[2].Total.TotalSeconds, 6);
  }

  [Fact]
  public void RunsTheFixedStepsBetweenTheUpdateAndTheFrame() {
    var calls = new List<string>();
    using var run = Start(game =>
    {
      game.OnUpdate = _ => calls.Add("update");
      game.OnFixedUpdate = seconds => calls.Add($"step {seconds * 1000:0}");
      game.OnDraw = view => calls.Add(string.Create(CultureInfo.InvariantCulture, $"draw {view.Interpolation:0.0}"));
    }, 50);
    _backend.FrameTime = TimeSpan.FromMilliseconds(50);
    run.Advance(2);
    Assert.Equal(["update", "draw 0.0", "update", "step 20", "step 20", "draw 0.5"], calls);
  }

  [Fact]
  public void AComputerThatIsTooSlowDoesNotAccumulateSteps() {
    var steps = 0;
    using var run = Start(game => game.OnFixedUpdate = _ => steps++, 60);
    _backend.FrameTime = TimeSpan.FromSeconds(5);
    run.Advance();
    for (var frame = 0; frame < 20; frame++) {
      var before = steps;
      run.Advance();
      Assert.InRange(steps - before, 1, 7);
    }
  }

  [Theory]
  [InlineData(1)] // Most of the frames have no step.
  [InlineData(90)] // Every frame has several.
  public void APressGivesOneActionWhateverTheSteps(int milliseconds) {
    var (jumps, isAsked, steps) = (0, false, 0);
    using var run = Start(game =>
    {
      game.OnUpdate = _ => isAsked |= game.Context.Input.WasPressed(Key.Space);
      game.OnFixedUpdate = _ =>
      {
        steps++;
        if (isAsked) { jumps++; }

        isAsked = false;
      };
    }, 50);
    _backend.FrameTime = TimeSpan.FromMilliseconds(milliseconds);
    run.Advance();
    _backend.OnPump = input => input.SetKey(Key.Space, true);
    run.Advance(200);
    Assert.Equal(1, jumps);
    Assert.True(steps > 1);
  }

  [Fact]
  public void TheInputCannotBeReadInAFixedStep() {
    using var run = Start(game => game.OnFixedUpdate = _ => Assert.NotNull(game.Context.Input), 50);
    _backend.FrameTime = TimeSpan.FromMilliseconds(50);
    run.Advance();
    Assert.Throws<InvalidOperationException>(() => run.Advance());
    Assert.NotNull(run.Game.Context.Input);
  }

  [Fact]
  public void AMinimizedWindowAdvancesWithoutDrawing() {
    var (updates, draws) = (0, 0);
    using var run = Start(game => (game.OnUpdate, game.OnDraw) = (_ => updates++, _ => draws++));
    _backend.IsMinimized = true;
    var waits = _backend.Waits;
    run.Advance(3);
    Assert.Equal((3, 0, 3), (updates, draws, _backend.Waits - waits));
    _backend.IsMinimized = false;
    run.Advance();
    Assert.Equal((4, 1), (updates, draws));
  }

  [Fact]
  public void EndsBeforeTheUpdateWhenTheWindowIsClosed() {
    var updates = 0;
    using var run = Start(game => game.OnUpdate = _ => updates++);
    _backend.IsClosing = true;
    Assert.False(run.Loop.Advance());
    Assert.Equal(0, updates);
  }

  [Fact]
  public void EndsBeforeTheFrameWhenTheGameAsks() {
    var (steps, draws) = (0, 0);
    using var run = Start(game =>
    {
      game.OnUpdate = _ => game.Context.Exit();
      game.OnFixedUpdate = _ => steps++;
      game.OnDraw = _ => draws++;
    }, 1000);
    Assert.False(run.Loop.Advance());
    Assert.Equal((0, 0), (steps, draws));
  }

  [Fact]
  public void AFrameAllocatesNothing() {
    using var run = Start(_ => { }, 60);
    run.Advance(10);
    var loop = run.Loop;
    Assert.Equal(0, Garbage.Measure(_ => loop.Advance()));
  }

  [Fact]
  public void ReleasesEverythingInTheOppositeOrder() {
    Run(game =>
    {
      game.OnLoad = () => game.Context.PlaySound(_ => { });
      game.OnUpdate = _ => game.Context.Exit();
    });
    Assert.Equal([
      "window", "show", "device", "-setup", "renderer", "sound", "-sound", "-game", "-renderer", "-device", "-window"
    ], _backend.Log);
  }

  [Theory]
  [InlineData("device", "-setup -game -window")]
  [InlineData("renderer", "-setup -game -device -window")]
  public void AFailureToStartReleasesWhatExists(string failing, string released) {
    _backend.Failing = failing;
    Assert.Equal(failing, Assert.Throws<InvalidOperationException>(() => Run(_ => { })).Message);
    Assert.Equal(released, GetReleased());
  }

  [Fact]
  public void AFailureToCreateTheGameReleasesTheWindow() {
    Assert.Throws<FormatException>(()
      => new GameLoop(_backend, new GameOptions("Test"), _ => throw new FormatException()).Run());
    Assert.Equal("-window", GetReleased());
  }

  [Theory]
  [InlineData("load")]
  [InlineData("update")]
  [InlineData("step")]
  [InlineData("draw")]
  public void AFailureOfTheGameReleasesEverythingAndIsNotReplaced(string part) {
    _backend.Failing = "-renderer"; // What fails later matters less.
    var error = Assert.Throws<FormatException>(() => Run(game =>
    {
      game.OnLoad = () => Fail("load");
      game.OnUpdate = _ => Fail("update");
      game.OnFixedUpdate = _ => Fail("step");
      game.OnDraw = _ => Fail("draw");
      game.OnClose = () => throw new InvalidOperationException("close");
    }, 200));
    Assert.Equal(part, error.Message);
    Assert.Equal("-setup -game -renderer -device -window", GetReleased());

    void Fail(string name) {
      if (string.Equals(name, part, StringComparison.Ordinal)) { throw new FormatException(name); }
    }
  }

  [Fact]
  public void AFailureToCloseIsSeenAfterEverythingIsReleased() {
    var error = Assert.Throws<FormatException>(() => Run(game =>
    {
      game.OnUpdate = _ => game.Context.Exit();
      game.OnClose = () => throw new FormatException();
    }));
    Assert.NotNull(error);
    Assert.Equal("-setup -game -renderer -device -window", GetReleased());
  }

  [Fact]
  public void AFailureOfTheSoundEndsTheGameWithItsError() {
    var failure = new FormatException("mixer");
    var error = Assert.Throws<InvalidOperationException>(() => Run(game =>
    {
      game.OnLoad = () => game.Context.PlaySound(_ => { });
      game.OnDraw = _ => _backend.Failure = failure;
    }));
    Assert.Same(failure, error.InnerException);
    Assert.Equal("-setup -sound -game -renderer -device -window", GetReleased());
  }

  [Fact]
  public void TheSoundStartsAtOnceAfterTheLoading() {
    using var run = Start(_ => { });
    Assert.DoesNotContain("sound", _backend.Log, StringComparer.Ordinal);
    run.Game.Context.PlaySound(_ => { });
    Assert.Contains("sound", _backend.Log, StringComparer.Ordinal);
    Assert.Throws<InvalidOperationException>(() => run.Game.Context.PlaySound(_ => { }));
  }

  [Fact]
  public void TheContextReachesTheWindowAndTheGraphicsCard() {
    using var run = Start(_ => { });
    var context = run.Game.Context;
    context.SetTextInput(true);
    context.Rumble(1, 1, 1);
    context.SetVerticalSync(false);
    Assert.Equal(["text True", "rumble", "sync False"], _backend.Log[^3..]);
    Assert.Equal("label", context.GetLabel(Key.Space, GamepadFamily.Generic));
    Assert.Equal(_backend.Size, context.Size);
    Assert.Equal(default, context.Statistics);
  }

  private string GetReleased()
    => string.Join(' ', _backend.Log.Where(line => line.StartsWith('-')));

  private TestRun Start(Action<FakeGame> prepare, int? steps = null)
    => new(_backend, prepare, new GameOptions("Test") { FixedStepsPerSecond = steps });

  private void Run(Action<FakeGame> prepare, int? steps = null)
    => new GameLoop(_backend, new GameOptions("Test") { FixedStepsPerSecond = steps }, context =>
    {
      var game = new FakeGame(_backend, context);
      prepare(game);
      return game;
    }).Run();
}
