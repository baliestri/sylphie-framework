// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Input;
using Hecate.Testing;

namespace Prototype.Interface.Tests;

public sealed class SettingsPageTests : IDisposable {
  private readonly TestRun<InterfaceGame> _run = Showcase.Start(Page.Settings);

  private SettingsPage Settings => _run.Game.Stage.Settings;

  public void Dispose()
    => _run.Dispose();

  [Fact]
  public void EveryOptionWorksWithAController() {
    _run.Change(state => state.SetGamepad(true));
    _run.Press(GamepadButton.DpadRight, GamepadButton.DpadUp, GamepadButton.DpadUp, GamepadButton.DpadUp,
      GamepadButton.DpadUp, GamepadButton.DpadLeft);
    Assert.Equal(0.7f, Settings.Master);
    _run.Press(GamepadButton.DpadDown, GamepadButton.DpadRight);
    Assert.Equal(0.5f, Settings.Music);
    _run.Press(GamepadButton.DpadDown, GamepadButton.South);
    Assert.True(Settings.IsFullscreen);
    _run.Press(GamepadButton.DpadDown, GamepadButton.DpadLeft);
    Assert.Equal(10, Settings.Distance);
    Assert.Equal(4, Settings.Saves);
  }

  [Fact]
  public void WhatDoesNotChangeIsNotSaved() {
    _run.Press(Key.Right, Key.Up, Key.Up, Key.Up, Key.Up, Key.Down, Key.Down, Key.Down, Key.Down);
    Assert.Equal(0, Settings.Saves);
  }
}
