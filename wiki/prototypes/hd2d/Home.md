# HD-2D showcase

`Prototype.Hd2d` is the Lantern Village: a small place in 3D where a character in pixel art walks among houses, light,
and shadows. It is where the capabilities of the other showcases meet.

![A village by day: houses around two streets that cross, a character in the middle, and two people at a fire](village.png)

## Run it

| Option             | Does                                                                  |
| ------------------ | --------------------------------------------------------------------- |
| `--light`          | Starts by `day` or by `night`                                         |
| `--rain`           | Starts with the rain `on` or `off`                                    |
| `--particles`      | How many particles are born, from 0 to 200, where 100 is normal       |
| `--effects`        | Effects of the image that start on: `all`, `none`, or a list          |
| `--bloom`, `--fog` | Strength of the glow and of the fog, from 0 to 200                    |
| `--pixels`         | Size of the pixels of the village: `window`, `half`, or `large`       |
| `--transparency`   | With `off`, the windows have no glass and the buildings never vanish  |
| `--panel`          | Starts with a page of the panel, `scene` or `effects`, or `off`       |
| `--camera`         | Sees the village with `orbit` or with `perspective`                   |
| `--turns`          | Starts with this many quarter turns of the camera                     |
| `--zoom`           | Starts closer by this many meters, or farther when it is negative     |
| `--place X,Z`      | Puts the character at a point where nothing is                        |
| `--facing`         | Makes the character look to this angle, in degrees, where 0 is to `Z` |
| `--walk X,Y`       | Walks to this side of the screen during a capture                     |
| `--size WxH`       | Size of the window or of the capture                                  |
| `--capture <file>` | Saves a frame to a PNG file instead of opening a window               |
| `--time`           | Moment of the capture, in milliseconds                                |
| `--benchmark 15`   | Measures for that many seconds and exits                              |

`W`, `A`, `S`, and `D` walk, `Q` and `E` turn the camera, and the wheel zooms. `L` goes from the day to the night, `R`
starts and stops the rain, `K` changes the camera, `Space` stops the time, `F1` shows the panel, and `Esc` closes.

With a controller, the left stick walks, the shoulders turn, the right stick zooms, and Start shows the panel.

The list of `--effects` has commas between `occlusion`, `bloom`, `fog`, `air`, `focus`, and `colors`. With `none`, the
village is seen as its drawings are.

Two captures with the same options show the same particles at the same places. A few pixels can differ by one level of a
color, because of the renderer: five captures of a night with rain differed in 47 pixels of two million at most. A
larger difference, or one in more than a few pixels, is a change.

## The drawings

They are made in Aseprite, with one palette, `Assets/village.gpl`, and 20 pixels are one meter in everything.
`Assets/export_images.sh` writes each image again from its `.aseprite` file.

