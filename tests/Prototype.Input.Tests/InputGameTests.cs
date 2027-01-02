// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Diagnostics.CodeAnalysis;
using Hecate.Graphics;
using Hecate.Hosting;
using Hecate.Input;
using Hecate.Testing;
using Prototype.Loading;

namespace Prototype.Input.Tests;

/// <summary>Plays the whole program, from its loading screen to its end.</summary>
public sealed class InputGameTests : IDisposable {
  private readonly string _directory = Directory.CreateTempSubdirectory("hecate-input-").FullName;

  public void Dispose()
    => Directory.Delete(_directory, true);

  [Fact]
  public void KeepsABindingFromOneRunToTheNext() {
    using (var run = Start("input.json")) {
      run.Advance();
      Assert.NotEqual(0, run.Frame.Overlay.Length);
      run.Press(Key.F1, Key.Enter, Key.K); // The list starts at the action that runs.
      Assert.True(run.Game.Stage.IsListOpen);
      run.Press(Key.Escape, Key.Escape);
      Assert.False(run.IsRunning);
    }

    using var next = Start("input.json");
    next.Change(input =>
    {
      input.SetKey(Key.K, true);
      input.SetKey(Key.D, true);
    });
    next.Advance(30);
    Assert.Equal(Piece.SPEED * Piece.RUN * next.Elapsed.TotalSeconds, next.Game.Stage.Piece.Position.X, 0.01);
  }

  [Fact]
  [SuppressMessage("ReSharper", "AccessToDisposedClosure",
    Justification = "The condition is only used during the call, before the game is disposed.")]
  public void ThePieceJumpsAndLands() {
    using var run = Start("input.json");
    run.Press(Key.Space);
    Assert.True(run.Game.Stage.Piece.Height > 0);
    run.RunUntil(() => run.Game.Stage.Piece.HasLanded, TimeSpan.FromSeconds(1));
    Assert.Equal(0, run.Game.Stage.Piece.Height);
  }

  [Fact]
  public async Task TheSameStepsGiveTheSameFramesEvenAtTheSameTime() {
    const int RUNS = 8;
    var results = await Task.WhenAll(Enumerable.Range(0, RUNS)
      .Select(number => Task.Run(() => Play($"{number}.json"), TestContext.Current.CancellationToken)));
    Assert.All(results, frames => Assert.Equal(results[0], frames));
  }

  /// <summary>Returns the rectangles of every frame of a game that goes through the screens.</summary>
  private List<OverlayQuad[]> Play(string file) {
    List<OverlayQuad[]> frames = [];
    using var run = Start(file);
    run.Change(input => input.SetKey(Key.D, true));
    Record(20);
    run.Press(Key.Space);
    Record(10);
    run.Press(Key.F2);
    Record(30);
    run.Press(Key.Escape, GamepadButton.Start);
    run.Click(run.Size / 2);
    Record(30);
    return frames;

    void Record(int count) {
      for (; count > 0; count--) {
        run.Advance();
        frames.Add(run.Frame.Overlay.ToArray());
      }
    }
  }

  private TestRun<InputGame> Start(string file)
    => TestHost.Start(new GameOptions("Input") { Width = 1600, Height = 900, LoadingScreen = new LogoScreen() },
      context => new InputGame(context, InputOptions.Parse([]), new BindingsFile(Path.Combine(_directory, file))));
}
