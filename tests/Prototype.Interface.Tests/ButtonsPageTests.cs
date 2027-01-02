// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Input;
using Hecate.Testing;

namespace Prototype.Interface.Tests;

public sealed class ButtonsPageTests : IDisposable {
  private readonly TestRun<InterfaceGame> _run = Showcase.Start(Page.Buttons);

  private ButtonsPage Buttons => _run.Game.Stage.Buttons;

  public void Dispose()
    => _run.Dispose();

  [Fact]
  public void CountsThePresses() {
    _run.Press(Key.Right, Key.Up, Key.Enter, Key.Enter);
    Assert.Equal(2, Buttons.Count);
  }

  [Fact]
  public void ALockedButtonDoesNotCount() {
    _run.Press(Key.Right, Key.Up, Key.Enter, Key.Right, Key.Enter);
    Assert.True(Buttons.IsLocked);
    // The focus does not stop at the locked button, so this goes to the menu, where it changes nothing.
    _run.Press(Key.Left, Key.Enter);
    Assert.Equal(1, Buttons.Count);
  }

  [Fact]
  public void StartingAgainNeedsAnAnswer() {
    _run.Press(Key.Right, Key.Up, Key.Enter, Key.Right, Key.Right, Key.Enter);
    Assert.Equal(1, Buttons.Count);
    _run.Press(Key.Enter);
    Assert.Equal(1, Buttons.Count);
    _run.Press(Key.Enter, Key.Right, Key.Enter);
    Assert.Equal(0, Buttons.Count);
  }

  [Fact]
  public void ChoosesAShape() {
    var before = Buttons.Choice;
    _run.Press(Key.Right, Key.Right, Key.Enter);
    Assert.NotEqual(before, Buttons.Choice);
  }

  [Fact]
  public void ExplainsTheShapeWhereThePlayerStays() {
    _run.Press(Key.Right);
    var before = _run.GetQuads();
    _run.Advance(10);
    Assert.True(_run.GetQuads().Length > before.Length);
  }
}
