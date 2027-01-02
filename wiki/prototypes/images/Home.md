# Images showcase

`Prototype.Images` shows characters, plants, and signs that are [images in a 3D scene](../../Graphics.md#billboards), with
its light and its shadows, and models that have images on them. The images are PNG files, drawn by a script that needs
only Python.

![People around a fire at night, with a tree, smoke, and two sheets of glass](together.png)

| Preset     | Shows                                                                  | Look at                                                                            |
| ---------- | ---------------------------------------------------------------------- | ---------------------------------------------------------------------------------- |
| `walk`     | Someone who walks around a wall                                        | The feet, which stay on the path from the four sides, and the wall that hides them |
| `facing`   | What stands, what is fixed, and what faces the camera                  | The signs, which turn with the scene, and the lines that lie on the ground         |
| `mask`     | A crossing of plants, blended at the left and with a mask at the right | The leaves, which are in front of the person and behind them only at the right     |
| `fade`     | Someone, plants, and a box that vanish together                        | The shapes, which stay the same while `O` and `P` change the opacity               |
| `filter`   | The same images with `Nearest` and `Linear`, on light and on dark      | The small parts, which never show the pink that is around them                     |
| `light`    | People inside and outside of shadows, and a lamp that moves            | The shadow of the post, which covers the same part of a person in every view       |
| `clips`    | A chest that opens `Once`, and the same one in a `Loop`                | The chest at the left, which waits open until the game starts it again             |
| `together` | Images among fire, smoke, and glass                                    | The order of all of them, from the four sides                                      |
| `many`     | 2000 plants                                                            | The time of a frame                                                                |
| `textures` | A floor, and a house and a fence with `Nearest` and with `Linear`      | The holes of the fences, which their shadows have too, while they vanish           |
| `prepared` | The same leaf, tree, and fence from a PNG, prepared, and in BC7        | The tree at the right, whose colors change while its shape stays                   |

![People in the shadow of a wall and of a post, with a lamp between them](light.png)

## What the game does

The framework draws an image where it is told to. The rest is in this showcase, as it would be in a game:

- **Which way someone looks:** `CreateTraveler` mirrors the image of who goes to the left of the screen, so it changes
  when the camera turns. A game with images of the front and of the back would choose one of them here.
- **Which frame:** the stage keeps the seconds and gives them to a `FrameClip`. The chest that opens once starts again
  because its seconds go back to zero.
- **Square pixels:** `Pictures.GetHeight` makes what stands taller, because the camera looks down. It does not change with
  the place on the screen, so with a [perspective](../../Graphics.md#facing) the pixels are square only at the center.
- **What is parallel to the screen:** the boards of `filter` are between the camera and the ground. With a perspective,
  `OnScreen` makes them smaller, and closer to the center, for them to look the same with both cameras.
- **How the shadow is seen:** the sun can be anywhere, but from behind the camera it puts the shadows behind the images.

![The same images with two filters, over a light and a dark board, and parts of one, four, and twelve pixels](filter.png)

![A floor of stones, and two houses with fences, one with large pixels and the other with soft ones](textures.png)

`K` goes from one [camera](../../Engine.md#camera) to the other, with the same target, turn, and zoom.

![The fire and the houses with OrbitCamera, at the left, and with PerspectiveCamera, at the right](cameras.png)

## Prepared textures

`prepared` shows the same three images in three columns: from a PNG file, [prepared](../../Graphics.md#textures-prepared-before)
without compression, and in BC7. The first two are alike. In the third one the leaf, which is large and smooth, looks the
same, while the tree, where each pixel has a strong color, loses its dark outline in some places. Its shape and its shadow
stay. That is why pixel art is better without compression.

![A leaf, a tree, and a fence, from a PNG at the left, prepared at the center, and in BC7 at the right](prepared.png)

`prepare_textures.py` prepares them, and has a small compressor for BC7 that is only an example: it uses two of the eight
modes of the format and is slow. A game would use a tool made for that. The files in `Assets/Prepared` belong to this
showcase, and have 16 bytes before the texture:

| Bytes | Has                                   |
| ----- | ------------------------------------- |
| 4     | The letters `PTX1`                    |
| 4     | Width in pixels, from the lowest byte |
| 4     | Height in pixels                      |
| 4     | 0 for RGBA8, or 1 for BC7             |

The program asks the graphics card before it reads the files of the third column, and reads the ones without compression
when the answer is no. `--texture rgba8` shows that case.

## The models

The floor of `textures` is made in code: one rectangle that repeats an image of 16 × 16 pixels 12 times on each side. The
houses and the fences come from Blender. Every face of a house shows a part of the same image, and each part has [one more pixel around it](../../Graphics.md#textures). What
belongs to no part is pink, which should never appear.

`build_images.py` draws the images of `Assets/Models`, and `build_models.py` puts them on the models. `models.blend` is
there to look at the result, and `models.glb` is what the program loads, with the images inside. From WSL, with
Blender 5.3 for Windows, this builds them again:

```bash
models="$(wslpath -w src/prototype/Prototype.Images/Assets/Models)"
"<path-to-blender>/blender.exe" --background --python-exit-code 1 --python "$models\\build_models.py" -- "$models"
```

| Shape                  | Has                                                                     |
| ---------------------- | ----------------------------------------------------------------------- |
| `House`, `SmoothHouse` | Walls, a roof, and its edges, from one image                            |
| `Fence`, `SmoothFence` | One face for each side, and a mask of 0.5. The image repeats along them |

## Where each thing is

| To learn how to                                             | Read                                                    |
| ----------------------------------------------------------- | ------------------------------------------------------- |
| Load an image with a filter                                 | `Load` in `ImagesGame.cs`, and `Files` in `Pictures.cs` |
| Divide an image and describe its clips                      | `Pictures.cs`                                           |
| Choose a format and read a texture prepared before          | `ReadTextures` in `ImagesGame.cs`, and `TextureFile.cs` |
| Prepare the colors of a texture                             | `prepare` in `prepare_textures.py`                      |
| Make something stand on the ground, with light and a shadow | `Stand` in `ImageStage.cs`                              |
| Put an image on a wall, or on the ground                    | `AddFacing` in `ImageStage.cs`                          |
| Move someone and choose the frame                           | `AddWalk` in `ImageStage.cs`                            |
| Mirror an image                                             | `Mirror` in `Pictures.cs`                               |
| Mix images with particles                                   | `AddTogether` in `ImageStage.cs`                        |
| Send a model with its images                                | `SendMeshes` in `ImagesGame.cs`                         |
| Put an image on a mesh made in code                         | `CreateFloor` in `Shapes.cs`                            |
| Give a filter and a mask to a material of Blender           | `material` in `build_models.py`                         |
| Test that the feet of every frame touch the ground          | `PicturesTests.cs` in the tests                         |

## Modules

| Module                          | Used for                                                |
| ------------------------------- | ------------------------------------------------------- |
| [Graphics](../../Graphics.md)   | The billboards, the filters, the light, and the capture |
| [Animation](../../Animation.md) | The parts of each image, and the clips                  |
| [Assets](../../Assets.md)       | The PNG files, the models, and the meshes made in code  |
| [Engine](../../Engine.md)       | The cameras, and the extraction of the particles        |
| [Particles](../../Particles.md) | The fire and the smoke                                  |
| [Core](../../Core.md)           | Linear colors                                           |
| [Hosting](../../Hosting.md)     | The window, the loading, and the frames                 |
| [Input](../../Input.md)         | The commands below                                      |

## Running

The showcase is a Windows program. From WSL, this publishes and opens it:

```bash
./eng/run-showcase.sh images --preset together --light night
```

| Command                                                        | Keyboard    |
| -------------------------------------------------------------- | ----------- |
| Walk, facing, mask, fade, filter, light, clips, together, many | `1` to `9`  |
| Textures                                                       | `0`         |
| Prepared                                                       | `T`         |
| Day or night                                                   | `L`         |
| Move the sun or the moon around, and up and down               | Arrows      |
| Less or more opacity                                           | `O`, `P`    |
| Turn the camera                                                | `Q`, `E`    |
| Zoom                                                           | Mouse wheel |
| Change the camera                                              | `K`         |
| Stop and resume the time                                       | `Space`     |
| Close                                                          | `Escape`    |

## Options

Every option is a name followed by a value. An unknown option or an invalid value shows what was expected and ends the
program with exit code 1.

| Option                 | Default    | Effect                                                                                     |
| ---------------------- | ---------- | ------------------------------------------------------------------------------------------ |
| `--preset light`       | `walk`     | What to start with, from the first table                                                   |
| `--light night`        | `day`      | `day` or `night`                                                                           |
| `--sun 90x20`          | `335x42`   | Degrees of the sun around the scene, from +Z to +X, and above the ground, from 5 to 90     |
| `--opacity 0.5`        | `1`        | Opacity of the images with a mask and of the models, from 0 to 1                           |
| `--cost mask`          | `shadow`   | What the plants of `many` have: `plain`, `mask`, `light`, or `shadow`                      |
| `--texture rgba8`      | `bc7`      | Format of the third column of `prepared`: `rgba8` or `bc7`                                 |
| `--camera perspective` | `orbit`    | `orbit` or `perspective`                                                                   |
| `--turns 1`            | `0`        | How many 90° turns the camera starts with                                                  |
| `--zoom -3`            | `0`        | Meters that the camera starts zoomed in, or out when negative, from the zoom of the preset |
| `--size 1920x1080`     | `1600x900` | Size of the window or of the capture                                                       |
| `--capture file.png`   |            | Saves one frame and exits                                                                  |
| `--time 700`           | `3000`     | Milliseconds since the start that the capture shows                                        |
| `--benchmark 15`       |            | Measures for that many seconds and exits                                                   |

### Capture

A capture advances the time in steps of 1/60 of a second, so the same options always give the same image:

```bash
artifacts/prototype-images/Prototype.Images.exe --preset light --capture "$(wslpath -w .)\\light.png"
```

### Benchmark

`--benchmark` turns VSync off, ignores the first 2 seconds, and measures the time to fill the frame, to order what is
transparent, to prepare the frame in the renderer, and between frames. `--cost` adds one thing at a time to the plants of
`many`, so the difference between two of them is the cost of that thing.

With 2000 plants on a Ryzen 5 5600G and a GeForce RTX 3060, at 1600 × 900, the 50th percentile
[was](../../Graphics.md#how-the-times-were-measured):

| `--cost` | Adds                                | Preparing the frame | Time between frames |
| -------- | ----------------------------------- | ------------------- | ------------------- |
| `plain`  | Only the image, as a particle       | 0.15 ms             | 1.34 ms             |
| `mask`   | They stand, and have a mask         | 0.14 ms             | 1.50 ms             |
| `light`  | The sun, its shadows, and the lamps | 0.18 ms             | 1.92 ms             |
| `shadow` | A shadow of each one                | 0.20 ms             | 2.19 ms             |

What has a mask needs no order, so preparing it takes a little less. All of the plants are one draw in each pass: the
scene, the ambient occlusion, and the shadows. Nothing is allocated in a frame.

## Making the images again

`build_images.py` draws every image of `Assets`, prepares three of them for `Assets/Prepared`, and uses nothing but the standard library of Python. The people are written
in it as letters, one for each color:

```bash
python3 src/prototype/Prototype.Images/Assets/build_images.py
```