They go to the GPU [in parts](../../Graphics.md#sending-images-in-parts), and so do the images of the models, while the
blocks of the loading screen go on falling.

- **Characters:** everyone has five views, which look to the right, and the other three directions are mirrors of them.
  The lantern of the character is in the middle of the backpack, so a mirror does not change its side.
- **Walk:** the legs follow the body. They are slower along a wall, and who pushes a wall stands.
- **Plants:** they turn to the camera, so they are as wide in every view. A test keeps them away from the walls. Trees
  of other sizes are other drawings, because a scale would change the size of their pixels. Each one has a tone that
  comes from its place.
- **Ground:** the grass repeats every eight meters. The streets are one image of the whole village, with a mask, so no
  part of them is the same as another.

## The village

A fence closes a square of 24 meters, with two streets that cross in the middle. `Village` says where each thing is, and
`Garden` has what grows. The trees out of the fence are always at the same places, and the taller they are, the farther
they stay, so that none hides who walks next to the fence.

`L` changes the sun, the lamps, the glass, and what shines on the altar.

## The effects of the image

`Looks` has the values of the [effects](../../Graphics.md#effects-of-the-image) by day and by night, with a clear sky
and with rain, and `ImageMix` says which ones are on. The rain goes from one look to the other together with the light.

- **Occlusion:** a little of shade where things touch, which keeps the drawings on the ground.
- **Bloom:** by night it is for the lamps, the fire, and the crystal. By day it is weaker, or the grass in the sun would
  shine too.
- **Fog:** it starts some meters after the character, so what is close keeps its colors. The rain brings it closer.
- **Light in the air:** a warm haze near the ground, which is stronger around the lamps by night.
- **Depth of field:** five meters before and after the character stay sharp, and the rest blurs little by little. This
  is why the altar is sharp from the fire and not from the crossing.
- **Colors:** warm by day, cold by night and with rain, with a little more of contrast.

![The village without effects, at the left, and with all of them, at the right](effects.png)

The fog and the focus are measured from the character, and follow the `Distance` of the camera in every frame, because
the zoom of the one with perspective changes it.

The program [prepares](../../Graphics.md#preparing-the-effects) all of them when it opens, also the ones that are off,
so turning one on creates no texture. Another size of the window or of the pixels still does.

**Large pixels** are three pixels wide in a window that is 1080 pixels tall. They do not follow the ones of the
drawings, so the stones and the grass shimmer while the camera moves: in a walk, about seven times more pixels change
between two frames than in the size of the window. Half of the size does not shimmer. It is here to compare, and the
village starts with the size of the window.

A house that vanishes keeps the [blur](../../Graphics.md#depth-of-field) of its own distance, and so does what is seen
through it. Where a blurred house vanishes in front of something sharp, its edges can look a little different.

## The particles

`Effects` has what the particles are like, and `VillageEffects` has the emitters. Every particle is a part of one
drawing, `Assets/Effects/effects.aseprite`, with 20 pixels in a meter like everything else. No particle grows or turns,
because its pixels would have another size.

- **Fire:** the flame is a drawing with eight frames and a mask, and not particles, so its edges are as hard as the ones
  of the characters. The embers are particles, and the light of the fire moves a little.
- **No particles:** with 0%, no emitter has particles, so there are no embers, smoke, rain, or lights around the altar.
  The flame, its light, and the crystal stay, because they are not particles, and the sky of the rain stays too. What is
  measured with 0% is the village without emitters, and not without the fire.
- **Smoke:** each puff lives and rises at its own pace, so none is as opaque as the one next to it. It grows by going
  through three emitters, one over the other, with larger drawings. The wind takes it away from the wall, because where
  a particle crosses a surface the edge is a straight line. A test follows it.
- **Rain:** the emitters follow the camera and spread as it sees more, so the screen always has as many drops. They are
  placed closer to the camera than its target, because what is high appears over what is behind it. The light of the day
  closes in about a second.
- **Altar:** its lights add to what is behind them, so they are weaker by day.

![The village at night, in the rain, lit by the lamps, the windows, and the fire](rain.png)

Smoke and glass are in order from both sides, also while the house vanishes: smoke in front of a window covers the
glass, and the glass covers the smoke behind it.

The particles touch nothing. A roof only hides the rain that falls inside of the house, so some of it can be seen while
the house vanishes.

## The panel

`F1` or Start shows it. It has two pages, `Scene`, with the light, the rain, the number of particles, and the camera,
and `Effects`, with the effects of the image. What a frame costs stays under both, to see what an effect takes when it
is turned off. Another number of particles creates every emitter again, and the new ones live their last seconds first,
so the fire never starts empty.

![The panel at the left of the village, with the effects, their strength, and the size of the pixels](panel.png)

While it is visible, it has the arrows, `Enter`, and the left stick, and the character stands still for who uses a
controller. `W`, `A`, `S`, and `D` still walk. The [stack of action maps](../../Input.md#maps) does this: the map of
the interface is over the one of the showcase, and only the one on top receives a stick that both use.

## The cameras

`VillageCamera` has an `OrbitCamera` and a [`PerspectiveCamera`](../../Engine.md#perspective), and shows one of them.
Both receive every command, so `K` changes the camera in the middle of a turn or of a zoom, and what is at the target
stays where it is. The rest of the village only knows an `ICamera`.

With perspective, what is close is larger than what is far, so the houses at the front take more of the screen, and the
pixels of the drawings no longer have one size.

![The same village with OrbitCamera, at the left, and with PerspectiveCamera, at the right](cameras.png)

## What hides the character

The cameras look down from a distance, so a house, the wall, or the arch can be in front of the character. `Occlusion`
sends four rays from the screen to the character, and what they cross vanishes down to 25% and comes back later, a
little farther than where it vanished. Each building has volumes that say what hides and obstacles that say what stops,
and the tests compare both with the triangles of its model, in the four views and with both cameras.

![A house that is almost transparent in front of the character, with the trees and the fence behind it in sight](hidden.png)

- **Shadow:** it becomes weaker with the opacity, so what is behind a house comes out of its shadow little by little.
- **Light:** the lamp inside of a house has no walls to stop it, so it becomes weaker with the opacity.
- **Plants** never vanish. They are placed so that a street has nobody covered for more than a second.

## The models

`Assets/Models/build_models.py` puts the images on the models. `village.blend` is only for looking at them, because the
script writes it again. With Blender 5.3 for Windows, this builds them:

```bash
models="$(wslpath -w src/prototype/Prototype.Hd2d/Assets/Models)"
"<path-to-blender>/blender.exe" --background --python-exit-code 1 --python "$models\\build_models.py" -- "$models"
```

A house is **one mesh with one image**, so no part of it is seen through another when it vanishes. The renderer only
repeats a whole image, and the plaster, the tiles, and the wood are parts of one. The script divides each face where its
part ends, and every piece shows the part again.

The **glass** is not in the mesh. The file has an empty node at each window, and the program draws a fixed billboard
there. A mesh of glass would write its depth and hide the smoke behind it, while billboards are drawn from the back to
the front with what is transparent.

What shines is in models of their own, `LampLight` and `Crystal`, whose tint changes from the day to the night.

## What it costs

`--benchmark` turns VSync off, hides the panel, ignores the player and the first 2 seconds, and measures. It starts at
the moment of `--time`, always with the same steps. It writes the time to prepare a frame on the CPU, the time between
frames, the managed memory that a frame takes, and the bytes that it sends to the GPU.

`./eng/measure.py village` measures the table below, at night and with rain, with a house that vanishes in front of the
character and the fire in sight. Each time is the median of three rounds on a Ryzen 5 5600G and a GeForce RTX 3060, as
in [How the times were measured](../../Graphics.md#how-the-times-were-measured).

| Village              | CPU, 1920 × 1080 | Frame, 1920 × 1080 | CPU, 3840 × 2160 | Frame, 3840 × 2160 |
| -------------------- | ---------------- | ------------------ | ---------------- | ------------------ |
| Everything           | 0.76 ms          | 5.03 ms            | 0.86 ms          | 15.45 ms           |
| Without transparency | 0.67 ms          | 5.04 ms            | 0.77 ms          | 15.66 ms           |
| Without particles    | 0.38 ms          | 4.67 ms            | 0.46 ms          | 14.18 ms           |
| Without effects      | 0.53 ms          | 2.36 ms            | 0.59 ms          | 5.54 ms            |
| None of them         | 0.19 ms          | 2.33 ms            | 0.23 ms          | 5.57 ms            |

- **Effects of the image** are most of the frame, and more of it with more pixels.
- **Particles:** the 2800 of this scene, almost all of them rain, take half of the time of the CPU.
- **Transparency:** one house and the glass take 0.1 ms of the CPU, and no time that is seen between frames.

The memory has three numbers, which are not added to each other:

- **Managed:** 2152 bytes in each frame, all of them for [the actions of the player](../../Input.md). The village, its
  particles, and the renderer take none.
- **Sent to the GPU:** 276 kB in each frame, and 93 kB without particles.
- **Of the GPU:** about 0.4 GB at 1920 × 1080 and 1.1 GB at 3840 × 2160, as Windows reports for the process. It is about
  the same in every row, because the program prepares all the effects when it opens.

What changes while the village runs was measured in a test build, with ten changes of each kind. The time is the one of
the longest frame of each change:

| Change              | Textures created | 1920 × 1080 | 3840 × 2160 |
| ------------------- | ---------------- | ----------- | ----------- |
| Nothing             | 0                | 6 ms        | 16 ms       |
| The camera          | 0                | 6 ms        | 16 ms       |
| All the effects     | 0                | 6 ms        | 16 ms       |
| To half or to large | 21               | 16 to 18 ms | 23 to 39 ms |
| Back to the window  | 20               | 20 to 21 ms | 47 to 50 ms |

Only another size of the pixels is noticed, as one longer frame.

## Modules

| Module                          | Used for                                                    |
| ------------------------------- | ----------------------------------------------------------- |
| [Animation](../../Animation.md) | The frames of the characters                                |
| [Assets](../../Assets.md)       | The images and the models                                   |
| [Core](../../Core.md)           | Rays that find what hides the character, fades, and signals |
| [Engine](../../Engine.md)       | The cameras, and the particles of a frame                   |
| [Graphics](../../Graphics.md)   | Everything on the screen                                    |
| [Input](../../Input.md)         | Walking, the camera, and the shortcuts                      |
| [Particles](../../Particles.md) | The fire, the smoke, the rain, and the altar                |
| [Hosting](../../Hosting.md)     | The window, the loading, and the frames                     |
| [UI](../../UI.md)               | The panel                                                   |
