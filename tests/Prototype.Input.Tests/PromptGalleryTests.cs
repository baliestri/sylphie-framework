// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Graphics;
using Hecate.Input;
using Hecate.Testing;

namespace Prototype.Input.Tests;

public sealed class PromptGalleryTests : ShowcaseTest {
  private readonly TestRun<InputGame> _run;

  public PromptGalleryTests()
    => _run = Start();

  private static IEnumerable<InputAction> Actions
    => GalleryActions.Groups.SelectMany(group => group.Rows)
      .SelectMany(row => row);

  [Fact]
  public void EveryButtonOfEveryDeviceIsThere() {
    ButtonBinding[] all = [
      .. Enum.GetValues<Key>().Select(key => (ButtonBinding)key),
      .. Enum.GetValues<PointerButton>().Select(button => (ButtonBinding)button),
      .. Enum.GetValues<GamepadButton>().Select(button => (ButtonBinding)button)
    ];
    Assert.Empty(all.Except(Actions.OfType<ButtonAction>().SelectMany(action => action.Defaults)));
  }

  [Fact]
  public void TheSticksTheirAxesAndTheWheelAreThere() {
    Assert.Equal(Enum.GetValues<GamepadStick>(),
      Actions.OfType<StickAction>().SelectMany(action => action.Defaults).Select(binding => binding.Source)
        .OfType<GamepadStick>().Distinct().Order());
    var axes = Actions.OfType<AxisAction>().SelectMany(action => action.Defaults).ToArray();
    Assert.Equal([GamepadAxis.LeftX, GamepadAxis.LeftY, GamepadAxis.RightX, GamepadAxis.RightY],
      axes.Select(binding => binding.Axis).OfType<GamepadAxis>().Order());
    Assert.Contains(AxisBinding.Wheel, axes);
  }

  [Fact]
  public void EachGroupOnlyHasItsDevice()
    => Assert.All(GalleryActions.Groups,
      group => Assert.All(group.Rows.SelectMany(row => row).OfType<ButtonAction>(),
        action => Assert.All(action.Defaults, binding => Assert.Equal(group.Device, binding.Device))));

  [Theory]
  [InlineData(false)]
  [InlineData(true)]
  public void OpensAndClosesWithoutQuitting(bool usesGamepad) {
    _run.Change(state => state.SetGamepad(true));
    _run.Advance();
    _run.Press(usesGamepad ? GamepadButton.RightStick : Key.F2);
    Assert.True(_run.Game.Stage.IsGalleryOpen);
    _run.Press(Key.F1);
    Assert.False(_run.Game.Stage.IsListOpen);
    _run.Press(Key.Escape);
    Assert.False(_run.Game.Stage.IsGalleryOpen);
    Assert.False(_run.Game.Stage.IsQuitting);
  }

  [Fact]
  public void TheSecondButtonGoesThroughThePages() {
    _run.Press(Key.F2);
    _run.Press(Key.Right);
    var drawings = new List<OverlayQuad[]>();
    foreach (var page in Enum.GetValues<GalleryPage>().Append(GalleryPage.Catalog)) {
      Assert.Equal(page, _run.Game.Stage.GalleryPage);
      drawings.Add(_run.Frame.Overlay.ToArray());
      _run.Press(Key.Enter);
    }

    Assert.Equal(drawings[0], drawings[^1]);
    Assert.All(drawings.Zip(drawings.Skip(1)), pair => Assert.NotEqual(pair.First, pair.Second));
  }

  [Theory]
  [InlineData(PromptLook.Default)]
  [InlineData(PromptLook.Custom)]
  public void WhatHasNoShapeIsAsTallAsTheOthers(PromptLook look) {
    var prompts = ShowcaseTheme.CreatePrompts((_, _) => "", look);
    Assert.Equal(prompts.Key.Padding.Top, prompts.Button.Padding.Top);
    Assert.All(Enum.GetValues<GamepadButton>(),
      button => Assert.Equal(prompts.Key.Padding.Top,
        (prompts.GetButtonStyle(button) ?? prompts.Button).Padding.Top));
  }

  [Fact]
  public void EveryExampleAndSampleHasBothDevices() {
    InputAction[] examples = [
      ExampleActions.Open, ExampleActions.Talk, ExampleActions.Map, ExampleActions.Run, ExampleActions.Move,
      ExampleActions.Jump, ExampleActions.Crouch, ExampleActions.Aim, ExampleActions.Throw, ExampleActions.Zoom,
      ExampleActions.Previous, ExampleActions.Next, ExampleActions.Confirm, ExampleActions.Back, ExampleActions.Save
    ];
    _run.Change(state => state.SetGamepad(true));
    _run.Advance();
    foreach (var button in new ButtonBinding[] { Key.J, GamepadButton.LeftPaddle2 }) {
      _run.Press(button);
      Assert.All(examples, action => Assert.True(IsBound(action), $"{action} on {_run.Game.Player.Device}"));
    }

    bool IsBound(InputAction action) {
      return action switch {
        ButtonAction press => _run.Game.Player.GetBinding(press) is not null,
        AxisAction axis => _run.Game.Player.GetBinding(axis) is not null,
        StickAction stick => _run.Game.Player.GetBinding(stick) is not null,
        var _ => false
      };
    }
  }

  [Fact]
  public void TheFocusStartsAtTheChoiceOfTheSymbols() {
    _run.Press(Key.F2);
    var before = _run.Frame.Overlay.ToArray();
    _run.Press(Key.Enter);
    _run.Press(Key.Enter);
    Assert.Equal(GamepadFamily.Xbox, _run.Game.Player.PreferredGamepadFamily);
    Assert.NotEqual(before, _run.Frame.Overlay.ToArray());
  }
}
