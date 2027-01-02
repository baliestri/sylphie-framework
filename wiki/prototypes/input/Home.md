# Input showcase

`Prototype.Input` shows what the keyboard, the mouse, and the controller are doing, and moves a disc with actions
instead of keys. The keys and buttons on the screen follow the device that was used last, and a list lets the player
change them.

![Two panels, with the state of the devices and the button of each action, around a field where a disc jumps](input.png)

![A list with the keys and the buttons of each action, with the symbols of PlayStation](bindings.png)

![Every key, button of the mouse, and button of the controller, with the symbols of PlayStation](symbols.png)

![Four scenes of games: a command near a door, a tutorial, a fight, and a menu](examples.png)

![The same commands over dark, light, and red backgrounds, in a theme, and over many colors](backgrounds.png)

## Where each thing is

| To learn how to                                                       | Read                                                |
| --------------------------------------------------------------------- | --------------------------------------------------- |
| Declare buttons, axes, sticks, and a combination, with their defaults | `PieceActions.cs`                                   |
| Create the input of a player and activate maps                        | `ShowcaseActions.cs`                                |
| Use actions in the rules of a game                                    | `Update` in `Piece.cs`                              |
| Read the pointer, the sticks, and the triggers directly               | `ComposePanels` and `DrawGauges` in `InputStage.cs` |
| Show the button of an action, for the device in use                   | `ComposePanels` in `InputStage.cs`                  |
| Show every button of an action, and let the player choose the symbols | `BindingsList.cs`                                   |
| Show many bindings that belong to no action of the game               | `GalleryActions.cs` and `PromptGallery.cs`          |
| Show commands in the HUD, a tutorial, and a menu                      | `PromptExamples.cs`                                 |
| Give the commands colors that fit what is behind them                 | `PromptBackgrounds.cs`                              |
| Define the look of the keys and buttons, and load their symbols       | `ShowcaseTheme.cs`                                  |
| Name a key or a button                                                | `PressedButtons.cs`                                 |
| Turn off the actions of the game while a screen is open               | `Update` in `InputStage.cs`                         |
| Wait for a key, handle conflicts, and go back to the defaults         | `BindingsList.cs`                                   |
| Save and load the choices of the player                               | `BindingsFile.cs`                                   |
| Vibrate the controller                                                | `Update` in `InputGame.cs`                          |
| Test actions without a window                                         | `TestPlayer.cs` in the tests                        |
| Test the whole program, from its loading to its end                   | `InputGameTests.cs` in the tests                    |

## Modules

| Module                        | Used for                                                                                  |
| ----------------------------- | ----------------------------------------------------------------------------------------- |
| [Input](../../Input.md)       | The devices, the actions, the maps, and the bindings                                      |
| [Hosting](../../Hosting.md)   | The window, the loading, the frames, the vibration, and the names of the keys and buttons |
| [UI](../../UI.md)             | The panels, the list of bindings, and the drawing of the field                            |
| [Core](../../Core.md)         | The signals that tell the interface what changed                                          |
| [Graphics](../../Graphics.md) | The renderer and the capture                                                              |
| [Engine](../../Engine.md)     | Sending the interface to the renderer                                                     |
| [Assets](../../Assets.md)     | The error of a missing font                                                               |

## Running

The showcase is a Windows program. From WSL, this publishes and opens it:

```bash
./eng/run-showcase.sh input
```

| Action   | Keyboard and mouse            | Controller        |
| -------- | ----------------------------- | ----------------- |
| Move     | `W`, `A`, `S`, `D`            | Left stick        |
| Resize   | Wheel, `Page Up`, `Page Down` | Right stick       |
| Run      | `Shift`                       | Right trigger     |
| Jump     | `Space`                       | A                 |
| Paint    | `C`                           | X                 |
| Center   | `Ctrl+R`                      | Y                 |
| Bindings | `F1`                          | Start             |
| Symbols  | `F2`                          | Right stick click |
| Quit     | `Escape`                      | Back              |

A controller can be turned on or off at any time. It vibrates a little when the disc lands.

## Changing the bindings

The list has the actions that use a key or a button. Pressing one waits for the next key or button, and only replaces
the binding of that device. `Escape` and Start cancel.

- When another action already uses the key, the list asks before taking it. `Move` and `Resize` cannot lose theirs.
- `Reset` gives an action its defaults back, and `Reset all` does the same for every action.
- `Symbols: Automatic` changes the family of the controller that every command shows: the one that was found, or a
  chosen one. It is not saved.
- `Escape` closes the list and does not quit, because the map of the interface is above the general one.

The choices are kept in `%LOCALAPPDATA%\Hecate\Showcases\input.json`. When the file is not valid, a message appears
at the bottom of the window and the defaults are used. The file only changes when the player changes a binding.

## Every symbol

`F2`, or a click of the right stick, opens a screen with every key, button, and stick that can be bound, and with
combinations and alternatives. What has no symbol appears by its name, and the keys follow the layout of the keyboard.
Its first button changes the family of the controller, like the one of the list, and the second one goes to the next
page:

- `Catalog` has everything that can be bound.
- `Examples` has the commands in places where games show them.
- `Backgrounds` has the same commands over different colors. One of them has nothing behind, to show what is lost.
- `Sizes` has some of each kind with 16, 24, 32, and 48 pixels, in a window that is 1080 pixels tall.

These commands belong to a map that the player does not have, so they are only shown and trigger nothing.

## Options

Every option is a name followed by a value. An unknown option or an invalid value shows what was expected and ends the
program with exit code 1.

| Option               | Default    | Effect                                                                   |
| -------------------- | ---------- | ------------------------------------------------------------------------ |
| `--size 1920x1080`   | `1600x900` | Size of the window or of the capture                                     |
| `--capture file.png` |            | Saves one frame and exits                                                |
| `--device gamepad`   | `keyboard` | Device that the capture pretends to use: `keyboard` or `gamepad`         |
| `--view bindings`    | `piece`    | What the capture shows: `piece`, `bindings`, or `symbols`                |
| `--page examples`    | `catalog`  | Page of the symbols: `catalog`, `examples`, `backgrounds`, or `sizes`    |
| `--look custom`      | `default`  | Look of the keys and buttons: the lines of the framework, or full colors |
| `--family xbox`      |            | Symbols to show: `generic`, `xbox`, `playstation`, or `nintendo`         |

### Capture

A capture ignores the real devices and the saved bindings, and holds a few buttons for half a second, so the same
options always give the same image. The names of the keys follow the layout of the keyboard. The path must be a Windows
one:

```bash
artifacts/prototype-input/Prototype.Input.exe --device gamepad --capture "$(wslpath -w .)\\input.png"
```
