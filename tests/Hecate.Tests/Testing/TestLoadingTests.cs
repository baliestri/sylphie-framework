// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Diagnostics.CodeAnalysis;
using Hecate.Hosting;
using Hecate.Testing;
using Hecate.Tests.Hosting;

namespace Hecate.Tests.Testing;

public sealed class TestLoadingTests {
  private readonly static TestOptions _impatient = new() { WorkLimit = TimeSpan.FromMilliseconds(50) };

  [Fact]
  public void TheLoadingDoesNotDependOnHowLongTheWorkTakes() {
    var (fast, slow) = (new FakeScreen(), new FakeScreen());
    using var first = Load(fast, TimeSpan.Zero);
    using var second = Load(slow, TimeSpan.FromMilliseconds(80));
    Assert.Equal(1, fast.Shown[^1], 3);
    Assert.Equal(fast.Shown, slow.Shown);
    Assert.Equal(fast.Opacities, slow.Opacities);
    first.Advance();
    second.Advance();
    Assert.Equal(TimeSpan.FromSeconds(1) / 60, first.Game.Time.Total);
    Assert.Equal(first.Game.Time, second.Game.Time);

    // What is left of the screen covers the first frames, as in the window.
    Assert.Equal((1, 1), (first.Frame.Overlay.Length, second.Frame.Overlay.Length));
    first.Advance(60);
    Assert.Equal(0, first.Frame.Overlay.Length);

    static TestRun<ScriptedGame> Load(FakeScreen screen, TimeSpan time) {
      return TestHost.Start(new GameOptions("Test") { LoadingScreen = screen }, context =>
      {
        context.Loading.Steps = 2;
        var work = context.Loading.Begin(() =>
        {
          Thread.Sleep(time);
          return 1;
        });
        if (time == TimeSpan.Zero) { ((IAsyncResult)work).AsyncWaitHandle.WaitOne(); } // Complete before the wait.

        return new ScriptedGame(context) {
          OnLoad = () =>
          {
            Assert.Equal(1, context.Loading.Wait(work));
            context.Loading.Step();
          }
        };
      });
    }
  }

  [Fact]
  public async Task AWorkThatIgnoresTheEndNeverHoldsTheTest() {
    var work = new StubbornWork();
    ScriptedGame? game = null;
    var test = Task.Run(() => Assert.Throws<TimeoutException>(() => TestHost.Start(new GameOptions("Test"), context =>
    {
      var task = context.Loading.Begin(work.Run);
      return game = new ScriptedGame(context) { OnLoad = () => context.Loading.Wait(task) };
    }, _impatient)), TestContext.Current.CancellationToken);
    try {
      var error = await test.WaitAsync(TimeSpan.FromSeconds(20), TestContext.Current.CancellationToken);
      Assert.Equal("A work of the loading did not end in 0.05 s of the computer.", error.Message);
      Assert.Equal(0, game!.Closes); // The work still uses what the game would release.
    }
    finally { work.Release(); }
  }

  [Fact]
  [SuppressMessage("ReSharper", "AccessToDisposedClosure",
    Justification = "The test only disposes the game after it ends in the other thread.")]
  public async Task AWorkThatNobodyWaitedForFailsTheEnd() {
    var work = new StubbornWork();
    var run = TestHost.Start(new GameOptions("Test"), context =>
    {
      _ = context.Loading.Begin(work.Run);
      _ = context.Loading.Begin(() => 1);
      return new ScriptedGame(context);
    }, _impatient);
    await work.Started.WaitAsync(TimeSpan.FromSeconds(20), TestContext.Current.CancellationToken);
    run.Advance();
    var test = Task.Run(() => Assert.Throws<TimeoutException>(run.Close), TestContext.Current.CancellationToken);
    try {
      await test.WaitAsync(TimeSpan.FromSeconds(20), TestContext.Current.CancellationToken);
      Assert.Equal((false, 0), (run.IsRunning, run.Game.Closes));
      run.Dispose();
    }
    finally { work.Release(); }
  }

  [Fact]
  public void AWorkThatFailsGivesItsError() {
    ScriptedGame? game = null;
    Assert.Throws<FormatException>(() => TestHost.Start(new GameOptions("Test"), context =>
    {
      var work = context.Loading.Begin<int>(() => throw new FormatException());
      return game = new ScriptedGame(context) { OnLoad = () => context.Loading.Wait(work) };
    }));
    Assert.Equal(1, game!.Closes);
  }

  [Fact]
  public void AGameThatFailsToCancelStillCloses() {
    var run = TestHost.Start(new GameOptions("Test"), context =>
    {
      context.Loading.Cancellation.Register(() => throw new FormatException());
      return new ScriptedGame(context);
    });
    Assert.IsType<FormatException>(Assert.Throws<AggregateException>(run.Close).InnerException);
    Assert.Equal(1, run.Game.Closes);
  }

  /// <summary>A work that forgets to look at the token, as the one of a careless game.</summary>
  private sealed class StubbornWork {
    private readonly TaskCompletionSource _release = new();
    private readonly TaskCompletionSource _started = new();

    /// <summary>Complete when the work runs. Before that, closing the game would only take it out of the queue.</summary>
    public Task Started => _started.Task;

    public int Run() {
      _started.SetResult();
      ((IAsyncResult)_release.Task).AsyncWaitHandle.WaitOne(TimeSpan.FromMinutes(1));
      return 1;
    }

    public void Release()
      => _release.SetResult();
  }
}
