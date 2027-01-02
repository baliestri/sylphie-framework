// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Input;
using Hecate.Testing;
using Hecate.UI;

namespace Prototype.Interface.Tests;

public sealed class SurfacesPageTests : IDisposable {
  private readonly TestRun<InterfaceGame> _run = Showcase.Start(Page.Surfaces);

  private SurfacesPage Surfaces => _run.Game.Stage.Surfaces;

  public void Dispose()
    => _run.Dispose();

  [Fact]
  public void EveryKindOfSurfaceAppears() {
    var quads = _run.GetQuads();
    Assert.Contains(quads, quad => quad.Radius is { TopLeft: > 0, TopRight: 0 });
    Assert.All([FillDirection.Up, FillDirection.Down, FillDirection.Left],
      direction => Assert.Contains(quads, quad => quad.Direction == direction && quad.Color != quad.EndColor));
    Assert.Contains(quads, quad => quad is { Color.W: > 0, EndColor.W: 0 });
    Assert.Contains(quads, quad => quad is { IsOutside: true, Blur: > 0 });
    Assert.Contains(quads, quad => quad is { IsOutside: true, Blur: 0, Offset.X: > 0 });
    Assert.Contains(quads, quad => quad is { IsOutside: false, Blur: > 0 });
    Assert.Contains(quads, quad => quad.ClipShape is { Radius: { TopLeft: > 40, TopRight: < 20 } });
    Assert.Contains(quads, quad => quad.Sector is not null);
    Assert.Contains(quads, quad => quad.Slant > 0);
    Assert.Contains(quads, quad => quad.Saturation <= 0);
  }

  [Fact]
  public void ChoosesACard() {
    _run.Press(Key.Right, Key.Right, Key.Enter);
    Assert.Equal(1, Surfaces.Choice);
  }

  [Fact]
  public void LockedCardsCannotBeChosen() {
    _run.Press(Key.Right, Key.Right, Key.Right, Key.Right, Key.Enter);
    Assert.True(Surfaces.IsLocked);
    _run.Press(Key.Left, Key.Enter);
    Assert.Equal(0, Surfaces.Choice);
  }
}
