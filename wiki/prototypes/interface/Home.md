# Interface showcase

`Prototype.Interface` shows what the interface can do, one page for each subject. Every page works with the mouse, the
keyboard, and the controller.

![A menu with the pages at the left and, beside it, buttons and six shapes, one of them with an explanation](interface.png)

## Pages

The menu separates them in what everything uses, the controls, and examples made with them.

| Page     | Shows                                                                                          |
| -------- | ---------------------------------------------------------------------------------------------- |
| Layout   | Rows, a grid, a stack, and a list that scrolls and changes its order                           |
| Text     | Writing, notes, text that appears little by little, and text with outlines, colors, and images |
| Surfaces | Corners, gradients, shadows, glows, cuts, and gray, alone and in the states of a card          |
| Buttons  | Buttons in every state, one choice among many, explanations, and a dialog                      |
| Values   | A slider, a stepper, a toggle, and bars that grow in every direction                           |
| Drag     | Two shelves whose pieces change places                                                         |
| Settings | Options of a pretended game, saved at the end of each change                                   |
| HUD      | Health, actions that take time, a round map, and texts over a game that moves                  |

![Rectangles with different corners, gradients, shadows, glows, and cuts, and three cards, one of them golden and shining](surfaces.png)

![A field and a note, above a sentence with stars and colors, and five words over stripes: plain, with a copy, with a shadow, with an outline, and with a glow](text.png)

![Two sliders, a stepper, and a toggle, above four bars that show the value of the first slider](values.png)

![A red slanted bar with little health, a round map, three actions, one of them gray and partly dark, and notices, over blue towers](hud.png)

`Motion` in the menu turns off everything that moves little by little, to compare.

## Where each thing is

| To learn how to                                                      | Read                                                           |
| -------------------------------------------------------------------- | -------------------------------------------------------------- |
| Compose a screen with a menu and pages that come and go              | `InterfaceStage.cs`                                            |
| Define styles, their states, transitions, and motions in one place   | `ShowcaseTheme.cs`                                             |
| Use corners, gradients, shadows, and glows                           | `SurfacesPage.cs`, and `Card` in `ShowcaseTheme.cs`            |
| Cut something, show a part of a turn, or take its color              | The cuts in `SurfacesPage.cs`                                  |
| Put a text over a scene, with an outline or a shadow                 | `Outlined`, `Shaded`, and `Glowing` in `ShowcaseTheme.cs`      |
| Put colors and images in the middle of a sentence                    | `DescribeNotes` in `TextPage.cs`                               |
| Connect texts and controls to signals                                | `ButtonsPage.cs`                                               |
| Change a number or a choice, and show it in a bar                    | `ValuesPage.cs`                                                |
| Put a slider beside a button                                         | `OnConfirm` in `ValuesPage.cs`                                 |
| Save an option only at the end of a change                           | `SettingsPage.cs`                                              |
| Ask something before going on                                        | `ConfirmDialog.cs`                                             |
| Place elements, and show a list whose rows slide to their new places | `LayoutPage.cs`                                                |
| Keep a list apart from the screen that shows it                      | `ShapeList.cs`                                                 |
| Give an element an action of its own, such as removing a row         | `ComposeRow` in `LayoutPage.cs`                                |
| Write in a field, with a limit and a counter                         | `TextPage.cs`                                                  |
| Give a keyboard to who uses a controller, with its commands          | `ShowcaseKeyboard.cs`                                          |
| Ask the window for typed text                                        | `Update` in `InterfaceGame.cs`                                 |
| Carry something from one place to another                            | `ComposeSlot` in `DragPage.cs`                                 |
| Keep the state of a game apart from the interface                    | `HudState.cs`                                                  |
| Show a bar, notices that end, and a name over a place of the window  | `HudPage.cs`                                                   |
| Show how long an action takes to be ready                            | `ComposeAction` in `HudPage.cs`, and `HudState.cs`             |
| Make a round map that cuts what passes its edge                      | `ComposeMap` in `HudPage.cs`                                   |
| Draw a game behind the interface                                     | `Draw` in `InterfaceStage.cs` and `HudField.cs`                |
| Load fonts, pictures, and symbols while the window opens             | `InterfaceFiles.cs`, and the constructor of `InterfaceGame.cs` |
| Test a screen without a window                                       | `TestPlayer.cs` in the tests                                   |

## Loading

`InterfaceFiles.cs` reads the font, the pictures, and the symbols with an
[`AssetSet`](../../Assets.md#loading-while-the-game-runs) while the window and the device are created, and gives them to
the [atlas](../../UI.md#fonts-and-images-from-anywhere).

- **Outside the thread of the window:** reading the files and decoding the images.
- **Still in it:** drawing the characters, making the smaller versions of the images, and filling the atlas. This happens
  at the start, and again after the height of the window changes, without reading any file.

## Modules

| Module                        | Used for                                                       |
| ----------------------------- | -------------------------------------------------------------- |
| [UI](../../UI.md)             | The [screens](../../Screens.md) and everything in them         |
| [Core](../../Core.md)         | The signals that tell the interface what changed               |
| [Input](../../Input.md)       | The devices, the typed text, and the action that removes a row |
| [Hosting](../../Hosting.md)   | The window, the loading, the frames, and the typed text        |
| [Graphics](../../Graphics.md) | The renderer and the capture                                   |
| [Engine](../../Engine.md)     | Sending the interface to the renderer                          |
| [Assets](../../Assets.md)     | Reading the font, the pictures, and the symbols                |

## Running

The showcase is a Windows program. From WSL, this publishes and opens it:

```bash
./eng/run-showcase.sh interface
```

| Action                   | Keyboard and mouse        | Controller                  |
| ------------------------ | ------------------------- | --------------------------- |
| Go to another control    | Arrows                    | Directional pad, left stick |
| Press                    | `Enter`, click            | A                           |
| Change a value           | Left, right, dragging     | Left, right                 |
| Carry a piece            | Drag with the left button | X, directions, X            |
| Remove a row of the list | `Delete`                  | Y                           |
| Go back, or quit         | `Escape`                  | B                           |

On the screen keyboard, X deletes, Y writes a space, LB and RB move the caret, Start writes the note, and B hides it.

## Options

Every option is a name followed by a value. An unknown option or an invalid value shows what was expected and ends the
program with exit code 1.

| Option               | Default    | Effect                                                           |
| -------------------- | ---------- | ---------------------------------------------------------------- |
| `--size 1920x1080`   | `1600x900` | Size of the window or of the capture                             |
| `--page layout`      | `buttons`  | First page, with the name that it has in the menu                |
| `--capture file.png` |            | Saves one frame and exits                                        |
| `--device gamepad`   | `keyboard` | Device that the capture pretends to use: `keyboard` or `gamepad` |

### Capture

A capture ignores the real devices, presses a few buttons, and waits until everything stops, so the same options always
give the same image. The path must be a Windows one:

```bash
artifacts/prototype-interface/Prototype.Interface.exe --page layout --capture "$(wslpath -w .)\\layout.png"
```

## Pictures

`Assets/build_shapes.py` draws the shapes with the standard library of Python, and always writes the same files:

```bash
python3 src/prototype/Prototype.Interface/Assets/build_shapes.py
```
