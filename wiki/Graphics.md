# Graphics

`Hecate.Graphics` draws a frame with Direct3D 12, through SDL GPU. A frame is plain data that says what to show, and
the renderer decides how, so building one needs no GPU.

## Example

This complete `Program.cs` draws one triangle lit by a lamp and saves it as a PNG file:

```csharp
using System;
using System.IO;
using System.Numerics;
using Hecate.Assets;
using Hecate.Core;
using Hecate.Graphics;
using Hecate.Platform;

using var window = new SdlWindow(640, 360, "Capture");
using var device = new GpuDevice(window);
using var renderer = new SceneRenderer(device, Path.Combine(AppContext.BaseDirectory, "Shaders"));

var white = new Vector4(1, 1, 1, 0); // W of a vertex is emission, or the foam of a liquid.
var triangle = renderer.AddMesh(new MeshData("Triangle", [
  new MeshVertex(new Vector3(-1, -1, 0), Vector3.UnitZ, white),
  new MeshVertex(new Vector3(1, -1, 0), Vector3.UnitZ, white),
  new MeshVertex(new Vector3(0, 1, 0), Vector3.UnitZ, white)
], [0, 1, 2]));

var frame = new RenderFrame {
  View = Matrix4x4.CreateLookAt(new Vector3(0, 0, 5), Vector3.Zero, Vector3.UnitY),
  Projection = Matrix4x4.CreateOrthographic(16f / 9 * 3, 3, 0.1f, 10)
};
frame.AddInstance(triangle, new MeshInstance(Matrix4x4.Identity, LinearColor.FromRgb(0x5FD9B4)));
frame.AddLight(new PointLight(new Vector3(0, 0, 1), 4, new Vector3(3, 2, 1)));
renderer.Capture(frame, 640, 360, "triangle.png");
Console.WriteLine(File.Exists("triangle.png")); // True
```

## Device and renderer

