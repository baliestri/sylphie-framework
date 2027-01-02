# Scene showcase

`Prototype.Scene` loads shapes from model files, turns them into entities of a Roxy World, and shows them with an
isometric camera or with one that has perspective. The blocks around the pointer rise, and a click paints one. There are
two scenes, and going from one to the other releases the first and loads the second while the window goes on.

![A square of blocks on a board, risen around the one that is marked, with a tower behind them](scene.png)

## Where each thing is

| To learn how to                                                    | Read                                                              |
| ------------------------------------------------------------------ | ----------------------------------------------------------------- |
| Load many files in the background, with progress                   | `SceneFiles.cs`                                                   |
| Go from one scene to another without stopping the window           | `Load` and `Update` in `SceneLoader.cs`                           |
| Send meshes to the renderer in parts, and release them             | `Update` and `Dispose` in `SceneLoader.cs`                        |
| Cancel what is being loaded                                        | `StopLoading` in `SceneLoader.cs`                                 |
| Show an error of a file and go on                                  | `Update` in `SceneGame.cs`                                        |
| Draw a progress bar without the interface                          | `LoadingBar.cs`                                                   |
| Turn the nodes of a file into entities, with a node inside another | `Place` in `ShapeModel.cs`                                        |
| Find a shape by its name, to copy it                               | `GetMesh` in `ShapeModel.cs`                                      |
| Create many entities that share a mesh                             | `BlockField.cs`                                                   |
| Declare a component and the system that changes it                 | `Block.cs` and `BlockSystem.cs`, or `Spin.cs` and `SpinSystem.cs` |
| Give the systems what changes in each frame                        | `Touch.cs`, and `Update` in `SceneStage.cs`                       |
| Find the point of the ground under the pointer                     | `FindGround` in `SceneStage.cs`                                   |
| Find what is under the pointer when it is not on the ground        | `Find` in `BlockField.cs`                                         |
| Create and destroy an entity while the program runs                | `ShowMarker` in `SceneStage.cs`                                   |
| Change one component of one entity                                 | `Toggle` in `BlockField.cs`                                       |
| Turn a World into a frame, and draw or capture it                  | `Fill` and `Capture` in `SceneGame.cs`                            |
| Measure how long the frames take                                   | `FrameStatistics.cs`, and `HasMeasured` in `SceneGame.cs`         |
| Turn and zoom the camera                                           | `Update` in `SceneGame.cs`                                        |
| Go from one camera to another while the program runs               | `_cameras` in `SceneGame.cs`                                      |

## Modules

| Module                        | Used for                                             |
| ----------------------------- | ---------------------------------------------------- |
| [Engine](../../Engine.md)     | The components, the extraction, and the cameras      |
| [Assets](../../Assets.md)     | The model files, read in the background              |
| [Graphics](../../Graphics.md) | The renderer and the capture                         |
| [Core](../../Core.md)         | Linear colors, easing, and the ray under the pointer |
| [Hosting](../../Hosting.md)   | The window, the loading, and the frames              |
| [Input](../../Input.md)       | The pointer and the keys below                       |

