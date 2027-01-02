# Audio showcase

`Prototype.Audio` has a button for each sound, one that asks for more sounds than fit, two pieces of music, and the
volume of everything, of the music, and of each group. Beside them, a floor seen from above has the listener at the
center and a disc that makes sounds.

![A panel with buttons and sliders for the volumes, beside a round floor with a disc near the listener](audio.png)

## Where each thing is

| To learn how to                                     | Read                                                      |
| --------------------------------------------------- | --------------------------------------------------------- |
| Load sounds, separate them in groups, and play them | `SoundBoard.cs`                                           |
| Fade a sound that is playing                        | `Stop` in `SoundBoard.cs`                                 |
| Repeat a sound that has a position, and move it     | `ToggleHum` and `MoveSounds` in `SoundBoard.cs`           |
| Hear the scene from where the camera looks          | `Listener` in `Floor.cs`, and `Update` in `AudioStage.cs` |
| Fade from one music to another                      | `PlayMusic` in `SoundBoard.cs`                            |
| Send the mix to the sound card                      | The end of `Load` in `AudioGame.cs`                       |
| Let the player change the volumes                   | `ComposeVolume` in `AudioStage.cs`                        |
| Mix without a sound card, to a file                 | `Recording.cs`                                            |
| Make sounds and music with a script                 | `Assets/build_sounds.py` and `Assets/build_music.py`      |
| Test sounds without a sound card                    | `SoundBoardTests.cs` in the tests                         |

## Modules

| Module                        | Used for                                                                   |
| ----------------------------- | -------------------------------------------------------------------------- |
| [Audio](../../Audio.md)       | The mixer, the groups, the music, and the volumes                          |
| [Assets](../../Assets.md)     | Loading the sounds and the music                                           |
| [Hosting](../../Hosting.md)   | The window, the loading, the frames, and the output of the sound           |
| [UI](../../UI.md)             | The panel                                                                  |
| [Input](../../Input.md)       | The devices that control the panel                                         |
| [Graphics](../../Graphics.md) | The renderer and the capture of the window                                 |
| [Engine](../../Engine.md)     | The camera that turns the floor, and sending the interface to the renderer |

## Running

The showcase is a Windows program. From WSL, this publishes and opens it:

```bash
./eng/run-showcase.sh audio
```

The panel works with the pointer, with the arrows and `Enter`, and with a controller.

| Action          | Keyboard and mouse                 | Controller  |
| --------------- | ---------------------------------- | ----------- |
| Move the disc   | `W`, `A`, `S`, `D`, or dragging it | Right stick |
| Turn the camera | `Q`, `E`                           | LB, RB      |
| Quit            | `Escape`                           | B           |

- `100 at once` asks for 100 quiet bells. Only 64 [play](../../Audio.md#limit), and the click of the button takes one of
  the places.
- `Stop` fades the sounds for half a second.
- `Hum` starts and stops a sound that repeats, and always comes from the disc, which turns yellow.
- `Sounds` chooses whether the others play the same everywhere or come from the disc.
- The disc is not heard outside the lighter area, which is the `Radius` of its sounds, 8 meters.
- `Calm` and `Lively` change the [music](../../Audio.md#music) in a second and a half, and `Silence` ends it. Choosing
  the first one again before the end of the change brings it back from where it is.
- `Interface` changes only the clicks of the buttons, and `Effects` changes only the sounds. At the end of each change of
  a volume, a click lets the player hear it.

## Options

Every option is a name followed by a value. An unknown option or an invalid value shows what was expected and ends the
program with exit code 1.

| Option               | Default    | Effect                               |
| -------------------- | ---------- | ------------------------------------ |
| `--size 1920x1080`   | `1600x900` | Size of the window or of the capture |
| `--capture file.png` |            | Saves one frame and exits            |
| `--capture file.wav` |            | Saves 23 seconds of sound and exits  |

### Capture

The sound is always the same sequence: each effect, a change of volume, 100 sounds at once, a fade, a click, and the
disc, which hums while it goes around the listener. Then the listener turns, and the disc goes too far and comes back.
At the end, the music changes, changes back before it is over, plays with a sound above it, and fades. The capture needs
no window and no sound card, so it also works on Linux, and two captures of the same version are equal:

```bash
dotnet run --project src/prototype/Prototype.Audio -- --capture audio.wav
```

The image needs Windows, and its path must be a Windows one:

```bash
artifacts/prototype-audio/Prototype.Audio.exe --capture "$(wslpath -w .)\\audio.png"
```

## The sounds and the music

`build_sounds.py` makes every sound with nothing but the standard library of Python, and always writes the same files:

```bash
python3 src/prototype/Prototype.Audio/Assets/build_sounds.py
```

`build_music.py` also needs [FFmpeg](https://ffmpeg.org), with `libvorbis`, to compress the music. Another version of it
can write files that sound the same but are not equal:

```bash
python3 src/prototype/Prototype.Audio/Assets/build_music.py
```
