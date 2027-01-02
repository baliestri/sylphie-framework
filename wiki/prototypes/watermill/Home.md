# Watermill showcase

`Prototype.Watermill` is one shot of a mill next to a stream, with characters in pixel art, made to find how far the
renderer goes with a cinematic look. Everything serves the shot: the light, the haze, the blur, and what is out of the
screen. The [HD-2D showcase](../hd2d/Home.md) is the other side of this, a place to walk in with cameras that turn.

![A mill in the shade of a forest, with a beam of sun in front of its door and four people on the path](shot.png)

## Run it

| Option             | Does                                                                             |
| ------------------ | -------------------------------------------------------------------------------- |
| `--camera`         | Sees the mill with `perspective` or `orthographic`                               |
| `--target X,Y,Z`   | Point at the center of the screen                                                |
| `--yaw`            | Degrees around the target, from -360 to 360                                      |
| `--elevation`      | Degrees over the ground, from 10 to 80, 19 without the option                    |
| `--fov`            | Degrees from the bottom to the top of the screen, from 10 to 60, 22 without it   |
| `--height`         | Meters from the bottom to the top of the screen, at the target, 7 to 16, 14      |
| `--sun A,E`        | Where the sun is: degrees from `Z` to `X`, and over the ground                   |
| `--sunlight`       | Strength of the sun                                                              |
| `--ambient`        | Strength of the light of the sky                                                 |
| `--air`            | Density of the air, which shows the rays                                         |
| `--beam`           | Density of the air in front of the door, at its center                           |
| `--focus R,S`      | Meters that are sharp to each side of the focus, and how fast the blur grows     |
| `--focus-offset`   | Meters from the target to the focus, away from the camera                        |
| `--bloom T,S`      | Where the glow starts, and its strength                                          |
| `--exposure`       | Exposure of the image                                                            |
| `--effects`        | Effects that are on: `none`, or a list                                           |
| `--canopy`         | With `off`, the trees that are out of the screen cast no shadows                 |
| `--water`          | With `off`, the stream has no reflections, no lines of light, and no drops       |
| `--motes`          | With `off`, there is no dust                                                     |
| `--images <dir>`   | Shows the models with the images of a directory, such as ones of another density |
| `--size WxH`       | Size of the window or of the capture                                             |
| `--capture <file>` | Saves a frame to a PNG file instead of opening a window                          |
| `--time`           | Moment of the capture, in seconds                                                |

`←` and `→` move the camera up to 5 meters to each side, and the wheel changes the zoom. `1` to `6` turn occlusion,
bloom, fog, air, focus, and colors on and off. `C` changes the camera, `T` removes the trees out of the screen, `M` the
dust, and `R` the water. `Esc` closes.

The list of `--effects` has commas between `occlusion`, `bloom`, `fog`, `air`, `focus`, and `colors`.

## The shot

The [cameras](../../Engine.md#camera) start in front of the mill. A narrow perspective keeps the pillars straight and
still makes what is far smaller. Both cameras see the same meters at the target, so `C` compares the perspective. It also
changes the edges of the shadows a little, because only the perspective has a closer farthest plane.

![The shot with the orthographic camera, at the left, and with perspective, at the right](cameras.png)

## The light

Most of the picture is in the shade, and the sun reaches a few places. `Canopy` puts leaves out of the screen, along the
rays of the sun, and leaves holes in them over what matters: who is on the path, the front of the mill, and the wheel.
The shadow map does the rest, because the [light in the air](../../Graphics.md#light-in-the-air) reads it too, and the
rays come from the same holes.

![The shot without the leaves out of the screen, at the left, and with them, at the right](canopy.png)

The air of the whole scene is thin, so that what is in the shade stays dark. A [patch of
air](../../Graphics.md#air-in-some-places) in front of the door, which is five times denser at its center, shows the beam
there. `--beam 0 --air 0.004` is the same picture with one density for everything.

The leaves [only cast shadows](../../Graphics.md#shadows-of-what-is-not-drawn), so they can be between the camera and the
mill. They stay in the same place for every shot, over the tallest tree, and the light does not move with the camera.
In a shot at 1920 × 1080, they take about 0.55 ms of the 6.3 ms of a frame, with the computer of [the other
times](../../Graphics.md#how-the-times-were-measured).

## The water

The stream has no surface. `Water` builds what is around it again, upside down and darker, under the ground, and leaves
the bed open. Lines of light and of shade float over it, as flat [billboards](../../Graphics.md#billboards), and drops
fall from the wheel.

- **Light:** the sun is over the mirrored shapes, so it cannot light them. The program calculates the light of each
  corner once and gives it to them as emission. The sun of a reflection does not move.
- **Limits:** the reflection does not bend with the water, has the same strength from every angle, and does not show the
  characters or the drops. It also draws those shapes twice.

## The models

`Assets/paint_images.py` paints the images and `Assets/build_models.py` puts them on the models. Both take the ground
from `Assets/land.py`. The `.blend` file is only for looking at the models, because the script writes it again. With
[uv](https://docs.astral.sh/uv/) and Blender 5.3 for Windows, this builds everything:

```bash
uv run src/prototype/Prototype.Watermill/Assets/paint_images.py
assets="$(wslpath -w src/prototype/Prototype.Watermill/Assets)"
"<path-to-blender>/blender.exe" --background --python-exit-code 1 --python "$assets\\build_models.py" -- "$assets"
```

- **Density:** the place has 32 pixels in each meter and the characters have 24. With 20, the boards and the stones lose
  their shape, and with 64 they are too fine next to the characters. The images are measured in meters, so
  `paint_images.py --density 64 --output <dir>` and `--images <dir>` show another one.
- **Shapes:** each board, tile, and stone of the mill is a shape of its own, so the light and the shadows find its edges.
- **Shade:** the script darkens the corners in the [colors of the vertices](../../Assets.md#colors). Some colors are
  above 1, which a file cannot have, so it has half of each one and the tint of the instances doubles them. In another
  program, the model looks dark.
- **Glow:** the glass and the lantern have materials of their own, with emission.

## Modules

| Module                        | Used for                                |
| ----------------------------- | --------------------------------------- |
| [Assets](../../Assets.md)     | The images and the models               |
| [Engine](../../Engine.md)     | The cameras                             |
| [Graphics](../../Graphics.md) | Everything on the screen                |
| [Input](../../Input.md)       | The keys that turn things on and off    |
| [Hosting](../../Hosting.md)   | The window, the loading, and the frames |
