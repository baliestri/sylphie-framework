# Platform

`Hecate.Platform` owns the window and turns its events into [input](Input.md), on SDL3. It runs only on Windows x64;
elsewhere, creating a window throws `PlatformNotSupportedException`.

## Example

```csharp
using System;
using System.Threading;
using Hecate.Input;
using Hecate.Platform;

using var window = new SdlWindow(640, 360, "Press Q");
var input = new InputState();
while (true) {
  input.BeginFrame();
  if (!window.PumpEvents(input)) { break; } // The player closed the window.

  if (input.WasPressed(Key.Q)) { Console.WriteLine("Q"); }

  Thread.Sleep(16); // With a renderer, VSync sets the pace instead.
}
```

[Getting started](Getting-Started.md#without-the-host) has a loop that also draws.

## The window

- `PumpEvents` writes what happened since the last call and returns false when the player closes the window. Closing is
  only a request: the window stays until it is disposed.
- `PixelSize` is the size for drawing and for the interface. It is (1, 1) while the window has no area, so a division
  by it is always safe.
- `IsMinimized` tells whether there is something to show. The [renderer](Graphics.md#rendering) already checks it.
- The window can be resized. The renderer follows its size.
- With `isHidden`, it only appears with `Show`, when there is already something to see in it.

### Pictures without a graphics card

`ShowPicture` puts pixels in the window before there is a [device](Graphics.md#creating-them-behind-a-loading-screen),
which takes more than half a second to create:

```csharp
using var window = new SdlWindow(640, 360, "Game", isHidden: true);
window.ShowPicture(pixels, 640, 360); // Four bytes for each one: red, green, blue, and one that is ignored.
window.Show();
```

- The picture starts at the top left and is not stretched, so make it with the `PixelSize` of the window.
- Draw it again right after `Show`, and when the size changes.
- It stays until the first frame of the renderer. From `GpuDeviceSetup.Complete` on, `ShowPicture` throws
  `InvalidOperationException`.

## Text input

`SetTextInput(true)` starts turning key presses into `InputState.Text`, with the accents and the layout of the
player's keyboard. Enable it only while something is being written. Keys are reported in both cases, so a game that
has a field open decides which ones to ignore.

## Controllers

Controllers work without any setup, on the gamepad layer of SDL, which gives the same layout to every brand. They can
be turned on or off at any time. `PumpEvents` follows the one that the player used last.

- `Rumble(strong, weak, seconds)` vibrates that controller. Without one, or if it cannot vibrate, nothing happens.
- When SDL cannot start its support for controllers, a message goes to the console and everything else works.
- Some wireless controllers are off while they charge on their dock, and appear when they leave it.
- In the X-input mode, controllers appear as an Xbox 360 one, which has no paddles. The 8BitDo Ultimate 2 reports its
  four extra buttons in the D-input mode, which starts when it is turned on with B held: `L4` and `R4` are
  `LeftPaddle1` and `RightPaddle1`, and `PL` and `PR` are `LeftPaddle2` and `RightPaddle2`.

## Sound

`AudioOutput` asks a function for samples and sends them to the sound card. With the [mixer](Audio.md), the function is
`Read`:

```csharp
using var window = new SdlWindow(1600, 900, "Game");
var mixer = new AudioMixer();
using var output = new AudioOutput(window, mixer.Read);
```

- The function runs in another thread, about every 10 ms, and must return quickly. It receives a block with the left and
  the right of each frame, at 48000 frames per second.
- When it throws, `Failure` keeps the error, and there is only silence from then on.
- The sound goes to the device that is the default one in the system.
- Without a sound card, a message goes to the console and the output works in silence. The function is still called at
  the same pace, so sounds end on time.

## Labels

`GetLabel` returns the name of a [binding](Input.md#the-current-device) to show to the player:

```csharp
Console.WriteLine(window.GetLabel(Key.C.With(Modifiers.Control))); // Ctrl+C
Console.WriteLine(window.GetLabel(GamepadButton.South));           // A, or Cross on PlayStation
Console.WriteLine(window.GetLabel(GamepadButton.South, GamepadFamily.Nintendo)); // B
```

Without a [family](Input.md#families-of-controllers), it uses the one of the controller in use. The other form is for
the choice of the player, and for the [commands on the screen](Screens.md#commands).

Keys follow the layout of the player's keyboard. When the player changes it with the window open, `PumpEvents` calls
`InputState.ChangeLayout`. Unlike the key names of SDL, they do not change while an accent is pending in another
program.

The other keys have short names in English, the same in every layout: `Esc`, `PgDn`, `Shift` and `R Shift`, `Num 7`. A
game replaces the ones that it wants to translate.

Paddles have the names of a model of each brand, because there is no common one:

| Family        | Left                       | Right                      | Model          |
| ------------- | -------------------------- | -------------------------- | -------------- |
| `Xbox`        | `P3`, `P4`                 | `P1`, `P2`                 | Xbox Elite     |
| `PlayStation` | `LB`, `L Fn`               | `RB`, `R Fn`               | DualSense Edge |
| `Nintendo`    | `L SL`, `L SR`             | `R SR`, `R SL`             | Joy-Con        |
| `Generic`     | `L Paddle 1`, `L Paddle 2` | `R Paddle 1`, `R Paddle 2` | Any other      |

## Rules of use

- One window at a time, with one audio output. A second one throws `InvalidOperationException`.
- The window, the device, the renderer, and the audio output belong to the thread that created the window. Using or
  disposing them on another one throws `InvalidOperationException`.
- Dispose the renderer first, then the device, then the window. The audio output also comes before the window. The
  opposite order throws, and `using` declarations in the order of creation already do the right thing.
- There are no finalizers. What is not disposed is released only when the process ends.
