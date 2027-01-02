// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Input;

namespace Hecate.Testing;

/// <summary>Presses what a binding names, as the devices would.</summary>
internal static class Devices {
  private readonly static (Modifiers Modifier, Key Key)[] _modifiers = [
    (Modifiers.Control, Key.LeftControl), (Modifiers.Shift, Key.LeftShift), (Modifiers.Alt, Key.LeftAlt)
  ];

  internal static void Set(InputState input, ButtonBinding binding, bool isDown) {
    if (isDown) { SetModifiers(input, binding, true); }

    if (binding.Key is { } key) { input.SetKey(key, isDown); }
    else if (binding.PointerButton is { } pointer) { input.SetButton(pointer, isDown); }
    else if (binding.GamepadButton is { } gamepad) { Set(input, gamepad, isDown); }

    if (!isDown) { SetModifiers(input, binding, false); }
  }

  private static void SetModifiers(InputState input, ButtonBinding binding, bool isDown) {
    foreach (var (modifier, key) in _modifiers)
      if (binding.Modifiers.HasFlag(modifier)) { input.SetKey(key, isDown); }
  }

  private static void Set(InputState input, GamepadButton button, bool isDown) {
    if (!input.IsGamepadConnected) { input.SetGamepad(true); }

    // A controller only has the axes of the triggers, and the state makes buttons of them.
    if (button is GamepadButton.LeftTrigger) { input.SetAxis(GamepadAxis.LeftTrigger, isDown ? 1 : 0); }
    else if (button is GamepadButton.RightTrigger) { input.SetAxis(GamepadAxis.RightTrigger, isDown ? 1 : 0); }
    else { input.SetButton(button, isDown); }
  }
}
