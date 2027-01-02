// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Globalization;
using System.Numerics;
using Hecate.Core;
using Hecate.Input;
using Hecate.UI;

namespace Prototype.Input;

/// <summary>What the window shows: the devices, the piece, and what triggers each action.</summary>
public sealed class InputStage {
  private const float PANEL_WIDTH = 440;
  private const float NAME_WIDTH = 150;
  private const float GAUGE = 180;
  private readonly PromptGallery _gallery;
  private readonly BindingsList _list;
  private readonly Signal<string> _notice = new("");
  private readonly PlayerInput _player;
  private readonly PressedButtons _pressed;
  private readonly ScreenStack _screens;
  private Vector2 _size;

  /// <summary>Opens the panels.</summary>
  /// <param name="atlas">Font of the showcase.</param>
  /// <param name="player">Input of the player.</param>
  /// <param name="getLabel">Names a key or a button, such as <c>GameContext.GetLabel</c>.</param>
  /// <param name="save">Keeps the bindings after each change, and returns what went wrong, or null.</param>
  /// <param name="look">Look of the keys and buttons.</param>
  public InputStage(Atlas atlas, PlayerInput player, Func<ButtonBinding, GamepadFamily, string> getLabel,
    Func<string?> save, PromptLook look = PromptLook.Default) {
    (_player, _pressed, _screens) = (player, new PressedButtons(player, getLabel),
      new ScreenStack(atlas) { Prompts = ShowcaseTheme.CreatePrompts(getLabel, look) });
    _gallery = new PromptGallery(_screens, player);
    _list = new BindingsList(_screens, player, () => Notify(save()));
    _screens.Open(new Screen(ComposePanels));
  }

  /// <summary>Whether things move little by little.</summary>
  public bool IsAnimated { init => _screens.IsAnimated = value; }

  /// <summary>What the player controls.</summary>
  public Piece Piece { get; } = new();

  /// <summary>Whether the player is changing the bindings.</summary>
  public bool IsListOpen => _list.IsOpen;

  /// <summary>Whether the player is looking at every symbol.</summary>
  public bool IsGalleryOpen => _gallery.IsOpen;

  /// <summary>What the screen of symbols shows.</summary>
  public GalleryPage GalleryPage {
    get => _gallery.Page;
    init => _gallery.Page = value;
  }

  /// <summary>Whether the player asked to close the program.</summary>
  public bool IsQuitting { get; private set; }

  /// <summary>Shows a message at the bottom of the window, or takes it away when it is null.</summary>
  public void Notify(string? message)
    => _notice.Value = message ?? "";

  /// <summary>Advances a frame. Call after the update of the player.</summary>
  /// <param name="size">Size of the window, in pixels.</param>
  /// <param name="seconds">Time since the previous frame.</param>
  public void Update(Vector2 size, float seconds) {
    _size = size;
    IsQuitting |= _player.WasPressed(GeneralActions.Quit);
    // One at a time, because the general map is still active under a screen.
    if (!_screens.HasFocus) {
      if (_player.WasPressed(GeneralActions.ShowBindings)) { _list.Open(); }
      else if (_player.WasPressed(GeneralActions.ShowSymbols)) { _gallery.Open(); }
    }

    Piece.Update(_player, seconds);
    _screens.Update(_player, size, seconds);
    _list.Update();
    // The keys of a screen must not move the piece behind it. The stack turns its own map on and off.
    if (_screens.HasFocus) { _player.Deactivate(PieceActions.Map); }
    else { _player.Activate(PieceActions.Map); }
  }

  /// <summary>Draws the last frame.</summary>
  public void Draw(Canvas canvas) {
    ArgumentNullException.ThrowIfNull(canvas);
    DrawField(canvas);
    DrawGauges(canvas);
    _screens.Draw(canvas);
  }

