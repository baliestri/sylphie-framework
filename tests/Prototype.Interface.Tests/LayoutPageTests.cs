// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Input;
using Hecate.Testing;

namespace Prototype.Interface.Tests;

public sealed class LayoutPageTests : IDisposable {
  private readonly TestRun<InterfaceGame> _run = Showcase.Start(Page.Layout);

  private IReadOnlyList<ShapeItem> Items => _run.Game.Stage.Layout.List.Items;

  public void Dispose()
    => _run.Dispose();

  [Fact]
  public void AddsAndShuffles() {
    var before = Items.ToArray();
    _run.Press(Key.Right, Key.Up, Key.Enter);
    Assert.NotEqual(before, Items);
    Assert.Equal(before.Length, Items.Count);
    _run.Press(Key.Left, Key.Enter);
    Assert.Equal(before.Length + 1, Items.Count);
  }

  [Fact]
  public void RaisesTheRowThatIsPressed() {
    var second = Items[1];
    _run.Press(Key.Right, Key.Down, Key.Enter);
    Assert.Equal(second, Items[0]);
  }

  [Theory]
  [InlineData(Key.Delete, null)]
  [InlineData(null, GamepadButton.North)]
  public void RemovesTheRowWithTheFocus(Key? key, GamepadButton? button) {
    var (first, count) = (Items[0], Items.Count);
    _run.Press(Key.Right);
    if (key is { } pressed) { _run.Press(pressed); }

    if (button is { } gamepad) { _run.Press(gamepad); }

    Assert.Equal(count - 1, Items.Count);
    Assert.DoesNotContain(first, Items);
  }

  [Fact]
  public void TheListStaysInsideThePage() {
    const float MARGIN = 24;
    Assert.All(_run.GetQuads(),
      quad => Assert.InRange(MathF.Min(quad.Area.Bottom, quad.Clip.Bottom), 0, 1080 - MARGIN));
  }

  [Fact]
  public void TheListFollowsTheFocusToItsEnd() {
    _run.Press(Key.Right);
    var last = Items[^1];
    for (var row = 1; row < Items.Count; row++) _run.Press(Key.Down);

    _run.Press(Key.Delete);
    Assert.DoesNotContain(last, Items);
  }
}
