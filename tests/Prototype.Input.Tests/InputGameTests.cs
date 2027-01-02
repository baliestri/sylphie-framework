// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Diagnostics.CodeAnalysis;
using Hecate.Graphics;
using Hecate.Input;

namespace Prototype.Input.Tests;

/// <summary>Plays the whole program, from its loading screen to its end.</summary>
public sealed class InputGameTests : ShowcaseTest {
  [Fact]
  public void KeepsABindingFromOneRunToTheNext() {
    using (var run = Open(GetFile())) {
      run.Advance();
      Assert.NotEqual(0, run.Frame.Overlay.Length);
      run.Press(Key.F1, Key.Enter, Key.K); // The list starts at the action that runs.
      Assert.True(run.Game.Stage.IsListOpen);
      run.Press(Key.Escape, Key.Escape);
      Assert.False(run.IsRunning);
    }

    using var next = Open(GetFile());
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
    using var run = Open(GetFile());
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
    using var run = Open(GetFile(file));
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
}
