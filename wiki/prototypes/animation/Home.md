# Animation showcase

`Prototype.Animation` loads a puppet with four clips from a model file and moves its blocks with a skeleton.
Two puppets play the same clip at the same time. The one on the blue stand has an `Animator`, which fades from one clip
to the next. The one on the red stand is sampled, so it jumps to the next clip.

![Two puppets of wooden blocks that changed from a jump to a walk: the one on the blue stand is still coming down, and the one on the red stand already walks](animation.png)

## Where each thing is

| To learn how to                                   | Read                                       |
| ------------------------------------------------- | ------------------------------------------ |
| Load a `.glb` and send its meshes to the renderer | `Load` in `AnimationGame.cs`               |
| Make a skeleton and find clips by their names     | `PuppetModel.cs`                           |
| Get the pose of a clip at any time                | `SampledPuppet.cs`                         |
| Play clips and fade from one to the next          | `PuppetStage.cs`                           |
| Change the speed of an animation, or stop it      | `Advance` and `Step` in `PuppetStage.cs`   |
| Draw each block at the place of its joint         | `Draw` in `PuppetModel.cs`                 |
| Draw or capture a frame                           | `Fill` and `Capture` in `AnimationGame.cs` |

## Modules

| Module                          | Used for                                  |
| ------------------------------- | ----------------------------------------- |
| [Animation](../../Animation.md) | The skeleton, the clips, and the animator |
| [Assets](../../Assets.md)       | The model file                            |
| [Graphics](../../Graphics.md)   | The renderer and the capture              |
| [Engine](../../Engine.md)       | The isometric camera                      |
| [Core](../../Core.md)           | Linear colors                             |
| [Hosting](../../Hosting.md)     | The window, the loading, and the frames   |
| [Input](../../Input.md)         | The keys below                            |

## The model

`puppet.glb` is made by `build_puppet.py`, and `puppet.blend` is there to look at the result. All of them are in
`src/prototype/Prototype.Animation/Assets`. From WSL, with Blender 5.3 for Windows, this builds them again:

```bash
assets="$(wslpath -w src/prototype/Prototype.Animation/Assets)"
"<path-to-blender>/blender.exe" --background --python-exit-code 1 --python "$assets\\build_puppet.py" -- "$assets"
```

- Every block follows one bone, and keeps its shape: the framework has no skinning.
- The bones have the names of what they move, such as `Arm_Left`, and the blocks end in `_Block`.
- Every clip ends in the pose that it starts with, so that it repeats without a jump.

| Clip   | Lasts |
| ------ | ----- |
| `Idle` | 2 s   |
| `Walk` | 0.8 s |
| `Jump` | 1.2 s |
| `Wave` | 1 s   |

## Running

The showcase is a Windows program. From WSL, this publishes and opens it:

```bash
./eng/run-showcase.sh animation
```

| Control            | Does                                           |
| ------------------ | ---------------------------------------------- |
| `1`, `2`, `3`, `4` | Start `Idle`, `Walk`, `Jump`, or `Wave`        |
| `Space`            | Pause, or go on                                |
| `.`                | Pause and advance 1/60 s                       |
| `-`, `=`           | Halve or double the speed, from 1/8 to 2 times |
| `Q`, `E`           | Turn the camera                                |
| Wheel              | Zoom                                           |
| `Escape`           | Close                                          |

The fade lasts 0.15 s. To see it, press `-` three times before changing the clip, or pause and advance with `.`.

## Options

Every option is a name followed by a value. An unknown option or an invalid value shows what was expected and ends the
program with exit code 1.

| Option               | Default    | Effect                                                            |
| -------------------- | ---------- | ----------------------------------------------------------------- |
| `--clip jump`        | `idle`     | Clip to start with: `idle`, `walk`, `jump`, or `wave`             |
| `--turns 1`          | `0`        | How many 90° turns the camera starts with                         |
| `--size 1920x1080`   | `1600x900` | Size of the window or of the capture                              |
| `--capture file.png` |            | Saves one frame and exits                                         |
| `--from jump`        |            | Clip that the capture fades from, a quarter of the way through it |
| `--time 60`          | `0`        | Moment to capture, in milliseconds from the start of the clip     |

### Capture

The same options always give the same image. The path must be a Windows one:

```bash
artifacts/prototype-animation/Prototype.Animation.exe --from jump --clip walk --time 60 --capture "$(wslpath -w .)\\fade.png"
```
