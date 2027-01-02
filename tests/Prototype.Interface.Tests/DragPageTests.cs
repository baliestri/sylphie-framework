// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using Hecate.Input;
using Hecate.Testing;

namespace Prototype.Interface.Tests;

public sealed class DragPageTests : IDisposable {
  private readonly TestRun<InterfaceGame> _run = Showcase.Start(Page.Drag);

  private Shelves Shelves => _run.Game.Stage.Drag.Shelves;

  public void Dispose()
    => _run.Dispose();

  [Fact]
  public void TheMouseSwapsTwoPieces() {
    var (first, last) = (Shelves[0], Shelves[5]);
    var pictures = GetPictures();
    Drag(GetCenter(pictures[0]), GetCenter(pictures[5]));
    Assert.Equal((last, first), (Shelves[0], Shelves[5]));
  }

  [Fact]
  public void APieceDroppedOutsideGoesBack() {
    var before = GetPictures();
    var start = GetCenter(before[0]);
    var (first, second) = (Shelves[0], Shelves[1]);
    Drag(start, start with { Y = 1000 }, () =>
    {
      // The place is empty while the piece is with the player.
      Assert.NotEqual(before, GetPictures());
      Assert.Equal(before.Length, GetPictures().Length);
    });
    _run.Point(Vector2.Zero);
    Assert.Equal((first, second), (Shelves[0], Shelves[1]));
    Assert.Equal(before, GetPictures());
  }

  [Fact]
  public void AClickSendsThePieceToTheOtherShelf() {
    var center = GetCenter(GetPictures()[0]);
    _run.Click(center);
    Assert.Null(Shelves[0]);
    Assert.Equal(Shape.Circle, Shelves[6]);
  }

  [Fact]
  public void TheControllerCarriesAPiece() {
    _run.Change(state => state.SetGamepad(true));
    _run.Advance();
    _run.Press(GamepadButton.DpadRight, GamepadButton.DpadUp, GamepadButton.West, GamepadButton.DpadRight,
      GamepadButton.West);
    Assert.Equal((Shape.Square, Shape.Circle), (Shelves[0], Shelves[1]));
    _run.Press(GamepadButton.West, GamepadButton.DpadRight, GamepadButton.East);
    Assert.Equal((Shape.Square, Shape.Circle), (Shelves[0], Shelves[1]));
    Assert.False(_run.Game.Stage.IsQuitting);
  }

  private void Drag(Vector2 from, Vector2 to, Action? during = null) {
    _run.Point(from);
    _run.Point(from, true);
    _run.Point((from + to) / 2, true);
    _run.Point(to, true);
    during?.Invoke();
    _run.Point(to);
  }

  /// <summary>Places of the pictures, which are the only large white squares.</summary>
  private RectangleF[] GetPictures()
    => [
      .. _run.GetQuads().Where(quad => quad.Color == Vector4.One && quad.Area is { Width: > 60, Height: > 60 })
        .Select(quad => quad.Area)
    ];

  private static Vector2 GetCenter(RectangleF area)
    => new(area.X + area.Width / 2, area.Y + area.Height / 2);
}
