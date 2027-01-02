// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Hecate.Input;
using Hecate.Testing;

namespace Prototype.Input.Tests;

/// <summary>The focus starts at the first action that can change, which is <see cref="PieceActions.Run" />.</summary>
public sealed class BindingsListTests : ShowcaseTest {
  private readonly BindingsFile _file;
  private readonly TestRun<InputGame> _run;

  public BindingsListTests()
    => _run = Start(_file = GetFile());

  private ActionBindings Bindings => _run.Game.Player.Bindings;

  [Fact]
  public void ThePieceStopsWhileTheListIsOpen() {
    _run.Press(Key.F1);
    Assert.True(_run.Game.Stage.IsListOpen);
    _run.Change(state => state.SetKey(Key.D, true));
    _run.Advance(4);
    Assert.Equal(Vector2.Zero, _run.Game.Stage.Piece.Position);
  }

  [Fact]
  public void EscapeClosesTheListAndOnlyThenQuits() {
    _run.Press(Key.F1);
    _run.Press(Key.Escape);
    Assert.False(_run.Game.Stage.IsListOpen);
    Assert.False(_run.Game.Stage.IsQuitting);
    _run.Press(Key.Escape);
    Assert.True(_run.Game.Stage.IsQuitting);
  }

  [Fact]
  public void TheNextKeyReplacesTheOneOfTheAction() {
    Choose(Key.K);
    Assert.Equal([Key.K, GamepadButton.RightTrigger], Bindings.Get(PieceActions.Run).ToHashSet());
    Assert.Equal(1, _file.Saves);
    _run.Press(Key.Escape);
    _run.Change(state =>
    {
      state.SetKey(Key.K, true);
      state.SetKey(Key.D, true);
    });
    _run.Advance(2);
    Assert.Equal(Piece.SPEED * Piece.RUN * 0.1f, _run.Game.Stage.Piece.Position.X, 2);
  }

  [Fact]
  public void AButtonOfTheControllerKeepsTheKey() {
    _run.Change(state => state.SetGamepad(true));
    _run.Advance();
    Choose(GamepadButton.LeftShoulder);
    Assert.Equal([Key.LeftShift, GamepadButton.LeftShoulder], Bindings.Get(PieceActions.Run).ToHashSet());
  }

  [Fact]
  public void EscapeCancelsTheChoiceButNotTheList() {
    Choose(Key.Escape);
    Assert.Equal(PieceActions.Run.Defaults, Bindings.Get(PieceActions.Run));
    Assert.True(_run.Game.Stage.IsListOpen);
    Assert.Equal(0, _file.Saves);
  }

  [Fact]
  public void AsksBeforeTakingTheKeyOfAnotherAction() {
    Choose(Key.Space);
    Assert.Equal(PieceActions.Run.Defaults, Bindings.Get(PieceActions.Run));
    _run.Press(Key.Enter);
    Assert.Contains(Key.Space, Bindings.Get(PieceActions.Run));
    Assert.Equal([GamepadButton.South], Bindings.Get(PieceActions.Jump));
    Assert.Equal(1, _file.Saves);
  }

  [Fact]
  public void LeavesBothActionsAloneWhenTheAnswerIsNo() {
    Choose(Key.Space);
    _run.Press(Key.Right);
    _run.Press(Key.Enter);
    Assert.Equal(PieceActions.Run.Defaults, Bindings.Get(PieceActions.Run));
    Assert.Equal(PieceActions.Jump.Defaults, Bindings.Get(PieceActions.Jump));
    Assert.True(_run.Game.Stage.IsListOpen);
  }

  [Fact]
  public void RefusesAKeyOfADirection() {
    Choose(Key.W);
    _run.Press(Key.Enter);
    Assert.Equal(PieceActions.Run.Defaults, Bindings.Get(PieceActions.Run));
    Assert.Equal(0, _file.Saves);
    Choose(Key.K, false);
    Assert.Contains(Key.K, Bindings.Get(PieceActions.Run));
  }

  [Fact]
  public void ResetsOneAction() {
    Choose(Key.K);
    _run.Press(Key.Right);
    _run.Press(Key.Enter);
    Assert.Equal(PieceActions.Run.Defaults.ToHashSet(), Bindings.Get(PieceActions.Run).ToHashSet());
    Assert.Equal(2, _file.Saves);
  }

  [Fact]
  public void AsksBeforeAResetThatTakesAKeyBack() {
    Choose(Key.K);
    Bindings.Bind(PieceActions.Jump, Key.LeftShift);
    _run.Press(Key.Right);
    _run.Press(Key.Enter);
    Assert.Contains(Key.K, Bindings.Get(PieceActions.Run));
    _run.Press(Key.Enter);
    Assert.Contains(Key.LeftShift, Bindings.Get(PieceActions.Run));
    Assert.DoesNotContain(Key.LeftShift, Bindings.Get(PieceActions.Jump));
  }

  [Fact]
  public void ResetsEveryAction() {
    Choose(Key.K);
    Bindings.Bind(PieceActions.Paint, Key.P);
    // Below the four rows, the focus goes to the button that is the nearest to their center.
    for (var row = 0; row < 4; row++) _run.Press(Key.Down);

    _run.Press(Key.Enter);
    foreach (var action in new[] { PieceActions.Run, PieceActions.Paint })
      Assert.Equal(action.Defaults, Bindings.Get(action));
  }

  [Fact]
  public void TheSymbolsGoThroughEveryFamilyAndBackWithoutSaving() {
    _run.Press(Key.F1);
    for (var row = 0; row < 4; row++) _run.Press(Key.Down);

    for (var step = 0; step < 3; step++) _run.Press(Key.Right);

    var seen = new List<GamepadFamily?>();
    for (var step = 0; step < 5; step++) {
      _run.Press(Key.Enter);
      seen.Add(_run.Game.Player.PreferredGamepadFamily);
    }

    Assert.Equal([GamepadFamily.Generic, GamepadFamily.Xbox, GamepadFamily.PlayStation, GamepadFamily.Nintendo, null],
      seen);
    Assert.Equal(0, _file.Saves);
  }

  private void Choose(ButtonBinding button, bool opensList = true) {
    if (opensList) { _run.Press(Key.F1); }

    _run.Press(Key.Enter);
    _run.Press(button);
  }
}
