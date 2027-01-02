// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Hecate.Input;
using Hecate.Testing;

namespace Prototype.Input.Tests;

public sealed class PieceTests : ShowcaseTest {
  private readonly TestRun<InputGame> _run;

  public PieceTests()
    => _run = Start();

  private Piece Piece => _run.Game.Stage.Piece;

  [Fact]
  public void WalksWithTheKeysInAnyDirection() {
    _run.Change(state => state.SetKey(Key.D, true));
    _run.Advance(4);
    Assert.Equal(Piece.SPEED * 0.2f, Piece.Position.X, 2);
    Assert.Equal(0, Piece.Position.Y);
    _run.Change(state =>
    {
      state.SetKey(Key.D, false);
      state.SetKey(Key.W, true);
    });
    _run.Advance(4);
    Assert.Equal(Piece.SPEED * 0.2f, Piece.Position.Y, 2);
  }

  [Fact]
  public void WalksSlowlyWithTheStickHalfwayAndRunsWithTheTrigger() {
    _run.Change(state =>
    {
      state.SetGamepad(true);
      state.SetAxis(GamepadAxis.LeftX, 0.6f);
    });
    _run.Advance(4);
    Assert.InRange(Piece.Position.X, Piece.SPEED * 0.05f, Piece.SPEED * 0.15f);
    var walked = Piece.Position.X;
    _run.Change(state => state.SetAxis(GamepadAxis.RightTrigger, 1));
    _run.Advance(4);
    Assert.Equal(walked * Piece.RUN, Piece.Position.X - walked, 2);
  }

  [Fact]
  public void StaysInsideTheField() {
    _run.Change(state =>
    {
      state.SetKey(Key.D, true);
      state.SetKey(Key.W, true);
    });
    _run.Advance(200);
    Assert.Equal(Piece.Field / 2 - new Vector2(Piece.Radius), Piece.Position);
  }

  [Fact]
  public void JumpsOnceAndTellsWhenItLands() {
    _run.Change(state => state.SetKey(Key.Space, true));
    _run.Advance();
    Assert.True(Piece.Height > 0);
    Assert.False(Piece.HasLanded);
    var landings = 0;
    for (var frame = 0; frame < 40; frame++) {
      _run.Advance();
      if (Piece.HasLanded) { landings++; }
    }

    Assert.Equal(0, Piece.Height);
    Assert.Equal(1, landings);
  }

  [Fact]
  public void DoesNotJumpInTheAir() {
    _run.Press(Key.Space);
    _run.Press(Key.Space);
    _run.Advance(12);
    Assert.Equal(0, Piece.Height);
  }

  [Fact]
  public void AStepOfTheWheelAndTheKeysChangeTheSizeWithinLimits() {
    var radius = Piece.Radius;
    _run.Change(state => state.AddWheel(1));
    _run.Advance();
    Assert.Equal(radius + Piece.GROWTH, Piece.Radius);
    _run.Change(state => state.SetKey(Key.PageDown, true));
    _run.Advance(200);
    Assert.Equal(Piece.MINIMUM_RADIUS, Piece.Radius);
    _run.Change(state =>
    {
      state.SetKey(Key.PageDown, false);
      state.AddWheel(100);
    });
    _run.Advance();
    Assert.Equal(Piece.MAXIMUM_RADIUS, Piece.Radius);
  }

  [Fact]
  public void OnlyTheCombinationTakesItToTheCenter() {
    _run.Change(state => state.SetKey(Key.D, true));
    _run.Advance(4);
    _run.Change(state => state.SetKey(Key.D, false));
    _run.Advance();
    _run.Press(Key.R);
    Assert.NotEqual(Vector2.Zero, Piece.Position);
    _run.Change(state => state.SetKey(Key.LeftControl, true));
    _run.Advance();
    _run.Press(Key.R);
    Assert.Equal(Vector2.Zero, Piece.Position);
  }

  [Fact]
  public void EachPressChangesTheColorUntilTheFirstOneComesBack() {
    var first = Piece.Color;
    var seen = new HashSet<uint> { first };
    for (var press = 1; press < Piece.COLORS; press++) {
      _run.Press(Key.C);
      Assert.True(seen.Add(Piece.Color));
    }

    _run.Press(Key.C);
    Assert.Equal(first, Piece.Color);
  }
}
