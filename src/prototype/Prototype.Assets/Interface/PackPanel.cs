// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Hecate.Input;
using Hecate.UI;
using Prototype.Assets.Scenes;
using FontAtlas = Hecate.UI.Atlas;

namespace Prototype.Assets.Interface;

/// <summary>Panel with the scenes, and with what each one took from the pack.</summary>
internal sealed class PackPanel {
  private const float WIDTH = 470; // In pixels of a window that is 1080 pixels tall.

  private readonly PlayerInput _player;
  private readonly Action<string> _request;
  private readonly ScreenStack _screens;
  private readonly PanelState _state;

  /// <summary>Creates the panel.</summary>
  /// <param name="atlas">Font and symbols of the showcase.</param>
  /// <param name="player">Input of the player.</param>
  /// <param name="state">What to show.</param>
  /// <param name="getLabel">Names the keys and the buttons.</param>
  /// <param name="request">Asks for a scene, by its name.</param>
  public PackPanel(FontAtlas atlas, PlayerInput player, PanelState state,
    Func<ButtonBinding, GamepadFamily, string> getLabel, Action<string> request) {
    (_player, _state, _request) = (player, state, request);
    _screens = new ScreenStack(atlas) { Prompts = ShowcaseTheme.CreatePrompts(getLabel) };
    _screens.Focus(_screens.Open(new Screen(ComposePanel) { OnBack = () => IsQuitting = true }));
  }

  /// <summary>Whether the pointer is over the panel.</summary>
  public bool IsPointerOver => _screens.IsPointerOver;

  /// <summary>Whether the player asked to close the program.</summary>
  public bool IsQuitting { get; private set; }

  /// <summary>Advances a frame. Call after the updates of the atlas and of the player.</summary>
  /// <param name="size">Size of the window, in pixels.</param>
  /// <param name="seconds">Time since the previous frame.</param>
  public void Update(Vector2 size, float seconds) {
    for (var index = 0; index < SceneDetails.All.Length; index++)
      if (_player.WasPressed(ShowcaseActions.Scenes[index])) { _request(SceneDetails.All[index].Name); }

    if (_player.WasPressed(ShowcaseActions.Quit)) { IsQuitting = true; }

    _screens.Update(_player, size, seconds);
  }

  /// <summary>Draws the last frame.</summary>
  public void Draw(Canvas canvas)
    => _screens.Draw(canvas);

  private Element ComposePanel()
    => Compose.Stack(Compose.Column(12,
        Compose.Text("Scenes from a pack").Style(ShowcaseTheme.Title),
        Compose.Text(_state.Source).Style(ShowcaseTheme.Caption),
        Compose.Grid(SceneDetails.All.Length, 8, SceneDetails.All.Select(ComposeScene)),
        Compose.When(() => _state.Scene.Value is null && _state.Error.Value.Length == 0, ComposeProgress),
        Compose.When(() => _state.Error.Value.Length > 0,
          () => Compose.Text(Bind.OneWay(_state.Error)).Style(ShowcaseTheme.Error)),
        Compose.When(() => _state.Scene.Value is not null, ComposeReport),
        Compose.Row(14, Compose.InputHint("Turn", ShowcaseActions.TurnLeft),
          Compose.InputHint("Turn", ShowcaseActions.TurnRight), Compose.Spacer(),
          Compose.InputHint("Zoom", ShowcaseActions.Zoom))).Width(WIDTH).Style(ShowcaseTheme.Panel)
      .Align(Alignment.TopLeft)).Style(ShowcaseTheme.Margin);

  private Element ComposeScene(SceneDetails scene, int index) {
    var button = Compose.Button(scene.Title, () => _request(scene.Name)).Style(ShowcaseTheme.Button)
      .Selected(Bind.OneWay(() => string.Equals(_state.Wanted.Value, scene.Name, StringComparison.Ordinal)));
    return index == 0 ? button.InitialFocus() : button;
  }

  private Element ComposeProgress()
    => Compose.Progress(Bind.OneWay(_state.Progress), ShowcaseTheme.Progress);

  private Element ComposeReport()
    => Compose.Column(6, ComposeValue("Read from the disk", scene => Texts.GetSize(scene.ReadBytes)),
      ComposeValue("Read and decompress", scene => Texts.GetTime(scene.Times.Read)),
      ComposeValue("Send to the GPU", scene => Texts.GetTime(scene.Times.Upload)),
      ComposeValue("Until it was ready", scene => Texts.GetTime(scene.Times.Total)),
      Compose.ForEach(() => _state.Scene.Value?.Textures ?? [], texture => texture, ComposeTexture));

  private static Element ComposeTexture(TextureReport texture)
    => Compose.Column(1,
      Compose.Row(8, Compose.Text(texture.Name), Compose.Spacer(), Compose.Text(Texts.GetFormat(texture.Format))),
      Compose.Text(Texts.Describe(texture)).Style(ShowcaseTheme.Detail));

  private Element ComposeValue(string name, Func<LoadedScene, string> read)
    => Compose.Row(8, Compose.Text(name).Style(ShowcaseTheme.Caption), Compose.Spacer(),
      Compose.Text(Bind.OneWay(() => _state.Scene.Value is { } scene ? read(scene) : "")));
}
