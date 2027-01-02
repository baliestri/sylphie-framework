// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Input;

namespace Prototype.Input;

/// <summary>Names what is down now, in every device.</summary>
/// <param name="player">Input of the player.</param>
/// <param name="getLabel">Names a key or a button, such as <c>GameContext.GetLabel</c>.</param>
public sealed class PressedButtons(PlayerInput player, Func<ButtonBinding, GamepadFamily, string> getLabel) {
  /// <summary>Shown when there is nothing to name.</summary>
  public const string NONE = "-";

  private readonly static ButtonBinding[] _buttons = [
    .. Enum.GetValues<Key>().Select(key => (ButtonBinding)key),
    .. Enum.GetValues<PointerButton>().Select(button => (ButtonBinding)button),
    .. Enum.GetValues<GamepadButton>().Select(button => (ButtonBinding)button)
  ];

  /// <summary>Returns the names, or <see cref="NONE" />.</summary>
  public string Describe()
    => string.Join(", ", _buttons.Where(IsDown).Select(button => getLabel(button, player.EffectiveGamepadFamily))) is {
      Length: > 0
    } text
      ? text
      : NONE;

  private bool IsDown(ButtonBinding button)
    => button.Key is { } key ? player.State.IsDown(key)
      : button.PointerButton is { } pointer ? player.State.IsDown(pointer)
      : button.GamepadButton is { } gamepad && player.State.IsDown(gamepad);
}
