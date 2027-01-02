# Lighting showcase

`Prototype.Lighting` lights the same ten shapes in three ways, a ground larger than the screen, and shapes that vanish.
It shows what a [frame](../../Graphics.md#frames) says about light and what the renderer does with it. It has no model
file: the shapes are built in code.

![The shapes at night, lit by eight lamps of different colors](night.png)

| Preset  | Shows                                              | Look at                                                                                     |
| ------- | -------------------------------------------------- | ------------------------------------------------------------------------------------------- |
| `day`   | The sun and the two ambient colors                 | The shadows that go around with the sun, and the darker corners where shapes meet           |
| `dusk`  | A low sun together with three lamps                | The long shadows, and how far each lamp reaches before its radius ends                      |
| `night` | No sun, and eight lamps of different colors        | The colors that mix on the ground, the glow around each bulb, and the absence of shadows    |
| `wide`  | The sun over a ground of 60 × 60 meters            | The shadows that are everywhere the camera goes, and the ones of columns outside the screen |
| `lamps` | The same ground without the sun, and with 64 lamps | The lamps that all light what is around them, and the time of a frame with more of them     |
| `fade`  | Shapes that vanish and come back in 8 seconds      | What is described [below](#shapes-that-vanish)                                              |

## Where each thing is

| To learn how to                                                | Read                                                              |
| -------------------------------------------------------------- | ----------------------------------------------------------------- |
| Set the sun and the ambient colors                             | `SetDay` in `LightingScene.cs`                                    |
| Add a point light, and give it a color above 1                 | `AddLamp` in `LightingScene.cs`                                   |
| Make a surface glow, which is what blooms                      | `CreateBall` in `Shapes.cs`, where W of the color is the emission |
| Add many point lights                                          | `AddLamps` in `LightingScene.cs`                                  |
| Measure how long the frames take                               | `FrameStatistics.cs`, and `HasMeasured` in `LightingGame.cs`      |
| Move the camera over the ground                                | `Move` in `LightingScene.cs`, and `Update` in `LightingGame.cs`   |
| Build a mesh without a file                                    | `Shapes.cs`                                                       |
| Place, size, and tint a copy of a mesh                         | `Place` in `LightingScene.cs`                                     |
| Make an instance [transparent](../../Graphics.md#transparency) | `Place` and `AddFading` in `LightingScene.cs`                     |
| Open the window, draw, and capture                             | `Program.cs`, and `LightingGame.cs`                               |

Ambient occlusion and bloom have the values of a new frame here. A game can
[change them or turn them off](../../Graphics.md#effects-of-the-image).

## Shapes that vanish

The `fade` preset shows what the [transparency](../../Graphics.md#transparency) of an instance does, and its limits. Stop
the time, turn the camera with `Q` and `E`, and compare the same shapes from each side.

![Shapes with half of the opacity, with weaker shadows and what is behind them in sight](fade.png)

| Shape                      | Look at                                                                        |
| -------------------------- | ------------------------------------------------------------------------------ |
| The red box in the corner  | The shadow and the dark edges next to the walls, which vanish together with it |
| The blue plane             | The ball and the column behind it                                              |
| The green ring             | The part that is hidden by the ring itself, which never appears                |
| The three shapes in a line | The order, which is right from the four sides                                  |
| The two shapes that cross  | A limit: one hides a part of the other instead of showing it                   |
| The ball behind a column   | The column is opaque, and hides it                                             |
| The ball that glows        | The glow, which ends before the ball does                                      |
| The purple boxes that move | The shadows of small objects, and copies of the same mesh over each other      |

## Modules

| Module                        | Used for                                             |
| ----------------------------- | ---------------------------------------------------- |
| [Graphics](../../Graphics.md) | The frame, its lights, the renderer, and the capture |
| [Engine](../../Engine.md)     | The isometric camera                                 |
| [Assets](../../Assets.md)     | The mesh that the shapes are written to              |
| [Core](../../Core.md)         | Linear colors                                        |
| [Hosting](../../Hosting.md)   | The window, the loading, and the frames              |
| [Input](../../Input.md)       | The keys below                                       |

## Running

The showcase is a Windows program. From WSL, this publishes and opens it:

```bash
./eng/run-showcase.sh lighting --preset night
```

| Key                          | Does                                |
| ---------------------------- | ----------------------------------- |
| `1`, `2`, `3`, `4`, `5`, `6` | Day, dusk, night, wide, lamps, fade |
| Arrows                       | Move the camera                     |
| `Q`, `E`                     | Turn the camera                     |
| Wheel                        | Zoom                                |
| `Space`                      | Stop and resume the time            |
| `Escape`                     | Close                               |

## Options

Every option is a name followed by a value. An unknown option or an invalid value shows what was expected and ends the
program with exit code 1.

| Option               | Default    | Effect                                                                       |
| -------------------- | ---------- | ---------------------------------------------------------------------------- |
| `--preset night`     | `day`      | Lighting to start with: `day`, `dusk`, `night`, `wide`, `lamps`, or `fade`   |
| `--lamps 256`        | `64`       | How many lamps the `lamps` preset has, up to the limit of a frame            |
| `--opacity 0.5`      |            | Opacity, from 0 to 1, that the shapes of `fade` keep instead of vanishing    |
| `--air 0.05,0,4`     | `off`      | Density, bottom, and top of the [air](../../Graphics.md#light-in-the-air)    |
| `--turns 1`          | `0`        | How many 90° turns the camera starts with                                    |
| `--target 12,-8`     | `0,0`      | Point of the ground, as X and Z in meters, that the camera starts looking at |
| `--zoom -3`          | `0`        | Meters that the camera starts zoomed in, or out when negative                |
| `--size 1920x1080`   | `1600x900` | Size of the window or of the capture                                         |
| `--capture file.png` |            | Saves one frame and exits                                                    |
| `--time 700`         | `0`        | Milliseconds since the start that the capture shows                          |
| `--benchmark 15`     |            | Measures the time between frames for that many seconds and exits             |

### Benchmark

`--benchmark` turns VSync off, ignores the first 2 seconds, and then measures. The terminal shows the number of frames
and the percentiles 50, 95, and 99 of the time between them. A large size makes the GPU, and not the CPU, what is
measured. On a GeForce RTX 3060, the 50th percentile [was](../../Graphics.md#how-the-times-were-measured):

| Lights                    | 1920 × 1080 | 3840 × 2160 |
| ------------------------- | ----------- | ----------- |
| 8, with `--preset night`  | 1.37 ms     | 5.16 ms     |
| 64, with `--preset lamps` | 1.70 ms     | 5.39 ms     |
| 128, with `--lamps 128`   | 1.73 ms     | 5.72 ms     |
| 256, with `--lamps 256`   | 1.82 ms     | 6.25 ms     |

### Capture

The same options always give the same image, which makes it possible to compare the renderer before and after a
change. The exception is `fade` with an opacity between 0 and 1, where the GPU can round a few pixels to the next of the
256 levels of a color. The path must be a Windows one:

```bash
artifacts/prototype-lighting/Prototype.Lighting.exe --preset night --capture "$(wslpath -w .)\\night.png"
```
