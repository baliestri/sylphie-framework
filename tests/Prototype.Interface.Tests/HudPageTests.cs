// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using Hecate.Input;
using Hecate.Testing;
using Hecate.UI;

namespace Prototype.Interface.Tests;

public sealed class HudPageTests : IDisposable {
  private readonly TestRun<InterfaceGame> _run = Showcase.Start(Page.Hud);

  private HudState State => _run.Game.Stage.Hud.State;

  public void Dispose()
    => _run.Dispose();

  [Fact]
  public void TheButtonsChangeTheState() {
    _run.Press(Key.Right, Key.Enter);
    Assert.True(State.Health < HudState.MAXIMUM);
    _run.Press(Key.Right, Key.Enter);
    Assert.Equal(HudState.MAXIMUM, State.Health);
    _run.Press(Key.Right, Key.Enter);
    Assert.True(State.Points > 0);
  }

  [Fact]
  public void WarnsWhenTheHealthIsLow() {
    while (State.Health > HudState.LOW) State.Hit();

    // The notices are gone, and only the warning is left.
    _run.Advance(100);
    var low = _run.GetQuads();
    State.Heal();
    Assert.True(State.Health > HudState.LOW);
    _run.Advance(100);
    var high = _run.GetQuads();
    Assert.True(high.Length < low.Length);
    Assert.NotEqual(GetHealth(low).Color, GetHealth(high).Color);
  }

  [Fact]
  public void TheHealthIsASlantedBar() {
    var full = GetHealth(_run.GetQuads()).ClipShape!.Value;
    State.Hit();
    _run.Advance();
    var less = GetHealth(_run.GetQuads()).ClipShape!.Value;
    Assert.NotEqual(0, less.Slant);
    Assert.InRange(less.Area.Width, full.Area.Width * 0.8f, full.Area.Width * 0.9f);
  }

  [Fact]
  public void AnActionIsGrayAndDarkWhileItWaits() {
    // Nothing is left to recover, so it is only gray.
    Assert.Equal((1, 0), GetAction());
    State.Hit();
    State.Hit();
    _run.Advance();
    Assert.Equal((0, 0), GetAction());
    State.Heal();
    _run.Advance();
    Assert.Equal((1, 1), GetAction());

    (int Gray, int Dark) GetAction() {
      var quads = _run.GetQuads();
      return (quads.Count(quad => quad.Saturation <= 0), quads.Count(quad => quad.Sector is not null));
    }
  }

  [Fact]
  public void TheMapCutsWhatPassesItsEdge() {
    var marks = _run.GetQuads().Where(quad => quad.ClipShape is { Area.Width: > 150 and < 250 } shape &&
                                              shape.Radius.TopLeft * 2 >= shape.Area.Width).ToArray();
    Assert.Contains(marks, quad => RectangleF.Intersect(quad.Area, quad.Clip) != quad.Area);
    Assert.Contains(marks, quad => RectangleF.Intersect(quad.Area, quad.Clip) == quad.Area);
  }

  [Fact]
  public void TheNameFollowsTheTarget() {
    var before = GetTarget();
    _run.Advance(10);
    var after = GetTarget();
    Assert.NotEqual(before.Target, after.Target);
    // Everything is drawn on whole pixels.
    Assert.True(Vector2.Distance(before.Name - before.Target, after.Name - after.Target) < 2);
  }

  [Fact]
  public void NothingMovesWhileAnotherPageIsOpen() {
    _run.Press(Key.Up, Key.Enter);
    Assert.NotEqual(Page.Hud, _run.Game.Stage.Page);
    var target = State.Target;
    _run.Advance(10);
    Assert.Equal(target, State.Target);
  }

  /// <summary>Returns the full part of the bar, without its outline.</summary>
  private static UiQuad GetHealth(IEnumerable<UiQuad> quads)
    => Assert.Single(quads, quad => quad is { ClipShape.Slant: not 0, Thickness: 0 });

  /// <summary>Center of the disc, and the middle of what is written right above it.</summary>
  private (Vector2 Target, Vector2 Name) GetTarget() {
    var quads = _run.GetQuads();
    var disc = Assert.Single(quads, quad => quad.Area.Width.Equals(HudField.RADIUS * 2) && quad.Blur <= 0).Area;
    var center = new Vector2(disc.X + disc.Width / 2, disc.Y + disc.Height / 2);
    var name = quads.Where(quad =>
      quad.Area is { Width: < 40, Height: < 40 } && quad.ClipShape is null && quad.Area.Bottom > disc.Top - 50 &&
      quad.Area.Bottom < disc.Top + 20 && MathF.Abs(quad.Area.X - center.X) < 60).Select(quad => quad.Area).ToArray();
    Assert.NotEmpty(name);
    return (center, new Vector2((name.Min(area => area.Left) + name.Max(area => area.Right)) / 2,
      name.Max(area => area.Bottom)));
  }
}