It also uses [Roxy DOTS](https://github.com/baliestri/roxy-dots) directly, for the World, its entities, and the systems.

## The cameras

![The same scene with OrbitCamera, at the left, and with PerspectiveCamera, at the right](cameras.png)

Both [cameras](../../Engine.md#camera) receive the same commands in every frame, and `K` only chooses which one is shown,
so the turn and the zoom stay. The systems and the pointer do not know which one it is.

The pointer takes the closest block in the image, up to 0.7 meters away. With perspective, these are meters at the
target, so it is the same part of the screen for every block, whatever its distance.

## The models

The four `.glb` files are made by `build_shapes.py`, and `shapes.blend` has all the shapes, to look at the result. All
of them are in `src/prototype/Prototype.Scene/Assets`. From WSL, with Blender 5.3 for Windows, this builds them again:

```bash
assets="$(wslpath -w src/prototype/Prototype.Scene/Assets)"
"<path-to-blender>/blender.exe" --background --python-exit-code 1 --python "$assets\\build_shapes.py" -- "$assets"
```

| File         | Scene  | Shape             | Is                                                                                    |
| ------------ | ------ | ----------------- | ------------------------------------------------------------------------------------- |
| `blocks.glb` | Both   | `Block`, `Marker` | At the origin, to be copied by the program                                            |
| `board.glb`  | Both   | `Board`           | Placed where the file puts it                                                         |
| `tower.glb`  | First  | `Tower`           | Placed where the file puts it                                                         |
|              |        | `Tower_Ring`      | Inside `Tower`, so its place in the file is relative to it; the program makes it turn |
| `arch.glb`   | Second | `Arch`            | Placed where the file puts it                                                         |
|              |        | `Arch_Ring`       | Inside `Arch`, as in the tower                                                        |

The blocks and the board are loaded again with each scene, to show that nothing is left behind. A game would keep what
its scenes share in [another set](../../Assets.md#loading-while-the-game-runs).

## Running

The showcase is a Windows program. From WSL, this publishes and opens it:

```bash
./eng/run-showcase.sh scene
```

| Control  | Does                                                    |
| -------- | ------------------------------------------------------- |
| Pointer  | Raises the blocks around it and marks one               |
| Click    | Paints the marked block, or gives its color back        |
| `R`      | Goes to the other scene, even while one is being loaded |
| `Q`, `E` | Turn the camera                                         |
| Wheel    | Zoom                                                    |
| `K`      | Goes from one camera to the other, in the same place    |
| `Escape` | Close                                                   |

## Options

Every option is a name followed by a value. An unknown option or an invalid value shows what was expected and ends the
program with exit code 1.

| Option                 | Default    | Effect                                                                                       |
| ---------------------- | ---------- | -------------------------------------------------------------------------------------------- |
| `--scene arch`         | `tower`    | The scene to start with, `tower` or `arch`                                                   |
| `--camera perspective` | `orbit`    | The camera to start with, `orbit` or `perspective`                                           |
| `--delay 500`          | `0`        | Milliseconds to wait before each file, to see the progress                                   |
| `--reload 200`         |            | Changes the scene that many times, shows the memory along the way, and exits                 |
| `--turns 1`            | `0`        | How many 90° turns the camera starts with                                                    |
| `--size 1920x1080`     | `1600x900` | Size of the window or of the capture                                                         |
| `--capture file.png`   |            | Saves one frame and exits                                                                    |
| `--time 1500`          | `0`        | Milliseconds to simulate before the capture                                                  |
| `--benchmark 15`       |            | Measures the time between frames for that many seconds and exits                             |
| `--pointer 0.5,0.45`   |            | Where the pointer is in the capture, from `0,0` at the top left to `1,1` at the bottom right |

A file that is missing or damaged appears in the terminal, and the window stays open without a scene: `R` tries the
other one. With `--capture`, `--benchmark`, or `--reload`, the program ends with exit code 1 instead.

### Memory

`--reload` shows, from time to time, the memory that .NET uses and the one of the whole process. Both should stop
growing after the first ones. The second does not go back to where it started, because Windows and the graphics driver
keep part of what they used.

### Benchmark

`--benchmark` waits for the scene, turns VSync off, ignores the first 2 seconds, and then measures, with a pointer that
goes around in circles by itself. The terminal shows the number of frames and the percentiles 50, 95, and 99 of the time
between them. On a GeForce RTX 3060, with the first scene, the 50th percentile
[was](../../Graphics.md#how-the-times-were-measured):

| Camera        | 1920 × 1080 | 3840 × 2160 |
| ------------- | ----------- | ----------- |
| `orbit`       | 1.45 ms     | 5.96 ms     |
| `perspective` | 1.38 ms     | 4.80 ms     |

The two do not show the same part of the scene, so the difference is not the cost of the camera, which the
[effects showcase](../effects/Home.md#color-tables-shapes-and-cameras) compares.

### Capture

The same options always give the same image. The path must be a Windows one:

```bash
artifacts/prototype-scene/Prototype.Scene.exe --time 1500 --pointer 0.5,0.45 --capture "$(wslpath -w .)\\scene.png"
```