- `GpuDevice` belongs to one window and `SceneRenderer` to one device. See the
  [order of disposal](Platform.md#rules-of-use).
- The renderer takes the directory of the compiled shaders. They are built from HLSL by `dxc` together with the project
  and copied to `Shaders`, next to the executable.
- `SetVerticalSync(false)` draws as fast as possible, for measurements. VSync is on by default.
- A debug build of the module turns on the validation of Direct3D 12.

### What a game sends

`IGraphicsResources` is the part of `SceneRenderer` that sends, prepares, and removes meshes, images, and color tables,
and says which formats the graphics card reads. It does not draw. [Hosting](Hosting.md) gives it to a game, and code that
only knows it can be tested with one that has no graphics card. Its uploads are `IUpload<T>`, which `MeshUpload` and
`ImageUpload` implement.

### Creating them behind a loading screen

The constructors return only when everything exists, and the window shows nothing until then. `GpuDevice.Begin` and
`SceneRenderer.Begin` do the same work while the window goes on:

```csharp
using var window = new SdlWindow(1280, 720, "Game", isHidden: true);
using var deviceSetup = GpuDevice.Begin(window); // Works in another thread.
window.ShowPicture(pixels, width, height);
window.Show();
while (!deviceSetup.IsReady) { ShowNextPicture(); }

using var device = deviceSetup.Complete();
using var setup = SceneRenderer.Begin(device, shaders);
setup.SetOverlayImage(image);
do { setup.RenderOverlay(ComposeFrame(setup.Progress)); } while (setup.Advance(TimeSpan.FromMilliseconds(12)));

using var renderer = setup.Complete();
```

- Before the device, the window shows [pictures](Platform.md#pictures-without-a-graphics-card), which need no graphics
  card.
- `Advance` creates parts of the renderer until the time passes, and at least one. A part cannot be divided, so some
  calls take longer, mainly the first time that a computer runs the program.
- `RenderOverlay` draws only the overlay, over black. `SceneRenderer` has it too, for what is loaded after the renderer.
- `Complete` of the device waits if it is not ready, and throws what went wrong. The one of the renderer throws
  `InvalidOperationException` while there is something left.
- Disposing of either before `Complete` releases what it created.

[Measured](#how-the-times-were-measured) on an RTX 3060, the device takes 0.6 to 0.75 s, and the renderer 0.4 to 0.5 s,
or up to 1.9 s the first time, when the driver has not stored its pipelines yet.

## Meshes

- `AddMesh` sends a mesh to the GPU at once and returns the `MeshId` used in frames. It suits a few meshes at the start
  of a program; [sending in parts](#sending-in-parts) suits the others.
- `RemoveMesh` releases a mesh, even right after a frame that uses it. The meshes that are left are released with the
  renderer.
- The number of a `MeshId` never comes back. A frame with a mesh that was removed throws `ArgumentException` in `Render`
  and in `Capture`, before anything is drawn, and so does removing it again. Destroy the entities that use a mesh before
  removing it.
- Triangles are visible from the side where their vertices run counterclockwise, as in glTF.
- A mesh without vertices or indices throws `ArgumentException`.

### Textures

A mesh shows one image, which its vertices divide with `TextureCoordinate`. Send the images of a
[model](Assets.md#textures) first, and give them with the meshes:

```csharp
var images = model.Images.Select(renderer.AddImage).ToArray(); // In the order of the model.
using var upload = renderer.BeginUpload(model.Meshes, images);
```

A mesh made in code takes its image directly, with `renderer.AddMesh(mesh, image)`, whatever its `MeshData.Image` is. A
mesh with an `Image` that is sent without images throws `ArgumentException`.

- The color of the image multiplies the ones of the vertices and of the tint. Light, shadows, fog, and every other effect
  are the same as without an image.
- The image repeats outside of 0 to 1, so a floor can be one rectangle, with coordinates of 12 for 12 repetitions.
- `MeshData.AlphaCutoff` is a mask: what has less alpha is a hole, also in the shadow and in the ambient occlusion. A hole
  has no smooth edge. With null or 0, the whole mesh appears, and its shadow does not read the image.
- The opacity of the instance does not change the mask, so holes keep their shape while the object vanishes.
- An image of [`AddImage`](#images) suits meshes and billboards. A `ModelImage` brings its own filter.
- The images belong to the game. A frame with a mesh whose image was removed throws `ArgumentException`, but the mesh can
  still be removed. If an image is removed during an upload, `Complete` throws `InvalidOperationException`.
- Instances of the same mesh are drawn together, as without an image.

**Several parts in one image:** put one more pixel around each part, equal to the one at its edge, with both filters.
Without it, the pixels at the edge of a triangle can show the part next to it. The faces of a mesh do not have the
protection that [`Source`](#images) gives to billboards, because they repeat.

### Sending in parts

`BeginUpload` returns a `MeshUpload`, which sends many meshes without stopping a frame. It accepts
[images](#textures) too:

```csharp
using var upload = renderer.BeginUpload(model.Meshes);
while (upload.Advance()) { DrawFrame(upload.Progress); } // One part in each frame.

var meshes = upload.Complete(); // In the same order.
```

- Each call to `Advance` sends at most 4 MB, or what `bytesPerFrame` says, and divides a mesh that is larger than that.
- It also starts at most 8 buffers, which is 4 meshes, because creating one takes time whatever its size. A game that
  only shows a loading screen can call `Advance` more than once in a frame.
- `Complete` gives the meshes to the renderer. From then on, the game is who removes them.
- Disposing of an upload before `Complete` releases what it sent.

[Measured](#how-the-times-were-measured) on an RTX 3060, a mesh with 1 million vertices takes 18 calls: 0.5 ms in most
of them, and 2.8 ms in the one that creates its buffer. A thousand small meshes take 250 calls of 2 ms, and of up to
3.3 ms.

The first upload of a program takes longer, because .NET prepares code when it runs for the first time. In the
[scene showcase](prototypes/scene/Home.md), the longest frame while the first scene loads takes about 56 ms. In
the ones after it, that is 3.4 ms, and 4.9 ms at most in 200 loads.

## Frames

`RenderFrame` is made to be reused: `Clear` empties the instances, the billboards, the liquids, the lights, and the overlay, and keeps the memory,
the matrices, the colors, and the effects. It only forgets the meshes that the last frame did not draw.

| Member                             | Meaning                                                                                          |
| ---------------------------------- | ------------------------------------------------------------------------------------------------ |
| `View`, `Projection`               | The camera; the [cameras](Engine.md#camera) provide both                                         |
| `AddInstance`                      | One copy of a mesh, with its matrix and a tint: a color and an [opacity](#transparency)          |
| `AddCaster`                        | A mesh that [only casts its shadow](#shadows-of-what-is-not-drawn), with its matrix              |
| `AddAirPatch`                      | Air in [one place](#air-in-some-places), such as for a beam in front of a door                   |
| `AddLight`                         | A point light with a position, a radius, and a color; at most 256                                |
| `SunDirection`, `SunColor`         | The sun; the direction is a unit vector from the scene **to** the sun                            |
| `AmbientSky`, `AmbientGround`      | Light that comes from above and from below, everywhere                                           |
| `AddBillboard`                     | A rectangle with an [image](#billboards), such as a character or a particle                      |
| `AddLiquid`                        | The surface of a [liquid](#liquids), such as water or mud                                        |
| `AddOverlay`                       | A rectangle over the scene; [UI](UI.md) produces them                                            |
| `AmbientOcclusion`, `Bloom`, `Fog` | [Effects of the image](#effects-of-the-image)                                                    |
| `DepthOfField`, `ColorGrading`     | [Depth of field](#depth-of-field) and [color grading](#color-grading), also effects of the image |
| `ColorLookup`                      | [Color tables](#color-tables) that change the colors of the finished scene                       |
| `Air`                              | [Air](#light-in-the-air) that shows the light that crosses it                                    |
| `Resolution`                       | [Size](#resolution-of-the-scene) at which the scene is drawn, before it is stretched             |

Every rectangle of the overlay shows a part of one image, which `SceneRenderer.SetOverlayImage` receives as an
[`ImageData`](Assets.md#images). Its color multiplies the one of the image, and nothing is drawn outside its clip area.
It can also go from one color to another, have a radius for each corner, and be only an outline or a shadow. Gradients
and shadows receive a fixed noise of up to half a level of 255, without which they would show bands. With a `Range`, the
image has the distances to a shape, and the rectangle draws an outline or a shadow around it, in one color.

`AddOverlay` also takes an `OverlayCut`, for what only a few rectangles have: a shape and a part of a turn outside which
nothing is drawn, a slant, and how much color is left. Equal ones in sequence are sent once, and a frame has at most 65,535
different ones. Without any, the frame uses a shader that does not read them, which is faster.

- Opaque instances of the same mesh are drawn together, whatever the order in which they were added.
- Colors of lights can go above 1.
- A light has no effect from its radius on. Only the sun casts shadows, so a lamp next to a wall also lights the ground
  on the other side.

### Many lights

A frame accepts `RenderFrame.MAXIMUM_LIGHTS` point lights, which is 256, and one more throws
`InvalidOperationException`. What they cost depends on how many reach the same place, not on how many there are:

- The renderer divides the ground into square cells, and each part of the scene calculates only the lights whose radius
  reaches its cell. A smaller radius is what makes a light cheaper.
- A cell has 1 meter on each side while the lights are within about 30 meters. There are at most 32 × 32 cells, so they
  grow when the lights are more spread.
- The height does not count. Lights on several floors of a building, one over the other, are all calculated in each of
  the floors.

### Transparency

The W of the tint of an instance is its opacity. It makes a solid object vanish little by little, such as a wall that
hides the scene, or shows the ghost of something that is being placed:

```csharp
var ghost = LinearColor.FromRgb(0x5FD9B4) with { W = 0.4f };
frame.AddInstance(mesh, new MeshInstance(place, ghost));
```

| W                    | Result          |
| -------------------- | --------------- |
| 1 or more            | Opaque          |
| Between 0 and 1      | Transparent     |
| 0 or less, and `NaN` | Does not appear |

What is transparent is drawn after everything opaque, from the farthest to the closest:

- **Itself:** only the closest surface of the instance appears. A piece of furniture that vanishes does not show what it
  has inside, and a model made of several instances shows each one through the others.
- **Order:** the distance is the one of the center of the box around the instance, in the direction that the camera
  looks. Equal distances follow the number of the mesh, and then the order in which the instances were added.
- **Light:** it receives light and shadows as if it were opaque. Emission vanishes with the color, and the glow around
  it before that, because bloom only takes what is bright enough.
- **Shadow and ambient occlusion:** both get weaker together with the opacity, in 25 and in 16 steps. In a slow change
  the steps of a dark shadow can be noticed. Where the shadows of two transparent instances meet, they do not add up.
- **Opacity of 0:** the instance casts no shadow, but still counts for [the area with
  shadows](#the-area-with-shadows) while it is in the frame, so that the other shadows stay as they are. Do not add
  what will not come back.

The order is of whole instances, which has limits:

- Where two transparent instances cross, one can hide the other instead of showing it.
- The center of something large, or much larger than what is next to it, can be farther than the part that is seen. What
  should appear through it is hidden.

The final color is multiplied by the opacity once, in linear space, at the end of the shader, and is blended before bloom
and tone mapping.

Each transparent instance is drawn by itself, twice, while the opaque ones are drawn together for each mesh. With 2000
instances of one mesh on a Ryzen 5 5600G, preparing a frame [takes](#how-the-times-were-measured) 0.1 ms of the CPU when
all of them are opaque, 0.3 ms with 10% transparent, and 1.9 ms when all of them are.

## Liquids

A liquid is the surface of a mesh, lit as the others, which covers what is under it by how deep that is, with foam,
ripples, and reflections of the lights:

```csharp
var water = new Liquid(LinearColor.FromRgb(0x1B8A86)) { Clarity = 0.55f, Foam = 0.12f, Ripples = 0.6f, Shine = 1 };
frame.Time = seconds;
frame.AddLiquid(surface, Matrix4x4.CreateTranslation(0, -0.12f, 0), water);
```

![A pond with a pier, birds, and reeds, whose bottom can be seen close to the shore](prototypes/liquids/pond.png)

Only the color is required. With nothing else, the liquid is flat, still, and hides what is under it:

| Value            | Meaning                                                                                                                                             | Default |
| ---------------- | --------------------------------------------------------------------------------------------------------------------------------------------------- | ------- |
| `Color`          | Linear color, which multiplies the ones of the mesh. Its W is 1, and anything else is refused                                                       |         |
| `Clarity`        | Meters of liquid after which 37% of what is behind is still seen. With 0, it hides it all                                                           | 0       |
| `Foam`           | Meters of depth that have foam where something touches the liquid. It needs a `Clarity`                                                             | 0       |
| `FoamRoughness`  | How irregular that foam is, from 0 to 1                                                                                                             | 0       |
| `Crests`         | Foam in lines away from what touches the liquid, from 0 to 1, where it covers most of it. The [alpha of a vertex](#the-mesh-of-a-liquid) adds to it | 0       |
| `Ripples`        | How much the surface moves the light, from 0 to 1                                                                                                   | 0       |
| `Shine`          | How much of the sun and of the lamps is seen on the surface. With 1, it is that of water                                                            | 0       |
| `Emission`       | Light of its own, which multiplies the color                                                                                                        | 0       |
| `ImageSize`      | Meters that the [image of the mesh](#textures) covers before it repeats                                                                             | 1       |
| `PixelsPerMeter` | Squares of each meter, so that the foam and the ripples look like pixel art. With 0, smooth                                                         | 0       |
| `Shift`          | Meters that the liquid [went](#rivers-and-waterfalls) along its mesh                                                                                | 0       |
| `Thickness`      | Most meters that count for how much it hides, as in a [waterfall](#rivers-and-waterfalls). With 0, no limit                                         | 0       |

- **How deep:** the meters go from the surface to what the pixel shows behind it, along the normal of the mesh, which is
  straight down on a level one. They do not change when the camera turns. The mesh can be larger than the place that has
  the liquid, and the ground hides what is left.
- **Only the front:** a surface is not seen from below. A camera inside of the liquid shows nothing of it.
- **Order:** it is drawn after everything solid and before what is transparent. Smoke, glass, and particles over the
  liquid are seen as usual.
- **Light:** it receives the sun, the shadows, the lamps, the fog, and the air. A liquid that glows does not light what is
  around it, so lava also needs [lights](#many-lights) of the game.
- **Shadow and ambient occlusion:** it casts no shadow, and corners under it are as dark as without it.
- **Depth of field:** what is under the liquid has the blur of the surface.

It has limits:

- **What is transparent and under the surface is not seen**, such as a crate that vanishes at the bottom, or bubbles. The
  liquid hides it as a solid thing would. What is only partly under it is cut at the surface.
- **At the edge of something in front**, a pixel has both the edge and the liquid, and only one depth. The liquid takes the
  one of a pixel next to it. Where every neighbor also shows what is in front, as between thin leaves, it takes the
  color of deep water.
- **The surface stays where the mesh is.** Ripples only change the light. There are no waves and no refraction, and
  nothing that floats is carried by a river. `Shine` only reflects the sun and the lamps, not what is around the liquid.

### The mesh of a liquid

`TextureCoordinate` has the place of each vertex **in meters**, so that the foam and the ripples have the same size in
every liquid:

```csharp
new MeshVertex(new Vector3(x, 0, z), Vector3.UnitY, new Vector4(1, 1, 1, 0)) { TextureCoordinate = new Vector2(x, z) }
```

- **Meshes side by side** continue the pattern when their coordinates do. It repeats every 64 meters.
- **A mesh that the matrix makes larger** also has a larger pattern. Create it with its own size instead.
- **Without coordinates**, there are no ripples and no crests, and the foam is regular. The rest is the same.
- **The alpha of a vertex** is foam, and not emission as in the other meshes. It takes the `Crests` of that place from
  the ones of the liquid, with 0, to 1. A mesh that has it where the liquid falls needs no other liquid for that. A
  model with emission, drawn as a liquid, has foam there instead.
- **An image** multiplies the color and the emission, so its bright parts glow and its dark ones do not. With
  `Emission = 1.1f`, dark plates with bright cracks between them are lava. A mask of the mesh is ignored.

### Time

`RenderFrame.Time` moves the pattern, in seconds. It is a `double`, and can be the time since the game started, however
long: the pattern starts again every 64 seconds, with no jump. A game that is paused gives the same time again. `Clear`
keeps it, as it does with the camera.

### Rivers and waterfalls

![A river with a curve, which falls from a rock into a pool](prototypes/liquids/river.png)

A river is a liquid on another mesh, whose coordinates follow it: U is the meters across, from its middle, and V the
meters along, growing to where the water goes. `Shift` is how many meters it went. The game adds to it in each frame:

```csharp
shift += speed * seconds;
var river = water with { Shift = shift };
frame.AddLiquid(slope, world, river with { Thickness = 0.4f });
frame.AddLiquid(fall, world, river with { Thickness = 0.4f, Foam = 0 });
frame.AddLiquid(pool, world, river);
```

- **The speed can change at any time**, and the water only goes on from where it is. With 0, it stops, but the foam
  still changes with the [time](#time). Do not multiply the speed by the time, or a change of the speed would make it
  jump.
- **It is a `double`**, and can have the meters since the game started: what moves only needs the part since the pattern
  and the image last repeated, so the movement is as smooth after days as in the first second.
- **With `PixelsPerMeter`**, it goes in whole squares.
- **The foam where something touches the liquid stays there**, as around a rock. Only its border moves.

**The parts of a river** are one mesh or many. Where two of them meet, give both the same vertices, with the same
coordinates, normals, and alpha, and the same `Shift`, and nothing shows where one ends.

**Where the water is faster**, as in a fall or a narrow place, make V grow less than the meters. With 0.3 in each meter,
the water is about three times as fast, and the foam gets as much longer, as falling water does. All the river still has
one `Shift`. Change it little by little from one row of vertices to the next.

**A waterfall** is a surface that is almost vertical:

- `Thickness` is how much water there is, or all of the way to the rock would count, and the whole sky where there is no
  rock. It only limits what is hidden: `Foam` still sees where the rock is. Give it to what runs to the edge too, which
  from behind is seen over what is far below.
- The alpha of the vertices starts a little before the edge, is 1 at the foot, and vanishes in the pool.
- The drops at the foot are [particles](Particles.md) of the game. Give birth to them in front of the surface, because
  what is transparent is not seen behind a liquid.

`CreateWater` in `RiverShapes.cs`, of the [showcase](prototypes/liquids/Home.md), makes a whole river from rows of
vertices.

It has limits:

- **The surface is only seen from its front.** From behind a waterfall, there is none, unless the mesh also has faces to
  that side.
- **Another liquid is not seen through it**, such as the pool behind the fall.
- **The water does not end.** A river that stops still has all of its water, and the sheet of the fall stays there.
- **A curve that is tighter than the half of the width** of the river folds the mesh on its inner side.

### Calm, windy, and turbulent water

![The same pond, calm, windy, and turbulent](prototypes/liquids/looks.png)

|                       | `Clarity` | `Foam` | `FoamRoughness` | `Crests` | `Ripples` | `Shine` |
| --------------------- | --------- | ------ | --------------- | -------- | --------- | ------- |
| Calm                  | 0.55      | 0.06   | 0.2             | 0        | 0.2       | 1       |
| Windy                 | 0.55      | 0.12   | 0.8             | 0.45     | 0.6       | 1       |
| Turbulent             | 0.55      | 0.3    | 1               | 1        | 1         | 1       |
| Mud                   | 0         | 0      | 0               | 0.2      | 0.35      | 0.25    |
| Lava, `Emission` 0.45 | 0         | 0      | 0               | 0.6      | 1         | 0       |

The foam is white, and gets the color of the liquid as its `Emission` gets close to 1. With `PixelsPerMeter`, the crests
have at least the width of a square. About 20 suits crests, and the edges still have the pixels of the window.

![Clear water, water, murky water, mud, lava, and lava with an image, at night](prototypes/liquids/materials.png)

### Where liquids meet

Each pixel shows only the closest liquid, whatever the order in which they were added. What is under it is the first thing
that is solid, so mud under water is not seen.

![Surfaces that cross, that are in the same plane, that share an edge, and one over the other](prototypes/liquids/overlap.png)

- **In the same plane**, the one that was added first is seen. The renderer moves the others away from the camera, by less
  than a millimeter for most of them, and only the ones whose boxes touch. One that is alone stays exactly where it is.
- **A mesh in front of itself**, such as a fall over its own pool, also shows only its closest part.
- **Almost in the same plane**, up to 1 millimeter with `OrbitCamera`, the one that was added first can be seen even if
  the other is closer. Keep them farther apart, or in the same plane.
- **Many of them in the same place** move a little more, and after 64 they are no longer apart. This does not depend on
  how many the frame has: a river of 100 parts moves only every other one.

### What liquids cost

This is the time between frames of the [showcase](prototypes/liquids/Home.md), with water over half of the screen,
[measured](#how-the-times-were-measured) on a GeForce RTX 3060:

| Size                          | Without the water | More with it |
| ----------------------------- | ----------------- | ------------ |
| 1920 × 1080                   | 2.17 ms           | 0.22 ms      |
| 3840 × 2160                   | 8.38 ms           | 0.75 ms      |
| 3840 × 2160, the scene at 50% | 2.28 ms           | 0.20 ms      |

The last column is the median of the differences of each round. At 3840 × 2160 there were 11, which went from 0.08 to
1.10 ms. It grows with the pixels that the liquids cover.

What the water has changes little. This is the time of the GPU in the pass that draws it, at 3840 × 2160:

| Water                                           | Time    |
| ----------------------------------------------- | ------- |
| Flat and still, with only a color and a clarity | 0.74 ms |
| Calm                                            | 0.79 ms |
| Windy                                           | 0.82 ms |
| Turbulent                                       | 0.86 ms |
| Windy, at night, with 4 lights                  | 0.95 ms |

A river costs as the same pixels of a pond do, and one more pass over them with only the depth, which any frame with two
liquids, or with one that is not flat, also has. In the showcase, its three meshes cover a third of the screen and take
0.68 ms of the GPU at 3840 × 2160, and 0.92 ms at night.

A liquid with a clarity reads the depth of what is solid:

| Frame                                                                                  | What it takes                       |
| -------------------------------------------------------------------------------------- | ----------------------------------- |
| No liquid with a clarity                                                               | Nothing                             |
| With ambient occlusion, and nothing transparent that has a shape                       | Nothing: the occlusion has it       |
| Without ambient occlusion                                                              | One more pass with only the depth   |
| With ambient occlusion, and an instance, or a billboard with a mask, that is vanishing | The same pass, and one more texture |

In the showcase, at 3840 × 2160, that pass took less than what changes from one run to the next.

What draws the liquids is created when the first one appears, which can be [prepared](#preparing-the-effects) before.

## Billboards

A `Billboard` is a rectangle in the scene with an image or a color. It is what a [particle](Particles.md) looks like, and
also a character, a plant, or a sign drawn as an image:

```csharp
var plants = renderer.AddImage(ImageLoader.Load("plants.png"), ImageFilter.Nearest);
frame.AddBillboard(new Billboard(new Vector3(2, 0, 1), new Vector2(1.5f, 1.8f), new Vector4(1, 1, 1, 1)) {
  Image = plants, Pivot = new Vector2(0.5f, 0), Facing = BillboardFacing.Upright, Cutoff = 0.5f, CastsShadow = true,
  Lighting = BillboardLighting.Full
});
```

| Property           | Default    | Meaning                                                                           |
| ------------------ | ---------- | --------------------------------------------------------------------------------- |
| `Position`, `Size` | Required   | Meters in the world, and the width and the height in meters                       |
| `Color`            | Required   | Linear color that multiplies the image, with the opacity in W                     |
| `Pivot`            | (0.5, 0.5) | Point of the rectangle that stays in the position, from (0, 0) at the bottom left |
| `Facing`           | `Camera`   | [Where it faces](#facing)                                                         |
| `Orientation`      | Identity   | The turn of a `Fixed` one, which faces +Z without it                              |
| `Rotation`         | 0          | Radians around the pivot, counterclockwise when seen from the front               |
| `Image`            | Null       | An image of `AddImage`, or null for the color alone                               |
| `Source`           | All of it  | Part of the image, from (0, 0) at the top left to (1, 1) at the bottom right      |
| `Emission`         | 0          | Light of its own, which is added to the one that it receives; above 1, it glows   |
| `Lighting`         | `Unlit`    | [What lights it](#light-on-billboards)                                            |
| `IsAdditive`       | False      | Whether it adds to what is behind it instead of covering it                       |
| `Cutoff`           | 0          | Least alpha of the image that appears, or 0 without a [mask](#masks)              |
| `CastsShadow`      | False      | Whether it casts the [shadow](#shadows-of-billboards) of its mask                 |

- An opaque instance in front of a billboard hides it.
- Billboards and [transparent](#transparency) instances share one order, from the farthest to the closest, by the
  distance of the position of the billboard, or of its center when it is not parallel to the screen. Equal distances put
  instances first, and then follow the order in which the billboards were added.
- Neighbors in that order with the same image are drawn together, even when some of them add and others cover. Put the
  pictures of several effects in one image, and thousands of particles are one draw.
- Where one without a mask crosses a surface, the line can be seen.

### Facing

| `Facing`  | Right of the image                    | Top of the image       | For                                  |
| --------- | ------------------------------------- | ---------------------- | ------------------------------------ |
| `Camera`  | Right of the screen                   | Top of the screen      | Particles, glows                     |
| `Upright` | Right of the screen, along the ground | Up in the world        | Characters, plants                   |
| `Fixed`   | X of its `Orientation`                | Y of its `Orientation` | Signs, pictures, lines on the ground |

- `Camera` is parallel to the screen, so it leans back when the camera looks down: the head of a character would be
  behind the feet, and inside the wall that is there. `Upright` stands instead: it is vertical in the world, and only its
  width follows the screen.
- Put the pivot at the feet, (0.5, 0), and they stay in the position while the camera turns.
- Both sides of a `Fixed` one appear, and from behind the image is a mirror of itself. A `Source` with a negative width
  mirrors any image, such as a character who walks to the left.
- What stands is still as wide as its image, so its sides can enter a wall that is too close. The game keeps the distance.
- Seen from right above, what stands is only a line.

`Size` is the real size, and the renderer never changes it. A camera that looks down sees what stands shorter than it is,
as it does with a wall. To have square pixels on the screen, make it taller:

```csharp
var height = width * framePixelHeight / framePixelWidth;
var vertical = camera.Direction.Y;
var projection = MathF.Sqrt(MathF.Max(0, 1 - vertical * vertical));
if (projection > 0.0001f) { height /= projection; }
```

This is for a camera that does not lean to a side, with a unit vector as its direction. With
[`OrbitCamera`](Engine.md#camera), the pixels are square on the whole screen.

With [`PerspectiveCamera`](Engine.md#perspective), they are square at the center. What stands looks taller at the top of
the screen and shorter at the bottom, by up to `tan(FieldOfView / 2) * tan(Elevation)`, which is 10% with the initial
angles. It also leans a little to the outside at the left and at the right, as walls do. Keep the same height everywhere:
one that followed the screen would make a character grow while walking.

### Masks

`Cutoff` gives a billboard the shape of its image. What has an alpha below it does not appear, and the rest is solid: it
hides what is behind it, in any order, and two that cross each other show a clean line.

| `Cutoff` | Opacity         | Result                                                                       |
| -------- | --------------- | ---------------------------------------------------------------------------- |
| 0        | Above 0         | Blended with what is behind it, without hiding it                            |
| Above 0  | 1 or more       | Solid, in the shape of the image                                             |
| Above 0  | Between 0 and 1 | The same shape, blended in the order of what is [transparent](#transparency) |

- The cutoff is only for the alpha of the image, and not for the opacity, so a character that vanishes keeps the shape.
- While it vanishes, it does not hide the transparent things behind it. Its shadow and its ambient occlusion get weaker
  with it, in the same steps as an instance.
- Two that cross each other lose the clean line at the first step of vanishing, because the closest one, by its center,
  is drawn over the other. Make what crosses, such as the two halves of a plant, vanish at once or not at all.
- Solid ones with the same image are drawn together, wherever they are.
- The border has no smoothing, which suits pixel art. A soft border, such as the one of smoke, is for blending.
- `AddBillboard` throws `ArgumentException` for a cutoff that is not from 0 to 1, for a mask with `IsAdditive`, for
  `CastsShadow` without a mask, and for a `Fixed` one whose orientation is not a turn.

### Light on billboards

| `Lighting` | Takes                                                                  |
| ---------- | ---------------------------------------------------------------------- |
| `Unlit`    | Nothing: the color is what appears                                     |
| `Ambient`  | The average of `AmbientSky` and `AmbientGround`                        |
| `Full`     | That, the sun and its shadows, the point lights, and ambient occlusion |

With `Full`, a `Fixed` one is lit as a mesh is, by the side that is seen. The others turn with the camera, so an angle
would make them lighter in one view than in another. They take light without one:

- The sun reaches them as it reaches flat ground, so early in the morning they are as dark as the ground around them.
- A point light only gets weaker with the distance, whatever its side.
- Each point takes the shadow at the same place of a rectangle that stands at the feet and faces the sun. The shadow of a
  narrow wall covers only a part of a character, and it is the same part in every view.
- Ambient occlusion is only for the ones with a mask.

### Shadows of billboards

- What turns with the camera casts its shadow as if it stood and faced the sun, so turning the camera changes nothing. The
  shadow has the shape of the part of the image in `Source`, and gets shorter as the sun goes up, like the ones of the
  meshes.
- It can be the mirror of what is on the screen, because the sun sees the image from its own side.
- With the sun right above, the shadow of what stands is only a line.
- A `Fixed` one casts its own shadow. When its side is to the sun, it is a line too.

### Images

- `AddImage` sends an image to the GPU at once, which suits a few small ones, while many or large ones go
  [in parts](#sending-images-in-parts). It returns the `ImageId` used in billboards and in [meshes](#textures).
- `RemoveImage` releases an image, with the same rules as [`RemoveMesh`](#meshes): the number never comes back, and a frame
  that still uses it throws `ArgumentException`.
- The image is converted to linear colors, unlike the one of the overlay. Its edges get no dark line, because the colors
  are multiplied by the opacity in linear space, before they are filtered.
- Each channel has 8 bits after that multiplication, so a color that is almost transparent keeps few of its levels. Keep
  the image light, and make things darker or more transparent with `Color`.
- `ImageFilter.Linear`, the default, mixes neighbor pixels when the image is stretched. `ImageFilter.Nearest` keeps each
  pixel with one color, for pixel art. The filter belongs to the image, so one never changes another.
- Each side has from 1 to 16,384 pixels. This is a limit of the framework, and not a promise that every graphics card
  accepts an image of that size.
- There are no smaller versions of the image, so one that is much larger than on the screen shimmers when it moves.

Several pictures can share one image, side by side, without any space between them:

- `Source` never shows a pixel of the picture next to it, with both filters. What is read stops at the center of the last
  pixel of the part, and everything else stays where it is.
- The sides of a part must be between two pixels. A part that ends in the middle of a pixel shows that pixel.
- [`ImageGrid`](Animation.md#frames-of-an-image) divides an image into equal parts, and `FrameClip` plays them.

### Sending images in parts

`BeginImageUpload` returns an `ImageUpload`, which sends images without stopping a frame, as
[`BeginUpload`](#sending-in-parts) does with meshes:

```csharp
using var upload = renderer.BeginImageUpload(model.Images);
while (upload.Advance()) { DrawFrame(upload.Progress); } // One part in each frame.

var images = upload.Complete(); // In the same order.
using var meshes = renderer.BeginUpload(model.Meshes, images);
```

- It accepts each `ModelImage` with its own filter, or each `ImageData` or [`TextureData`](#textures-prepared-before) with
  one filter for all of them. Use two uploads for images with different filters.
- Each call to `Advance` sends at most 4 MB, or what `bytesPerFrame` says, which is at least
  `ImageUpload.LEAST_BYTES_PER_FRAME`: 64 KB, a row of the widest image. An image that is larger than that is divided.
- It also creates at most 4 textures, and one that is larger than a part is created by a call that does nothing else.
- The limit counts what is sent, with up to 255 bytes that complete each row and up to 511 between two images. `Progress`
  only counts the images, so it does not move when a call only creates a texture.
- **The limit is for each call.** Two calls in a frame send twice as much, and so do two uploads.
- **The limit is of work, not of time.** Creating a texture cannot be divided: one of 4096 × 4096 takes about 3 ms, and one
  of 8192 × 8192 about 10 ms.
- No image exists for the game before `Complete`, which does not wait for the GPU. From then on, the game is who removes
  them. Disposing of an upload before it releases what was sent.
- The pixels must not change until `Complete`. The upload forgets them after that.

A game that only shows a loading screen can send more in each frame, until some time passes:

```csharp
var isLeft = true;
while (isLeft) {
  var start = Stopwatch.GetTimestamp();
  do { isLeft = upload.Advance(); } while (isLeft && Stopwatch.GetElapsedTime(start).TotalMilliseconds < 8);

  DrawFrame(upload.Progress);
}
```

Measured on 2027-01-02, on the [computer of the other times](#how-the-times-were-measured), as the median of five rounds.
The frame only has a loading screen, which takes 0.2 ms by itself:

| Images                                | One call of `AddImage` | Longest frame in parts | Frames |
| ------------------------------------- | ---------------------- | ---------------------- | ------ |
| One of 2048 × 2048, opaque            | 4.5 ms                 | 1.4 ms                 | 5      |
| One of 2048 × 2048, with transparency | 9.7 ms                 | 2.8 ms                 | 5      |
| One of 4096 × 4096, opaque            | 15 ms                  | 3.1 ms                 | 17     |
| One of 4096 × 4096, with transparency | 36 ms                  | 3.0 ms                 | 17     |

A thousand images of 64 × 64 take 250 calls, with 0.3 s of work in place of 0.7 s.

### Textures prepared before

An image in a PNG file is decoded and converted while the game loads. A tool of the game can do that work before, and
write a `TextureData`, which goes to the GPU as it is. `AddImage` and `BeginImageUpload` accept it, and from then on it is
an image like any other, for billboards and for meshes.

| `TextureFormat` | Has                                              | Bytes of 2048 × 2048 | Sides                 |
| --------------- | ------------------------------------------------ | -------------------- | --------------------- |
| `Rgba8Srgb`     | Red, green, blue, and alpha, with a byte of each | 16 MB                | Any, from 1 to 16,384 |
| `Bc7Srgb`       | Blocks of 4 × 4 pixels, with 16 bytes each       | 4 MB                 | Multiples of 4        |

Hecate has no file format for them and does not compress them: both belong to the tool of the game. The
[images showcase](prototypes/images/Home.md#prepared-textures) has a small example of each.

**The colors have to be prepared in one way**, in both formats: the color becomes linear, is multiplied by the alpha, and
is encoded in sRGB again. The alpha does not change. This complete program does it with one pixel:

```csharp
using System;
using Hecate.Assets;

byte[] pixel = [255, 128, 0, 128]; // As it is in a PNG file: orange, with half of the opacity.
for (var channel = 0; channel < 3; channel++) pixel[channel] = Multiply(pixel[channel], pixel[3]);

var texture = new TextureData(1, 1, TextureFormat.Rgba8Srgb, pixel);
Console.WriteLine(string.Join(", ", texture.Content)); // 188, 93, 0, 128

static byte Multiply(byte color, byte alpha) {
  var value = color / 255.0;
  var linear = value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
  linear *= alpha / 255.0;
  var encoded = linear <= 0.0031308 ? linear * 12.92 : 1.055 * Math.Pow(linear, 1 / 2.4) - 0.055;
  return (byte)Math.Round(encoded * 255);
}
```

- **The pixels of an `ImageData` are not ready for this.** They are multiplied by the alpha without becoming linear. The
  renderer cannot notice it, and the borders would only look darker. Start from the colors of the original file.
- What is empty has to be black, or its color is added to what is behind it.
- Compress after this, and not before.

`GpuDevice.Supports` says whether the graphics card reads a format, so a game chooses before it loads a file:

```csharp
var format = device.Supports(TextureFormat.Bc7Srgb) ? TextureFormat.Bc7Srgb : TextureFormat.Rgba8Srgb;
var image = renderer.AddImage(ReadTexture("forest", format)); // The reader is of the game.
```

With Direct3D 12 the answer is always yes, because every graphics card that Hecate accepts reads BC7. A format that is not
read throws `NotSupportedException`, and never becomes another one in silence.

BC7 loses some of the colors, so choose it for each image:

- It suits large and smooth ones, such as paintings and photographs. Keep small pixel art in `Rgba8Srgb`: the
  strong colors that are side by side in one block mix, and the image is small anyway.
- For a [mask](#masks), the compressor has to keep an alpha of 0 and of 255 exactly. Otherwise, holes and borders move.
- It takes a quarter of the memory. It is not a promise of more frames: on a GeForce RTX 3060 most images took the same
  time, and without a graphics card, in software, BC7 was from 4 to 10 times slower to read.

Measured on 2027-01-02, on the [computer of the other times](#how-the-times-were-measured), with an opaque image of 2048
× 2048, as the middle one of three runs, each the median of ten:

| File        | Size of the file | Reading it | Sending it, in all | Memory of the GPU |
| ----------- | ---------------- | ---------- | ------------------ | ----------------- |
| PNG         | 0.5 MB           | 41 ms      | 9.6 ms             | 16 MB             |
| `Rgba8Srgb` | 16 MB            | 4.2 ms     | 3.8 ms             | 16 MB             |
| `Bc7Srgb`   | 4 MB             | 1.1 ms     | 2.1 ms             | 4 MB              |

The files were already in the memory of the system, and the PNG is small because its image repeats. A disk that is slow
makes the size of the file matter more.

## Effects of the image

The frame says how strong each effect is, so two cameras can have different ones, and a game can change them at any
moment:

```csharp
frame.AmbientOcclusion = AmbientOcclusion.Default with { Strength = 0.8f };
frame.Bloom = Bloom.Disabled;
```

The [effects showcase](prototypes/effects/Home.md) turns each one on and off, and has
[what each one costs](prototypes/effects/Home.md#benchmark).

| Effect             | Values                  | Default      | Does                                                                           |
| ------------------ | ----------------------- | ------------ | ------------------------------------------------------------------------------ |
| `AmbientOcclusion` | `Radius`, `Strength`    | 0.6 and 1.3  | Makes the places darker that something within the radius, in meters, surrounds |
| `Bloom`            | `Threshold`, `Strength` | 1.1 and 0.35 | Adds a glow around the colors with a component above the threshold             |

- **Turning off:** `Disabled` is the same as the default value of the type. An effect with a strength of 0 is off, and so is
  an occlusion with a radius of 0. The renderer skips what an effect that is off would draw: the occlusion takes a pass
  with the depth of the scene and 3 over the whole image, the bloom takes 5, and the depth of field takes 6, or 11 when
  something is transparent.
- **Memory:** depth of field, the air, and a scene with another size than the window create their own textures in the first
  frame that uses them, and keep them for the next time. [`Prepare`](#preparing-the-effects) creates them before, and
  [`ReleaseUnusedTextures`](#rendering) releases them.
- **Little by little:** the strength goes to 0 without a jump. The radius can show steps on the way, because few points
  around each place are looked at.
- **Colors above 1:** emission and strong lights are what goes above the threshold. A threshold below 1 also takes what is
  only light, such as a white wall.
- **Order:** the [air](#light-in-the-air) and the fog are part of the scene. Then come the depth of field, the bloom, the color grading, tone mapping,
  which is always on, and the [color tables](#color-tables). The overlay receives no effect.
- A negative value, an infinite one, or `NaN` throws `ArgumentOutOfRangeException` when it is set. Only [color grading](#color-grading),
  the start of the fog, and the heights of the air have negative values.

### Preparing the effects

The first frame that uses depth of field or the air takes some milliseconds more of the CPU, to create the textures, and
so does the first one with a [liquid](#liquids), to create what draws it. A game that turns one of them on in the middle
of a scene can ask for them before, such as while it loads:

```csharp
frame.DepthOfField = new DepthOfField(camera.Distance, Range: 3, Strength: 0.3f);
frame.Air = new Air(new Vector3(1, 0.98f, 0.94f), Density: 0.05f, Bottom: 0, Top: 4);
renderer.Prepare(frame, hasLiquids: true);
```

- **What it reads:** `DepthOfField`, `Air`, `AmbientOcclusion`, `Projection`, and `Resolution`, with the size of the
  window. The rest of the frame can be empty. Nothing appears, and `Statistics` does not change.
- **Liquids:** what draws them is another one with depth of field, and with the air. A game that turns these on and off
  calls `Prepare` once for each way that it uses. It is never released.
- **What is transparent:** more than half of the memory of the depth of field is for blurring it. `Prepare(frame, false)`
  leaves that out, for a game that never has something transparent out of focus. With liquids and ambient occlusion, it
  also leaves out a texture for what is transparent, which takes 8 MiB at 1920 × 1080.
- **What it creates:** all the textures of the renderer that the frame needs, with the ones that every frame has, so even
  the first frame of the renderer creates none.
- **More than once:** it does nothing for what is ready, and other effects are added to the ones from before.
- **How long they stay:** until [`ReleaseUnusedTextures`](#rendering) finds that the last frame did not use them. That
  also forgets that they were prepared.
- **Another size:** when the window changes its size, the next frame creates again what was prepared, even while the
  effect is off. With the window minimized, `Prepare` creates nothing, and the first frame after that does it.
- **While loading:** give the frames of the loading screen the same `Resolution` as the ones of the game. Another one makes
  the renderer create everything again. The projection of the loading screen does not matter.
- **`Capture`** with another size also makes the renderer create the textures again, once for it and once for the next frame
  of the window.

| Memory, in MiB                        | 1920 × 1080 | 3840 × 2160 |
| ------------------------------------- | ----------- | ----------- |
| Depth of field                        | 44          | 174         |
| Depth of field on what is transparent | 63          | 253         |
| Air, in a window of 16:9              | 6           | 6           |
| All of them                           | 113         | 433         |
| All of them, with the scene at half   | 35          | 121         |

It is worth it for an effect that starts while the player moves or looks at something, such as mist that comes with the
evening. It is not for an effect that is on from the first frame, because the time only changes place, nor for one that
the player may never see, because the memory is taken in any case.

For the effects, preparing only creates textures. What the graphics driver leaves for the first draw still happens then,
and the air can
still get copies of its texture in its first frames, one for each frame that the GPU has not finished.

This is the time of the CPU to prepare the first and the second frame that have depth of field on something transparent,
[measured](#how-the-times-were-measured) on a Ryzen 5 5600G with an RTX 3060:

| Frame                  | 1920 × 1080 | 3840 × 2160 |
| ---------------------- | ----------- | ----------- |
| First                  | 8.2 ms      | 19.7 ms     |
| First, after `Prepare` | 0.6 ms      | 0.6 ms      |
| Second                 | 0.3 ms      | 0.3 ms      |

The first frame with a liquid is seen 16 ms after the one before it, at 1920 × 1080, and 4 ms after it with `Prepare`.
The others of the same scene go up to 3 ms.

Of what is left in the first one, a part is not of the effect: the first frame of another scene without any effect takes
0.4 ms, and the second one 0.2 to 0.3 ms.

### Fog

Fog covers with a color what is far from the camera. It is off in a new frame, and has no defaults, because its color
belongs to each scene:

```csharp
frame.Fog = new Fog(new Vector3(0.35f, 0.42f, 0.5f), Density: 0.08f, Start: camera.Distance);
```

| Value     | Meaning                                                                             |
| --------- | ----------------------------------------------------------------------------------- |
| `Color`   | Linear color, which can go above 1                                                  |
| `Density` | How fast it covers, for each meter; 1 / `Density` meters after the start, it is 63% |
| `Start`   | Distance from the camera, in meters, where it starts; it can be negative            |

- **Distance:** it is the one in the direction that the camera looks, and not in a straight line to each point, so what is
  at the same depth of the screen has the same fog. What is still seen is `exp(-Density * max(0, distance - Start))`.
- **With [`OrbitCamera`](Engine.md#camera)**, the target is always at `Distance`. A fog that starts there leaves the lower
  half of the ground clear, and goes with the camera: what is at the center of the screen always has the same amount.
  The top of the screen has more when the camera is zoomed out, because it shows what is farther.
- **With [`PerspectiveCamera`](Engine.md#perspective)**, the zoom changes `Distance`. Set the fog in every frame, after
  `Update`, for the center to have the same amount during the zoom too.
- **What is transparent** has the fog of its own place, and keeps its opacity. What adds its color, such as a flame, only
  gets weaker.
- **Turning off:** a density of 0 turns the fog off, and it gets there without a jump. The fog has no pass of its own.
  Without it, the particles are drawn by the shaders that do not know it, and the other shaders do a small calculation
  that no measure has shown.
- **Glow:** the fog comes before the bloom, so the glow of what is far is weaker. Its own color also glows when it is above
  the threshold of the bloom.
- **Background:** it has the fog of the farthest plane of `Projection`. Ground that ends before that plane has less, so its
  edge can still be seen. A higher density hides it.
- The projection must take the closest plane to 0 and the farthest one, which can be infinite, to 1, as the ones of
  `Matrix4x4` do. The renderer does not support a reversed depth.

### Light in the air

Air between two heights of the world shows the light that crosses it: beams between the shadows, a glow around each lamp,
and mist over the ground. It is off in a new frame:

```csharp
frame.Air = new Air(Vector3.One, Density: 0.05f, Bottom: 0, Top: 4);
```

![Beams of sun between the shadows of a wall, lanterns with a glow, and towers that rise out of the mist](prototypes/effects/air.png)

| Value     | Meaning                                                                                               |
| --------- | ----------------------------------------------------------------------------------------------------- |
| `Color`   | Linear color, which is how much of each light the air gives back; it can go above 1                   |
| `Density` | How fast it covers what is behind, for each meter, at the bottom; it gets less until 0 at the top     |
| `Bottom`  | Height of the world, in meters, where the air starts; what is below it has none of its own            |
| `Top`     | Height of the world, in meters, where the air ends; what is above it, with the camera, is not covered |

- **Light:** the air receives the sun, with the shadows of the scene, the point lights up to their radius, and the average
  of the two ambient colors. A dark scene therefore has dark air, which only covers.
- **Height:** only the part of the way from the camera that is inside the air counts. With an orthographic camera, the
  same place always looks the same. With a perspective, the top of the screen crosses more air than the bottom, so it is
  covered more.
- **Mist:** a low `Top` with a high `Density` covers the ground, and what is taller comes out of it.
- **What is transparent** has the air of its own place, and keeps its opacity. What adds its color, such as a flame, only
  gets weaker, because the air in front of it is already in what is behind.
- **Background:** it has the air up to the farthest plane of `Projection`.
- **With [fog](#fog):** each one can be used alone. The fog covers by the distance, with its own color, and the air by the
  height, with the color of the light. With both, the light of the air gets weaker with the fog that is in front of it,
  and then the air covers the fog of what is behind. Two that are strong cover twice.
- **Moving:** the light is calculated in a grid of 96 rows from the bottom to the top of the screen, at any resolution, and
  48 parts from where the air starts to where it ends. With an orthographic camera, the grid stays where it is in the
  world, so nothing shimmers when the camera moves. With a perspective it does not stay, and the light shimmers a little.
  In the `air` scene of the [effects showcase](prototypes/effects/Home.md), with the initial angles, that is at most 2 of
  the 255 levels of a color when the camera moves or zooms. A turn changes the light as much with both cameras.
- **Turning off:** a density of 0 turns the air off, and so does a `Top` that is the same as `Bottom`. Both get there
  without a jump. The renderer then calculates nothing, and the scene uses the shaders that do not know the air.
- **Memory:** the first frame that uses it creates a texture of 6.4 MiB in a window of 16:9, the same at any resolution, and
  another for each frame that the GPU still has to finish. They stay when the air is turned off, and change only with the
  shape of the window.
- A `Top` below `Bottom`, a negative color or density, or a value that is not finite throws `ArgumentOutOfRangeException`
  when it is set.

What it does not do:

- The grid is coarser than the image. The shade of something thinner than one row, which is 14 cm at the target with the
  [cameras](Engine.md#camera) at their initial height, is weak or is not seen, and the edges of the others are soft.
- Only the sun casts shadows, so the glow of a lamp goes through walls, as its light already does.
- With a perspective, a view that is almost level crosses many meters of air, and each of the 48 parts is long. It has less
  detail, it shimmers more when the camera moves, and there is nothing after the first 100 meters of air.
- It does not move by itself, and it has no shape of a cloud. At each height it is the same everywhere, and only the
  [patches](#air-in-some-places) change that.
- The light goes straight to the camera. It does not spread from one part of the air to the others, and the air does not
  make the light weaker before it reaches the ground.

#### Air in some places

Air that is strong enough to show a beam covers the whole scene, with its dark sides. `AddAirPatch` adds air in one
place, and everything else keeps its contrast:

```csharp
frame.Air = new Air(Vector3.One, Density: 0.002f, Bottom: -1, Top: 11);
frame.AddAirPatch(new AirPatch(new Vector3(-3.5f, 3.5f, 0), new Vector3(7, 4.5f, 4.5f), Vector3.One, Density: 0.01f));
```

| Value      | Meaning                                                                               |
| ---------- | ------------------------------------------------------------------------------------- |
| `Position` | Center, in the world                                                                  |
| `Radius`   | Meters from the center to the edge along each axis of the world                       |
| `Color`    | Linear color, which is how much of each light it gives back; it can go above 1        |
| `Density`  | How fast it covers what is behind, for each meter, at the center; it is 0 at the edge |

- **Light:** a patch receives the same light as the rest of the air, with the shadows. A beam therefore comes from what
  casts them, such as leaves, and the patch only chooses where it is seen.
- **Edge:** the density gets to 0 without a corner, so the edge is not seen. At half of the radius it is 56% of the one of
  the center.
- **Together:** patches add to each other and to `Air`, which can be off. They use the same grid, so what this page says of
  its detail, of what is transparent, and of the fog is also true for them.
- **Coming and going:** change `Density` from 0, which turns a patch off. With `Air` on, keep the patch between its `Bottom`
  and its `Top`. The 48 parts of the grid go around all the air, so a patch that goes beyond it makes them longer, and the
  light of the whole scene changes a little in the frame when the patch appears.
- **Limit:** a frame accepts `RenderFrame.MAXIMUM_AIR_PATCHES`, which is 8 with the ones that are off, and one more throws
  `InvalidOperationException`.
- **Cost:** each part of the grid looks at all of them, and the pixels do not. The grid takes about 0.2 ms with none, with
  one, or with all 8, with the computer of [the other times](#how-the-times-were-measured). The 0.02 ms between them is
  close to the noise.
- **Without patches** the renderer uses the shader that does not know them.
- A radius that is not above 0, a negative color or density, or a value that is not finite throws `ArgumentException`.

### Depth of field

Depth of field keeps sharp what is at a distance from the camera and blurs what is closer and what is farther, which
makes a scene look like a miniature. It is off in a new frame, and has no defaults, because they depend on the camera:

```csharp
frame.DepthOfField = new DepthOfField(camera.Distance, Range: 3, Strength: 0.3f);
```

![Boxes, trees, glass, smoke, and lights that are sharp across the center and blurred before it and after it](prototypes/effects/focus.png)

| Value      | Meaning                                                                                              |
| ---------- | ---------------------------------------------------------------------------------------------------- |
| `Distance` | Distance from the camera, in meters, of what is sharp, in the direction that the camera looks        |
| `Range`    | Meters to each side of it that are also sharp                                                        |
| `Strength` | How much the blur grows for each meter after that: its radius, in percent of the height of the image |
| `Shape`    | [Shape](#shape-of-the-blur) of the blur, which is a disc in the beginning                            |

- **Radius:** it is `min(2, Strength * max(0, abs(distance - Distance) - Range))` percent of the height, so the image looks
  the same in any size. It never goes above 2%, which is 21 pixels at 1080p.
- **With [`OrbitCamera`](Engine.md#camera)**, the target is always at `Distance`, and the blur goes with the camera, as the
  [fog](#fog) does. The sharp part is a band across the center of the screen.
- **With [`PerspectiveCamera`](Engine.md#perspective)**, the zoom changes `Distance`. Set the depth of field in every
  frame, after `Update`, or what the camera looks at leaves the focus. The band has the same meters, and more of them fit
  in the top half of the screen than in the bottom one.
- **What is transparent** has the blur of its own distance, at any opacity, and so has what is seen through it. Sharp
  glass over a blurred ground stays sharp, the ground stays blurred, and something closer that vanishes keeps its blur
  until the end. This is also true for what adds its color.
- **Edges:** what is closer spreads over what is behind it. What is farther never spreads over something sharp, and
  something sharp leaves no color around it.
- **Changing it:** the strength goes to 0 and the distance goes from one place to another without a jump.
- **Background:** it has the blur of the farthest plane of `Projection`.
- **Turning off:** a strength of 0 turns it off. It then draws nothing, and the scene uses the shaders that do not know
  it.
- **Memory:** the first frame that uses it creates textures of 44 MiB at 1920 × 1080 and of 174 MiB at 3840 × 2160, which
  takes 4 and 9 ms of the CPU. They stay when the effect is turned off, for it to be turned on again at once, and are
  released when the size changes while it is off. The size is the one of the [scene](#resolution-of-the-scene), so half of
  it takes a quarter of the memory. The effect also uses the textures of the bloom, which always exist.
- **With something transparent** in the frame, it creates 63 MiB more at 1920 × 1080 and 253 MiB more at 3840 × 2160, and
  creating all of them takes 8 and 20 ms of the CPU. The GPU then takes from 0.4 to 0.6 ms more in each frame at
  1920 × 1080, or at 3840 × 2160 with the scene at half, and from 1.3 to 2.3 ms more at 3840 × 2160, on a GeForce
  RTX 3060. These times were [measured](#how-the-times-were-measured). A scene without anything transparent
  pays nothing of it, and [`ReleaseUnusedTextures`](#rendering) also releases these textures alone.

The image has two layers, each one with one color and one blur in each pixel: what is opaque, and all that is transparent.
The rest is an approximation:

- **Two transparent things in the same pixel** share one blur, which is between both, as much as the opacity of each one.
  Where sharp glass is over distant smoke, the edge of the smoke is a little sharper and the one of the glass a little
  softer.
- **From opaque to transparent**, something out of focus changes a little at its edges when its opacity leaves 100%,
  because it goes from one layer to the other. The rest of the way to 0 has no jump.
- **Behind something closer**, the image has no color to show at the edge that became transparent, so the renderer takes
  the ones around it. A background with many details, or something sharp and transparent, can look a little different
  there.
- With no `Range` and a `Strength` near 1, the blur grows so fast that thin lines and dots can be seen at the edges of
  what crosses the focus.

#### Shape of the blur

A small bright light that is out of focus becomes a disc. In a photograph it can also be a polygon, which has the sides
of the opening of the lens:

```csharp
frame.DepthOfField = new DepthOfField(camera.Distance, Range: 3, Strength: 0.3f) {
  Shape = new BlurShape(Sides: 6, Rotation: MathF.PI / 12)
};
```

![The same lights as discs, triangles, pentagons, and hexagons](prototypes/effects/shapes.png)

- **Sides:** from 3 to 8. With more of them, nobody would see the difference from a disc. `BlurShape.Disc` is the default.
- **Rotation:** in radians, counterclockwise on the screen, and any finite number. Without it, a corner points up. It is the
  same wherever the camera looks, and on a disc it changes nothing.
- **Size:** a polygon has the area of the disc that is in its place, so the scene is as blurred and the lights are as bright
  with any shape. The corners go farther than the disc: 1.56 times its radius in a triangle, 1.25 in a square, and 1.10 in a
  hexagon.
- **Where it can be seen:** on lights that are much smaller than their blur, and much brighter than what is around them. On
  everything else, the shape changes little. A light of the scene needs a side of about 6 pixels at 1080p, or its blur
  before the focus is uneven, with any shape.
- **Resolution:** with a radius of 21 pixels, as at 1080p, every shape can be seen. At
  [360 pixels](#resolution-of-the-scene) of height the greatest radius is 7, and a polygon with 6 sides or more looks like
  a disc.
- **Changing it:** another shape or rotation applies to the next frame and creates nothing. The rotation can change little
  by little without a jump, but there is nothing between two numbers of sides.
- **Memory and draws** are the same with any shape.

### Color grading

Color grading changes the colors of the whole image, for a time of the day or a mood, without changing the lights:

```csharp
frame.ColorGrading = new ColorGrading(Exposure: -1, Contrast: 0.15f, Saturation: -0.2f,
  Tint: LinearColor.FromRgb(0x86A8FF) with { W = 0.8f });
```

![The same street in the light of a day and in the blue of a night](prototypes/effects/grading.png)

| Value        | From, to | Does                                                                                            |
| ------------ | -------- | ----------------------------------------------------------------------------------------------- |
| `Exposure`   | -10, 10  | Multiplies the light by 2 for each unit: 1 is twice as much, and -1 is half                     |
| `Tint`       | 0, 1     | Multiplies by a linear color; `W` says how much of it, and 0 is none                            |
| `Contrast`   | -1, 1    | Takes the colors away from middle gray, which is 0.18, or closer to it; -1 leaves only the gray |
| `Saturation` | -1, 1    | Takes the colors away from their gray or closer to it; -1 is black and white                    |

- **Order:** it is the one of the table, over linear colors, after the bloom and before tone mapping. A color above 1 stays
  above 1 until tone mapping, so an exposure of -1 shows what was too bright to be seen.
- **Black** stays black with any exposure, tint, and saturation, because they only multiply. Only a negative contrast
  makes it brighter.
- **The threshold of the bloom** does not see the grading, so a darker image does not lose its glow.
- **Turning off:** every value is 0, which is `Disabled`. The amounts can go there together without a jump. It has no pass of
  its own: tone mapping uses another shader.
- A value out of its limits, or `NaN`, throws `ArgumentOutOfRangeException` when it is set.

### Color tables

A color table says the final color for each color of the scene. It makes looks that the four values of the
[color grading](#color-grading) cannot, such as blue shadows under orange lights, or one that was made in an editor of
images:

```csharp
var dusk = renderer.AddColorTable(ColorTableLoader.Load("dusk.cube"));
frame.ColorLookup = new ColorLookup(dusk, Amount: 0.8f);
```

![The same street without a table, with blue shadows under orange lights, and as an old photograph](prototypes/effects/tables.png)

Two tables can be mixed, to go from one time of the day to another:

```csharp
frame.ColorLookup = new ColorLookup(day) { Next = dusk, Blend = 0.3f };
```

| Value    | Does                                                                                   |
| -------- | -------------------------------------------------------------------------------------- |
| `Table`  | The table to use                                                                       |
| `Amount` | How much of the result is used, from 0 to 1; 0 turns it off                            |
| `Next`   | A table to mix with the first one, or null; it can have another size                   |
| `Blend`  | How much of the next one there is, from 0, only the first one, to 1, only the next one |

- **Order:** it comes after tone mapping, so a table receives and returns the colors of the screen, in sRGB. What an editor
  does to a [capture](#rendering), a table does to the scene. What was above 1 is already gone, and only the exposure of
  the color grading brings it back.
- **Making one:** save a capture, change its colors in an editor, and export the change as a `.cube` file for sRGB. A
  change that depends on the place in the image, such as a blur, does not fit in a table.
- **Little by little:** nothing jumps while `Amount` and `Blend` change. A blend of 1 is the same as having the next table
  alone, so a game can then make it the first one and choose another next one.
- **Overlay:** it does not change.
- **Many colors:** the colors between two steps of a table are mixed, so one with sudden changes needs more steps. Tables
  with 33 suit most looks.
- **Limits:** what a table has below 0 or above 1 is cut when it is sent, before the mix between two steps. A table for HDR
  or for logarithmic colors does not work.
- **Errors:** an `Amount` or a `Blend` that is not from 0 to 1 throws `ArgumentOutOfRangeException` when it is set, and a
  `Blend` without a `Next` throws `ArgumentException`. `AddColorTable` also refuses a table made in code with a size
  that does not match its values, or with one that is not finite.
- **Removing:** `RemoveColorTable` releases a table, and a frame that uses it later throws `ArgumentException`. One that is
  not seen, because the amount or the blend leaves it out, is not checked, so it can be removed when a change ends.
- **Cost:** it has no pass of its own, and tone mapping uses another shader, which reads each table that is seen once. With
  33 steps, a table takes 281 KiB of the GPU, and with 65, 2.1 MiB. One with less than 17 gets 17 to 31
  texels on each side, so that the GPU finds the colors between two steps without error. Without a table, nothing is
  sent.

## Resolution of the scene

A scene can have fewer pixels than the window. It is drawn faster, and then stretched, while the overlay keeps the size
of the window and its text stays sharp:

```csharp
frame.Resolution = SceneResolution.Window; // The one of a new frame.
frame.Resolution = SceneResolution.FromScale(0.5f); // Half of the width and of the height.
frame.Resolution = SceneResolution.FromHeight(360, ImageFilter.Nearest); // Large pixels.
```

![The same scene at half of the size, smooth on the left and with large pixels on the right, under sharp text](prototypes/effects/resolution.png)

| `ImageFilter` | Size of the scene                               | Looks                                   |
| ------------- | ----------------------------------------------- | --------------------------------------- |
| `Linear`      | What was asked for                              | Smooth, a little blurred                |
| `Nearest`     | The window divided by a whole number, see below | Squares, all of them with the same size |

With `Nearest`, each pixel of the scene covers a whole number of pixels of the window. The number is rounded down, so
the scene never has fewer pixels than what was asked for. With a height of 360:

| Window      | Scene     | Each pixel covers |
| ----------- | --------- | ----------------- |
| 1920 × 1080 | 640 × 360 | 3 × 3             |
| 1600 × 900  | 800 × 450 | 2 × 2             |
| 3840 × 2160 | 640 × 360 | 6 × 6             |
| 1601 × 901  | 801 × 451 | 2 × 2             |

- **What is seen:** it is the same part of the world at any resolution, without bars or distortion. When the division is
  not exact, as in the last line, the pixels at the right and at the bottom are cut by the edge of the window.
- **Pointer:** every point of the world stays at the same place of the window. A game goes on giving the frame the
  projection for the window, and [picking](Engine.md#picking) does not know the resolution.
- **Limits:** a scale goes from above 0 to 1, a height starts at 1, and other values throw `ArgumentOutOfRangeException`.
  The scene is never larger than the window. With `Nearest`, asking for more than half of the window gives the size of
  the window.
- **`GetSize`** returns the size of the scene for a window, such as to show it to the player.
- **Changing it:** it can change in any frame, but the renderer then creates its textures again. It suits a menu, and not
  a value that changes in every frame.
- **Cost:** the size of the window has none. Any other one adds a draw over the whole window. The
  [effects showcase](prototypes/effects/Home.md#resolution) has the time at some resolutions.

The effects are drawn at the size of the scene, and look alike at any resolution:

| Effect            | At a lower resolution                                                                               |
| ----------------- | --------------------------------------------------------------------------------------------------- |
| Bloom             | The glow has about the same width in the window; below half of the size, it gets wider              |
| Ambient occlusion | The same radius in meters, with softer edges                                                        |
| Depth of field    | The same radius, because it is a part of the height                                                 |
| Fog, colors       | The same                                                                                            |
| Air               | The same grid, so the same detail and the same cost to calculate it                                 |
| Shadows           | The same map and the same [area](#the-area-with-shadows), because they do not follow the resolution |

- Edges have MSAA before the stretching, so large pixels have colors in between at the edges of the meshes.
- With large pixels, edges shimmer while the camera moves by less than one of them.

## Rendering

- `Render` draws and presents. It returns false when there was nothing to show, such as with the window minimized.
  Nothing waits for VSync in that case, so the loop should pause by itself.
- `Capture` draws outside the window, at any size, which takes the place of the one of the window for the
  [resolution](#resolution-of-the-scene). It waits for the GPU and writes a PNG file. The window may stay
  hidden behind others.
- `ReleaseUnusedTextures` releases the textures that the last frame did not use, of the ones that only some frames need:
  the ones of [depth of field](#depth-of-field), with the ones that only what is transparent needs apart, of the
  [air](#light-in-the-air), and of a scene with another
  [size](#resolution-of-the-scene) than the window. Call it after a frame without an effect that will not come back soon,
  such as in another place of the game.
  - The next frame that needs them creates them again, which can take as long as the first time. This is also true for what
    was [prepared](#preparing-the-effects).
  - The last frame is the one that `Render` or `Capture` drew. A `Render` that returned false does not count.
  - It does not wait for the GPU, so the memory is free a few frames later. Calling it again does nothing, and meshes and
    images stay.
- `Statistics` says what the last `Render` or `Capture` did: draws of each kind, changes of pipeline and of image, bytes
  sent to the GPU, and the time of the CPU.
- Each frame goes through the shadow map of the sun, [ambient occlusion](#effects-of-the-image), the light of the [air](#light-in-the-air), the scene with 4× MSAA,
  the [liquids](#liquids) and what is transparent in it, [depth of field](#depth-of-field), bloom, [color grading](#color-grading), tone mapping, and [color tables](#color-tables). A scene that is smaller than the
  window is then [stretched](#resolution-of-the-scene). The overlay comes last and none of them changes its colors.

### The area with shadows

The shadow map is a square of 4096 × 4096 texels seen from the sun. In every frame, the renderer places it over what the
camera sees, so a scene can have any size and be anywhere, and a game sets nothing.

- The area surrounds the part of the view between the lowest and the highest point of all the instances, and of the
  billboards that cast or take a shadow. With
  [`OrbitCamera`](Engine.md#camera) at its initial height and a scene 4 meters tall, that is about 40 meters, with 1 cm
  for each texel.
- It follows the zoom: the closer the camera, the sharper the shadows. Moving or turning the camera keeps the edges of
  still shadows as they are, because the area moves in whole texels.
- Something outside the screen casts its shadow into it, however far it is.
- The taller the scene, the larger the area and the softer the shadows, even when what is tall is not on the screen. A
  scene 30 meters tall has about 2 cm for each texel.
- With [`PerspectiveCamera`](Engine.md#perspective) at its initial height and angles, and the same scene, it is about 48
  meters. The more level the camera, the larger the area and the softer the shadows. Moving the target up or down changes
  the size of the area too, so the edges of still shadows can move a little.
- With another perspective, the area can go up to the far plane, so keep that plane as near as the scene allows.

### Shadows of what is not drawn

`AddCaster` adds a copy of a mesh that is only in the shadow map, such as the trees over a path that the camera sees from
above, or a wall behind it:

```csharp
frame.AddCaster(leaves, Matrix4x4.CreateTranslation(0, 20, 0));
```

- It shades the scene and the [light in the air](#light-in-the-air). It is not in the image, and neither ambient
  occlusion, the liquids, nor depth of field find it, so it can be in front of the camera.
- A [mask](#textures) leaves holes in the shadow. The rest of the mesh, such as its colors, changes nothing.
- It receives no shadow, so its height does not count for the area: a tall one leaves the other shadows as sharp as they
  were. The only thing that changes is how far toward the sun the map starts, which can move the edge of a shadow by a
  pixel.
- It costs its draw in the shadow map, whether or not its shadow reaches the screen. The same mesh can also be drawn by
  `AddInstance` in the same frame.

## How the times were measured

Every time in this wiki that names a Ryzen 5 5600G or a GeForce RTX 3060 was measured on the same computer on
2026-12-31, with nothing else running, on Windows 11 with version 621.47 of the NVIDIA driver and VSync off. Other
computers have other times, but what costs more than something else usually still does.

- Each one is the median of at least three rounds, one after the other. Two runs of the same program were almost always
  less than 1% apart in the times of the GPU and between frames, and less than 0.1 ms apart in the ones of the CPU.
- The load of the CPU and of the GPU was checked around each group of measures, and none was disturbed.
- The tables of the showcases have the time between frames, from their `--benchmark`. `eng/measure.py` measures them
  again and writes them with the smallest and the largest round. It runs from WSL, with an NVIDIA GPU.
- The times of the GPU alone, and of the first frames, came from test builds, because the renderer does not measure
  them.
