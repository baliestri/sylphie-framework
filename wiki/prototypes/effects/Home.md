# Effects showcase

`Prototype.Effects` shows the [effects of the image](../../Graphics.md#effects-of-the-image), one scene for each, with keys
to turn them on and off and to make them weaker and stronger. The shapes and the image are made in code, and the font is
the only file.
Nothing in the scenes moves, so all that changes is the effect.

![Boxes, trees, smoke, and glows that the fog covers more the farther they are](fog.png)

| Preset      | Shows                                                                                      | Look at                                                                               |
| ----------- | ------------------------------------------------------------------------------------------ | ------------------------------------------------------------------------------------- |
| `occlusion` | Blocks with gaps in three sizes, stairs, walls, and a ball                                 | The corners and the contacts, which almost vanish without the effect                  |
| `bloom`     | A line of balls, each one brighter than the one before it                                  | The ball where the glow starts, which changes with the threshold                      |
| `fog`       | Boxes, glass, trees, smoke, and glows, in rings around an opaque box                       | What is farther, which is more covered, and how it is the same from the four sides    |
| `focus`     | One of each kind of thing, twice before the focus and twice after it, and small lights     | The edges of what is closer and of what is sharp, and the shape of the lights         |
| `air`       | A wall with gaps, trees, lanterns in the shade, low blocks, and towers taller than the air | The beams between the shades, the glow of each lantern, and where the towers come out |
| `grading`   | Houses with lamps, a line of grays, and a line with every hue                              | The black, which stays black, and the lamps, which stay bright                        |

![The same scene with ambient occlusion and without it](occlusion.png)

The scene of the fog has, between the box of the center and each place of the camera, one of each thing that is
transparent: glass, a tree that is vanishing, smoke, and a glow. Each one takes the fog of its own distance, and the ones
behind appear through it.

![Balls from dark red to bright blue, with a glow that starts at the fourth](bloom.png)

![Boxes, trees, glass, smoke, and lights that are sharp only across the center](focus.png)

The floor of the focus shows how the blur grows with the distance. The two groups at each side of the screen are as far
from the camera as the center, so they are sharp. The camera can turn, and each group then takes the place of another.

Between the two lines of each group are a tall glass, a tall tree that is vanishing, and a glow. At the sides of the screen
they are sharp, while the floor that is seen through them is far behind and as blurred as around them.

The dark boards have small bright lights, which show the [shape of the blur](../../Graphics.md#shape-of-the-blur). The ones
of the row below are opaque, and the ones above add their color, because the renderer blurs each kind in its own way. `H`
goes from the disc to 3, 4, 5, 6, and 8 sides and back to the disc, and the text at the bottom left says which polygon is in
use. A new scene starts with the disc.

![The same lights as discs, triangles, pentagons, and hexagons](shapes.png)

![The same street in the light of a day and in the blue of a night](grading.png)

`T` goes from one [color table](../../Graphics.md#color-tables) to the next one, in 2 seconds: from none to `dusk`, with
blue shadows under orange lights, to `faded`, an old photograph, and back to none. Another press during a change does
nothing. It works in every scene, over the color grading or without it, and the text at the bottom left says which table
is in use.

![The same street without a table, with blue shadows under orange lights, and as an old photograph](tables.png)

![Beams of sun between the shadows of a wall, lanterns with a glow, and towers that rise out of the mist](air.png)

The scene of the air has the three things that the [light in the air](../../Graphics.md#light-in-the-air) is for: beams of
a low sun, lanterns with other colors and radii, and mist that the towers come out of. `S` and `P` turn the sun and the
lanterns off, to see what each one brings to the air, and `C` and `V` move its top. Glass, a tree that is vanishing,
smoke, a flame, and sparks are where the beams pass.

The six squares at the top left show which effects are on. The line over them never changes, because no effect reaches
the overlay.

`R` changes the [resolution of the scene](../../Graphics.md#resolution-of-the-scene): 75% and 50% of the window, a height
of 360 with large pixels, and back to the window. A panel then shows the size of the scene, the one of the window, and what
was asked for. Its text and the squares stay sharp, because they do not belong to the scene.

![The same scene at half of the size, smooth on the left and with large pixels on the right, under sharp text](resolution.png)

`K` goes from one [camera](../../Engine.md#camera) to the other, with the same target, turn, and zoom. With the one with
[perspective](../../Engine.md#perspective), the zoom changes the distance to the target, so the fog and the focus follow it
in every frame. Values of `--fog` and `--focus` stay as they were given.

![The scenes of the fog and of the focus with OrbitCamera, at the left, and with PerspectiveCamera, at the right](cameras.png)

Before the first frame, the showcase [prepares](../../Graphics.md#preparing-the-effects) the depth of field and the air,
so `D` and `L` turn them on without a late frame. Going to another scene with `1` to `6` releases what that scene does not
use, prepared or not, and the first press of `D` or `L` there creates it again.

## Where each thing is

| To learn how to                                             | Read                                                              |
| ----------------------------------------------------------- | ----------------------------------------------------------------- |
| Give the effects to a frame                                 | `Fill` in `EffectMix.cs`                                          |
| Turn an effect off and on again with the values that it had | `Toggle` in `EffectMix.cs`                                        |
| Start the fog at what the camera looks at                   | `Fill` in `EffectsGame.cs`, which uses `Distance`                 |
| Keep sharp what the camera looks at                         | `_focus` in `EffectMix.cs`, with the same `Distance`              |
| Keep both of them there while the camera zooms              | `Follow` in `EffectMix.cs`                                        |
| Go from one camera to another                               | `CreateCameras` in `EffectsGame.cs`                               |
| Choose the shape of the blur                                | `Fill` in `EffectMix.cs`, and `ShapePanel.cs`                     |
| Make lights that show the shape of the blur                 | `AddLights` in `EffectStage.cs`                                   |
| Make a night of a day, little by little                     | `GetGrading` in `EffectMix.cs`                                    |
| Make a color table in code                                  | `Looks.cs`                                                        |
| Go from one color table to another, and to none             | `GetLookup` in `TableCycle.cs`                                    |
| Make something bright enough to glow                        | `FillBloom` in `EffectStage.cs`                                   |
| Choose a light that shows the occlusion                     | `FillOcclusion` in `EffectStage.cs`                               |
| Change the resolution, and say which one is drawn           | `ResolutionPanel.cs`                                              |
| Prepare the effects that are off before a key needs them    | `FillToPrepare` in `EffectMix.cs`, and `Load` in `EffectsGame.cs` |
| Release what the effects of the scene before needed         | `_isNewScene` in `EffectsGame.cs`                                 |
| Move the top of the air without a jump                      | `RaiseAir` in `EffectMix.cs`                                      |
| Choose a light that shows beams, and a shade for lanterns   | `FillAir` in `EffectStage.cs`                                     |
| Put something sharp and transparent over a blurred ground   | `AddTall` in `EffectStage.cs`                                     |
| Mix all that can be transparent                             | `AddTogether` in `EffectStage.cs`                                 |
| Draw an image in code, for a mask and for smoke             | `Pictures.cs`                                                     |

## Modules

| Module                        | Used for                                                |
| ----------------------------- | ------------------------------------------------------- |
| [Graphics](../../Graphics.md) | The effects, the frame, the statistics, and the capture |
| [Engine](../../Engine.md)     | The cameras, and their distance to the target           |
| [Assets](../../Assets.md)     | The meshes, the images, and the color tables            |
| [UI](../../UI.md)             | The text and the squares over the scene                 |
| [Core](../../Core.md)         | Linear colors                                           |
| [Hosting](../../Hosting.md)   | The window, the loading, and the frames                 |
| [Input](../../Input.md)       | The keys below                                          |

## Running

The showcase is a Windows program. From WSL, this publishes and opens it:

```bash
./eng/run-showcase.sh effects --preset fog
```

| Key                     | Does                                                                     |
| ----------------------- | ------------------------------------------------------------------------ |
| `1` to `6`              | Scenes of occlusion, bloom, fog, focus, grading, and air                 |
| `O`, `B`, `F`, `D`, `G` | Turn occlusion, bloom, fog, depth of field, and color grading on and off |
| `T`                     | Go to the next color table                                               |
| `H`                     | Go to the next shape of the blur                                         |
| `L`                     | Turn the air on and off                                                  |
| `C`, `V`                | Lower and raise the top of the air                                       |
| `S`, `P`                | Turn the sun and the lanterns of the `air` scene on and off              |
| `Z`, `X`                | Make the effect of the scene weaker and stronger                         |
| `R`                     | Go to the next resolution                                                |
| Arrows                  | Move the camera                                                          |
| `Q`, `E`                | Turn the camera                                                          |
| Wheel                   | Zoom                                                                     |
| `K`                     | Change the camera                                                        |
| `Escape`                | Close                                                                    |

## Options

Every option is a name followed by a value. An unknown option or an invalid value shows what was expected and ends the
program with exit code 1.

| Option                      | Default     | Effect                                                                                                                                                                |
| --------------------------- | ----------- | --------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `--preset fog`              | `occlusion` | Scene to start with: `occlusion`, `bloom`, `fog`, `focus`, `grading`, or `air`                                                                                        |
| `--occlusion 0.6,2`         | `0.6,1.3`   | Radius and strength of the ambient occlusion, or `off`                                                                                                                |
| `--bloom 1.1,0.8`           | `1.1,0.35`  | Threshold and strength of the bloom, or `off`                                                                                                                         |
| `--fog 0.15,35`             | `off`       | Density and start of the fog, or `off`; the `fog` preset starts with `0.08,40`                                                                                        |
| `--focus 40,3,0.3`          | `off`       | Distance, range, and strength of the depth of field, or `off`; the `focus` preset starts with these                                                                   |
| `--shape 6,15`              | `disc`      | Shape of the blur: `disc`, or how many sides it has, from 3 to 8, with or without the degrees that it is turned                                                       |
| `--grading 1,0,0.5`         | `off`       | Exposure, contrast, and saturation, or `off`; the `grading` preset starts with `-1,0.15,-0.2,86A8FF,0.8`, where the last two are the color and the amount of the tint |
| `--table dusk`              | `off`       | Color table: `dusk`, `faded`, the path of a `.cube` file, two of them and a blend, such as `dusk,faded,0.5`, or `off`                                                 |
| `--air 0.05,0,4`            | `off`       | Density, bottom, and top of the air, or `off`; the `air` preset starts with these                                                                                     |
| `--resolution 360p,nearest` | `1`         | Part of the window, such as `0.5`, or height, such as `360p`, at which the scene is drawn, with or without `,nearest` for large pixels                                |
| `--camera perspective`      | `orbit`     | `orbit` or `perspective`                                                                                                                                              |
| `--turns 1`                 | `0`         | How many 90° turns the camera starts with                                                                                                                             |
| `--zoom -3`                 | `0`         | Meters that the camera starts zoomed in, or out when negative, from the preset                                                                                        |
| `--size 1920x1080`          | `1600x900`  | Size of the window or of the capture                                                                                                                                  |
| `--capture file.png`        |             | Saves one frame and exits                                                                                                                                             |
| `--benchmark 15`            |             | Measures the time between frames for that many seconds and exits                                                                                                      |

### Benchmark

`--benchmark` turns VSync off, ignores the first 2 seconds, and then measures. The terminal shows the percentiles 50, 95,
and 99 of the time between frames, the size of the scene, and how many draws the last frame had. A large size makes the
GPU, and not the CPU, what is measured. On a GeForce RTX 3060, with `--preset fog`, the 50th percentile
[was](../../Graphics.md#how-the-times-were-measured):

| Effects on        | 1920 × 1080 | 3840 × 2160 | 3840 × 2160, with the scene at half | Draws over the whole image |
| ----------------- | ----------- | ----------- | ----------------------------------- | -------------------------- |
| None              | 0.97 ms     | 2.66 ms     | 1.11 ms                             | 1                          |
| Ambient occlusion | 1.55 ms     | 5.79 ms     | 1.69 ms                             | 4                          |
| Bloom             | 1.10 ms     | 3.10 ms     | 1.22 ms                             | 6                          |
| Fog               | 0.97 ms     | 2.67 ms     | 1.11 ms                             | 1                          |
| Depth of field    | 1.98 ms     | 6.67 ms     | 2.08 ms                             | 12                         |
| Color grading     | 0.97 ms     | 2.67 ms     | 1.11 ms                             | 1                          |
| All of them       | 2.70 ms     | 10.46 ms    | 2.81 ms                             | 20                         |

This is the time between frames, and not the one of the GPU alone. An effect that is off draws nothing. The fog and the
color grading have no pass of their own, and the difference that they make is as small as the one between two runs. The
depth of field takes this much because the scene is full of things that are transparent, which it [blurs
apart](../../Graphics.md#depth-of-field).

#### Resolution

The same scene, in the same window of 3840 × 2160, with `--resolution`:

| Resolution     | Scene       | Without effects | With all of them |
| -------------- | ----------- | --------------- | ---------------- |
| `1`            | 3840 × 2160 | 2.66 ms         | 10.46 ms         |
| `0.75`         | 2880 × 1620 | 1.76 ms         | 5.83 ms          |
| `0.5`          | 1920 × 1080 | 1.11 ms         | 2.81 ms          |
| `360p,nearest` | 640 × 360   | 0.59 ms         | 0.86 ms          |

A resolution other than the one of the window has one more draw, which is in these times.

#### Color tables, shapes, and cameras

The same scene without effects, with `--table`:

| Color tables | 1920 × 1080 | 3840 × 2160 | 3840 × 2160, with the scene at half |
| ------------ | ----------- | ----------- | ----------------------------------- |
| None         | 0.97 ms     | 2.66 ms     | 1.11 ms                             |
| One          | 1.00 ms     | 2.75 ms     | 1.14 ms                             |
| Two, mixed   | 1.03 ms     | 2.90 ms     | 1.18 ms                             |

- **Shape of the blur:** with `--preset focus` at 3840 × 2160, a frame takes 10.79 ms with the disc, and from 11.09 to
  11.19 ms with 3 to 8 sides.
- **Cameras:** `--camera perspective` takes the same as the orthographic one, with less than 1% of difference at the
  three sizes above, with `--preset fog`.

#### Light in the air

The air has two costs. Its light is calculated in a grid with the same size at any resolution, and then each pixel reads
it. These are times of the GPU alone, from a test build that asked it for them, in the `air` scene without its lanterns,
with lights of a radius of 5 meters over 28 × 28 meters:

| Lights                                   | Grid    | Pixels at 1920 × 1080 | Pixels at 3840 × 2160 |
| ---------------------------------------- | ------- | --------------------- | --------------------- |
| None                                     | 0.37 ms | 0.03 ms               | 0.11 ms               |
| 64                                       | 0.30 ms | 0.03 ms               | 0.12 ms               |
| 256                                      | 0.48 ms | 0.04 ms               | 0.13 ms               |
| None, with 10,000 particles in the air   | 0.37 ms | 0.07 ms               | 0.21 ms               |
| 256 in 4 × 4 meters, with a radius of 12 | 2.7 ms  | 0.07 ms               | 0.3 ms                |

A few lights make no clear difference: the grid took from 0.3 to 0.4 ms with 0 to 64 of them, and the least with 64.
With the perspective, it took 0.23 ms where the orthographic camera took 0.37 ms.

As with the light of the ground, what counts is [how many lights reach the same place](../../Graphics.md#many-lights). In
the third line, each cell of the ground has 27 lights on average, and in the last one, which no game should have, 175.

### Capture

The same options always give the same image. The path must be a Windows one:

```bash
artifacts/prototype-effects/Prototype.Effects.exe --preset fog --capture "$(wslpath -w .)\\fog.png"
```