  private Element ComposePanels()
    => Compose.Stack(
        Compose.Column(12, Compose.Text("Devices").Style(ShowcaseTheme.Title),
            ComposeRow("In use", () => _player.Device == InputDevice.Gamepad ? "Controller" : "Keyboard and mouse"),
            ComposeRow("Controller",
              () => _player.State.IsGamepadConnected ? $"{_player.State.GamepadFamily}" : "Not connected"),
            ComposeRow("Pointer", () => Describe(_player.State.Pointer)),
            ComposeRow("Left stick", () => Describe(_player.State.LeftStick)),
            ComposeRow("Right stick", () => Describe(_player.State.RightStick)),
            ComposeRow("Triggers", () => Describe(new Vector2(_player.State.LeftTrigger, _player.State.RightTrigger))),
            ComposeRow("Pressed", _pressed.Describe),
            ComposeRow("Maps", () => _screens.HasFocus ? "General, Interface" : "General, Piece")).Width(PANEL_WIDTH)
          .Style(ShowcaseTheme.Panel)
          .Align(Alignment.TopLeft),
        Compose.Column(12, [
          Compose.Text("Actions").Style(ShowcaseTheme.Title),
          .. PieceActions.Map.Actions.Concat(GeneralActions.Map.Actions)
            .Select(action => ComposeRow(action.Name, Compose.InputPrompt(action)))
        ]).Width(PANEL_WIDTH).Style(ShowcaseTheme.Panel).Align(Alignment.TopRight),
        Compose.When(() => _notice.Value.Length > 0,
          () => Compose.Text(Bind.OneWay(_notice)).Style(ShowcaseTheme.Panel).Align(Alignment.Bottom)))
      .Style(ShowcaseTheme.Margin);

  // The devices have no signals, so these texts are read in every frame.
  private static Element ComposeRow(string name, Func<string> read)
    => ComposeRow(name, Compose.Text(Bind.EachFrame(read)));

  private static Element ComposeRow(string name, Element value)
    => Compose.Row(12, Compose.Text(name).Style(ShowcaseTheme.Caption).Width(NAME_WIDTH).Align(Alignment.Left),
      value.Grow());

  private static string Describe(Vector2 value)
    => string.Create(CultureInfo.InvariantCulture, $"{value.X:0.00}, {value.Y:0.00}");

  private void DrawField(Canvas canvas) {
    var scale = _size.Y / 1080;
    var center = new Vector2(_size.X / 2, _size.Y * 0.36f);
    var half = Piece.Field / 2 * scale;
    canvas.Fill(new RectangleF(center.X - half.X, center.Y - half.Y, half.X * 2, half.Y * 2),
      UiColor.FromRgb(0x3B435C), 16 * scale);
    var ground = center + Piece.Position with { Y = -Piece.Position.Y } * scale;
    FillCircle(canvas, ground, Piece.Radius * scale, UiColor.FromRgb(0x000000, 0.35f));
    FillCircle(canvas, ground - new Vector2(0, Piece.Height * scale), Piece.Radius * scale,
      UiColor.FromRgb(Piece.Color));
  }

  private void DrawGauges(Canvas canvas) {
    var scale = _size.Y / 1080;
    var middle = new Vector2(_size.X / 2, _size.Y * 0.82f);
    DrawStick(canvas, middle - new Vector2(GAUGE * scale, 0), _player.State.LeftStick, scale);
    DrawStick(canvas, middle + new Vector2(GAUGE * scale, 0), _player.State.RightStick, scale);
    DrawTrigger(canvas, middle - new Vector2(GAUGE * 1.8f * scale, 0), _player.State.LeftTrigger, scale);
    DrawTrigger(canvas, middle + new Vector2(GAUGE * 1.8f * scale, 0), _player.State.RightTrigger, scale);
  }

  private static void DrawStick(Canvas canvas, Vector2 center, Vector2 tilt, float scale) {
    FillCircle(canvas, center, 80 * scale, UiColor.FromRgb(0x262B3A));
    FillCircle(canvas, center + tilt with { Y = -tilt.Y } * 56 * scale, 24 * scale, UiColor.FromRgb(0xF0C460));
  }

  private static void DrawTrigger(Canvas canvas, Vector2 center, float value, float scale) {
    var size = new Vector2(28, 160) * scale;
    var corner = center - size / 2;
    canvas.Fill(new RectangleF(corner.X, corner.Y, size.X, size.Y), UiColor.FromRgb(0x262B3A), 8 * scale);
    if (value > 0) {
      canvas.Fill(new RectangleF(corner.X, corner.Y + size.Y * (1 - value), size.X, size.Y * value),
        UiColor.FromRgb(0xF0C460), 8 * scale);
    }
  }

  private static void FillCircle(Canvas canvas, Vector2 center, float radius, Vector4 color)
    => canvas.Fill(new RectangleF(center.X - radius, center.Y - radius, radius * 2, radius * 2), color, radius);
}
