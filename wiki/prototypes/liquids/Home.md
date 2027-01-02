# Liquids showcase

`Prototype.Liquids` shows [liquids](../../Graphics.md#liquids): a pond that can be calm or turbulent, a river that falls
from a rock, six materials, and surfaces that meet in every way that they can. The ground, the shapes, and the images
are made in code. Its only file is the font of the panel.

![A pond with a pier, birds, and reeds, and with a wall and a crate that are transparent](pond.png)

| Preset      | Shows                                                                        | Look at                                                                                                                     |
| ----------- | ---------------------------------------------------------------------------- | --------------------------------------------------------------------------------------------------------------------------- |
| `pond`      | Water over sand, with things that stand in it                                | The posts and the legs of the birds, which vanish with the depth, and the foam around them                                  |
| `materials` | Clear water, water, murky water, mud, lava, and lava with an image           | The same bird and the same board in each one, and the cracks, which are bright only where the image is                      |
| `overlap`   | Water of two colors, and mud, in four ways to meet                           | The surfaces in the same plane, where the blue one stays over the green one from every side and zoom                        |
| `river`     | Water that runs down a slope with a curve, and falls from a rock into a pool | The edge and the foot of the fall, where the foam goes from one mesh to the other, and the foam that stays around the rocks |

![Clear water, water, murky water, mud, lava, and lava with an image, at night](materials.png)

![Surfaces that cross, that are in the same plane, that share an edge, and one over the other](overlap.png)

![A river with a curve, which falls from a rock into a pool](river.png)

## What to try

- **`R`** makes the pond and the river calm, windy, or turbulent.
- **`G`** stops the river little by little, and lets it run again. `River speed`, the last value of the panel, changes
  how fast it is. The foam and the drops never jump, and there are fewer drops when it is slow.
- **The arrows** choose a value of the water and change it, with the panel at the bottom left. `Pixels per meter` at 20
  makes the foam look like pixel art.
- **`N`** turns the day into night. The moon and the lamps are only seen on the water from some sides, so turn the camera
  with `Q` and `E`, and change it with `K`. The low one shows how far `Shine` goes without a reflection of the scene.
- **`L`** takes the liquids away, and shows what is under them.
- **`O` and `P`** make the wall and the crates vanish. The water stays the same behind them. The part of a crate that is
  under the surface [is not seen](../../Graphics.md#liquids) as soon as it is transparent, and the one at the bottom is
  only under it.
- **`F`** turns on the air, the depth of field, and both, which the water also has.
- **`Q`, `E`, and the wheel** move the edges of what is in front of the water, which have no light line around them.

## Where each thing is

| To learn how to                                              | Read                                          |
| ------------------------------------------------------------ | --------------------------------------------- |
| Describe calm, windy, and turbulent water                    | `Create` in `WaterMix.cs`                     |
| Describe mud, lava, and lava with an image                   | `_materials` in `LiquidStage.cs`              |
| Give the time to the liquids                                 | `Fill` in `LiquidStage.cs`                    |
| Put a surface over a ground                                  | `AddPond` in `LiquidStage.cs`                 |
| Make the mesh of a river with a curve and a fall             | `CreateWater` in `RiverShapes.cs`             |
| Change the speed of a river without a jump                   | `Update` in `RiverFlow.cs`                    |
| Make the parts of a river the same water, with a thin fall   | `River` in `LiquidStage.cs`                   |
| Give a fall drops that depend on the speed                   | `RiverSpray.cs`                               |
| Make a ground with a place for the water                     | `GetHeight` and `CreateGround` in `Shapes.cs` |
| Make a surface with its coordinates in meters                | `CreateSurface` in `Shapes.cs`                |
| Draw an image that repeats itself, in code                   | `CreateCrust` in `Shapes.cs`                  |
| Prepare the liquids for each effect that the player turns on | `Load` in `LiquidsGame.cs`                    |

## Modules

| Module                          | Used for                                          |
| ------------------------------- | ------------------------------------------------- |
| [Graphics](../../Graphics.md)   | The liquids, the images, the effects, and capture |
| [Engine](../../Engine.md)       | The cameras                                       |
| [Assets](../../Assets.md)       | The meshes and the images made in code, the font  |
| [Core](../../Core.md)           | Linear colors                                     |
| [Particles](../../Particles.md) | The drops of the fall                             |
| [Hosting](../../Hosting.md)     | The window, the loading, and the frames           |
| [Input](../../Input.md)         | The keys below                                    |
| [UI](../../UI.md)               | The panel                                         |

## Running

The showcase is a Windows program. From WSL, this publishes and opens it:

```bash
./eng/run-showcase.sh liquids --preset overlap
```

| Key             | Does                                                  |
| --------------- | ----------------------------------------------------- |
| `1` to `4`      | Pond, materials, overlap, river                       |
| `N`             | Day and night                                         |
| `R`             | Calm, windy, or turbulent water                       |
| `G`             | Stop the river, and let it run again                  |
| `Up`, `Down`    | Choose a value of the water                           |
| `Left`, `Right` | Change it                                             |
| `H`             | Hide or show the values                               |
| `L`             | With or without the liquids                           |
| `F`             | Without effects, the air, the depth of field, or both |
| `C`             | With or without dark corners                          |
| `O`, `P`        | Less or more opacity                                  |
| `Q`, `E`        | Turn the camera                                       |
| Wheel           | Zoom                                                  |
| `K`             | Change the camera                                     |
| `Space`         | Stop and resume the time                              |
| `Escape`        | Close                                                 |

## Options

Every option is a name followed by a value. An unknown option or an invalid value shows what was expected and ends the
program with exit code 1.

| Option               | Default    | Effect                                                                              |
| -------------------- | ---------- | ----------------------------------------------------------------------------------- |
| `--preset overlap`   | `pond`     | What to start with, from the first table                                            |
| `--liquids off`      | `on`       | `on` or `off`                                                                       |
| `--light night`      | `day`      | `day` or `night`                                                                    |
| `--look calm`        | `windy`    | Water of the pond and of the river: `calm`, `windy`, or `turbulent`                 |
| `--clarity 1.5`      |            | [Clarity](../../Graphics.md#liquids) in place of the one of the look, up to 100     |
| `--foam 0.2`         |            | Foam in place of the one of the look, up to 100                                     |
| `--roughness 1`      |            | Roughness of the foam, from 0 to 1                                                  |
| `--crests 0.5`       |            | Crests, from 0 to 1                                                                 |
| `--ripples 0`        |            | Ripples, from 0 to 1                                                                |
| `--shine 2`          |            | Shine, up to 100                                                                    |
| `--pixels 20`        | `0`        | Pixels per meter, up to 1000                                                        |
| `--speed 2`          | `1`        | Meters per second of the river, up to 100                                           |
| `--shift 500`        | `0`        | Meters that the river already went at the start, up to 1,000,000,000 to either side |
| `--effects all`      | `none`     | `none`, `air`, `focus`, or `all`                                                    |
| `--occlusion off`    | `on`       | `on` or `off`                                                                       |
| `--opacity 0.5`      | `1`        | Opacity of the wall and of the crates, from 0 to 1                                  |
| `--resolution 0.5`   | `1`        | Part of the window, from 0.1 to 1, at which the scene is drawn                      |
| `--camera low`       | `orbit`    | `orbit`, `perspective`, or `low`                                                    |
| `--turns 1`          | `0`        | How many 90° turns the camera starts with                                           |
| `--zoom -3`          | `2`        | Meters that the camera starts zoomed in, or out when negative                       |
| `--size 1920x1080`   | `1600x900` | Size of the window or of the capture                                                |
| `--capture file.png` |            | Saves one frame and exits                                                           |
| `--time 700`         | `0`        | Milliseconds since the start that the capture shows                                 |
| `--benchmark 15`     |            | Measures the time between frames, and the memory of each one, for that many seconds |

### Capture

The same options always give the same image, so it is possible to compare the renderer before and after a change. The
path must be a Windows one:

```bash
artifacts/prototype-liquids/Prototype.Liquids.exe --preset overlap --capture "$(wslpath -w .)\\overlap.png"
```

### Benchmark

`--benchmark` turns VSync off, ignores the first 2 seconds, and then measures. With `--zoom 6`, the water of `pond`
covers half of the screen, and the one of `river` covers a third. What it costs is in the [page of the
module](../../Graphics.md#what-liquids-cost).
