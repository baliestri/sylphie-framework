// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Input;
using Hecate.Testing;

namespace Prototype.Interface.Tests;

public sealed class ValuesPageTests : IDisposable {
  /// <summary>From the menu to the first control.</summary>
  private readonly static Key[] _toTheSlider = [Key.Right, Key.Up, Key.Up, Key.Up];

  private readonly TestRun<InterfaceGame> _run = Showcase.Start(Page.Values);

  private ValuesPage Values => _run.Game.Stage.Values;

  public void Dispose()
    => _run.Dispose();

  [Fact]
  public void TheDirectionsChangeTheSliderAndTheStepper() {
    _run.Press([.. _toTheSlider, Key.Left]);
    Assert.Equal(0.6f, Values.Amount);
    _run.Press(Key.Down, Key.Right);
    Assert.Equal(14, Values.Number);
    Assert.Equal(2, Values.Changes);
  }

  [Fact]
  public void HoldingADirectionIsASingleChange() {
    _run.Press([.. _toTheSlider]);
    _run.Change(state => state.SetKey(Key.Left, true));
    _run.Advance(40);
    _run.Change(state => state.SetKey(Key.Left, false));
    _run.Advance();
    Assert.Equal(0, Values.Amount);
    Assert.Equal(1, Values.Changes);
  }

  [Fact]
  public void TheButtonBesideTheSliderCanBeReached() {
    _run.Press(Key.Right, Key.Up, Key.Right, Key.Enter);
    Assert.True(Values.IsMuted);
    Assert.Equal(0.4f, Values.Volume);
  }

  [Fact]
  public void ConfirmingLetsTheDirectionsChangeTheSliderBesideTheButton() {
    _run.Press(Key.Right, Key.Up, Key.Enter, Key.Right, Key.Right, Key.Enter);
    Assert.Equal(0.5f, Values.Volume);
    Assert.Equal(1, Values.Changes);
    _run.Press(Key.Right, Key.Enter);
    Assert.True(Values.IsMuted);
  }

  [Fact]
  public void TheToggleTurnsOffTheOthers() {
    _run.Press(Key.Right, Key.Enter);
    Assert.False(Values.IsEnabled);
    var before = (Values.Amount, Values.Number, Values.Volume);
    _run.Press(Key.Up, Key.Up, Key.Up, Key.Left, Key.Right);
    Assert.Equal(before, (Values.Amount, Values.Number, Values.Volume));
  }

  [Fact]
  public void TheBarsFollowTheSlider() {
    var before = _run.GetQuads();
    _run.Press([.. _toTheSlider, Key.Right]);
    Assert.NotEqual(before, _run.GetQuads());
  }
}
