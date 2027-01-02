<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/brand/logo-dark.png">
  <img src="docs/brand/logo-light.png" alt="Hecate" width="360">
</picture>

A modular .NET framework for 3D games seen from above, from rendering to multiplayer. Today, the camera is isometric or
has perspective, and turns in 90° steps.

Hecate is not a general-purpose engine. It is a set of small modules that grows with the games made on it, where each
one does a single job and can be used without the ones above it. Entities, components, and systems come from
[Roxy DOTS](https://github.com/baliestri/roxy-dots).

> [!IMPORTANT]
> Hecate is at an early stage. Its API changes without notice, its packages are pre-releases, and the client runs only on
> Windows x64.

## What it is today

Eleven [modules](wiki/Modules.md), from the lowest to the highest:

- **`Hecate.Core`.** Easing, linear colors, rays, and a fixed-step clock.
- **`Hecate.Input`.** Keyboard, mouse, and controller, and the actions that players can bind to them,
  independent of the platform.
- **`Hecate.Assets`.** Loads models and animations from glTF binary files, fonts from TrueType files, images from
  PNG files, color tables from `.cube` files, sounds from WAV files, and music from OGG files.
- **`Hecate.Animation`.** Skeletons, clips, an animator that fades from one clip to the next, and the frames of an
  image.
- **`Hecate.Audio`.** Plays sounds in groups with volumes of their own, places them in the scene, fades from one music
  to the next, and mixes everything.
- **`Hecate.Particles`.** Fire, smoke, rain, and other effects described by data, with a simulation that repeats.
- **`Hecate.Platform`.** The window, its events, and the output of the sound, on SDL3.
- **`Hecate.Graphics`.** A Direct3D 12 renderer on SDL GPU: instanced meshes, images that stand in
  the scene with its light and shadows, a sun with soft shadows, up to 256 point lights, ambient occlusion, bloom, fog,
  light in the air, depth of field, color grading, color tables, and frame capture to PNG.
- **`Hecate.Hosting`.** Runs a game: its window, its loading, its frames, and its end.
- **`Hecate.Testing`.** Runs a whole game in a test, without a window, and with a clock that the test controls.
- **`Hecate.UI`.** Screens composed from C# functions, text, and images, as rectangles that any renderer can draw.
- **`Hecate.Network`.** Binary messages over WebSocket, for servers and clients, with limits on size, queue, and
  silence.
- **`Hecate.Engine`.** Joins the others to the ECS: transforms, mesh renderers, the cameras, and the
  extraction of a frame from a World.

Only `Platform` and `Graphics` know SDL, only `Engine` knows Roxy, and `Network` and `Particles` depend on no
other module.

## Design principles

Hecate grows from what a playable prototype needs, and nothing enters before it has a use. Rules live in plain code
that runs without a window, a GPU, or a connection, so they can be tested. In multiplayer, the server decides and the
client shows.

## A taste

```csharp
using System;
using System.Numerics;
using Roxy.Entities;
using Hecate.Engine;
using Hecate.Graphics;

var runtime = new RuntimeBuilder().AddModule<EngineModule>().AddModule<GameModule>().Build();
using var world = runtime.CreateWorld();

var lantern = world.Create();
world.Add(lantern, new Transform { World = Matrix4x4.Identity });
world.Add(lantern, new MeshRenderer { Mesh = new MeshId(0), Tint = Vector4.One });
world.Add(lantern, new Spin { Speed = MathF.PI });

// The camera is isometric and turns by 90 degrees.
var camera = new OrbitCamera();
camera.Turn(1);

const float SECONDS = 1f / 60;
SpinSystem.Prepare(world).Run(default, SECONDS);
camera.Update(SECONDS);

// A frame is plain data. In a game, SceneRenderer.Render(frame) draws it on the GPU.
var frame = new RenderFrame { View = camera.View, Projection = camera.GetProjection(16f / 9) };
new RenderExtractor(world).Extract(frame);
Console.WriteLine(frame.GetInstances(new MeshId(0)).Length); // 1

[Module]
public partial struct GameModule;

[Component]
public struct Spin : IComponent {
  public float Speed;
}

[System]
public readonly partial struct SpinSystem : ISystem {
  public void Execute(ref Transform transform, in Spin spin, [Input] in float seconds)
    => transform.World = Matrix4x4.CreateRotationY(spin.Speed * seconds) * transform.World;
}
```

## Getting started

The modules are on NuGet. `Hecate.Hosting` opens the window and runs the game, and `Hecate.Engine` brings the ones that a
game needs to draw:

```bash
dotnet add package Hecate.Hosting --prerelease
dotnet add package Hecate.Engine --prerelease
```

Hecate is developed in WSL and runs on Windows. It needs a graphics card that supports Direct3D 12, the .NET SDK
10.0.405 or a later patch, and, to build it from source,
[`dxc`](https://github.com/microsoft/DirectXShaderCompiler/releases) in the `PATH`. [devenv](https://devenv.sh) provides
the last two.

```bash
dotnet build Hecate.slnx
dotnet test --solution Hecate.slnx
```

[Getting started](wiki/Getting-Started.md) goes from here to a window with a cube on it.

## Prototypes

Prototypes live in `src/prototype`. Each one is a showcase: it demonstrates one capability by itself, with neutral
content, and is the place to learn an API. The HD-2D one is the exception: it shows how several of them look together.

| Showcase                                                 | Shows                                                                                          |
| -------------------------------------------------------- | ---------------------------------------------------------------------------------------------- |
| [Animation](wiki/prototypes/animation/Home.md)           | Clips, a skeleton, and fading from one clip to the next                                        |
| [Assets](wiki/prototypes/assets/Home.md)                 | Two scenes from a pack that a tool prepares, and how they replace each other                   |
| [Audio](wiki/prototypes/audio/Home.md)                   | Sounds and music, their volumes and positions, and a recording of the mix                      |
| [Authentication](wiki/prototypes/authentication/Home.md) | Accounts in a server, passwords, and tickets                                                   |
| [Effects](wiki/prototypes/effects/Home.md)               | Ambient occlusion, bloom, fog, depth of field, color grading, and light in the air, on and off |
| [Images](wiki/prototypes/images/Home.md)                 | Characters and plants drawn as images, with light and shadows                                  |
| [Input](wiki/prototypes/input/Home.md)                   | Actions, controllers, and changing the bindings                                                |
| [Interface](wiki/prototypes/interface/Home.md)           | Controls, layout, text, dragging, options, and what a game shows                               |
| [Lighting](wiki/prototypes/lighting/Home.md)             | The sun, point lights, shadows, glow, and transparency                                         |
| [Liquids](wiki/prototypes/liquids/Home.md)               | Water, mud, and lava, with foam, a river, and surfaces that meet                               |
| [Network](wiki/prototypes/network/Home.md)               | A server, its clients, and why connections end                                                 |
| [HD-2D](wiki/prototypes/hd2d/Home.md)                    | A village in 3D with characters in pixel art, fire, and rain                                   |
| [Particles](wiki/prototypes/particles/Home.md)           | Fire, smoke, rain, and other effects made of particles                                         |
| [Scene](wiki/prototypes/scene/Home.md)                   | Models, entities, both cameras, and picking                                                    |
| [Watermill](wiki/prototypes/watermill/Home.md)           | One cinematic shot of a mill in HD-2D, with rays of sun, blur, and water                       |

```bash
./eng/run-showcase.sh lighting --preset night
```

![A dark corner with eight colored lights over simple shapes](wiki/prototypes/lighting/night.png)

## Documentation

- [Wiki](wiki/Home.md): how each module behaves today, with complete examples.
- [Coverage](wiki/prototypes/Coverage.md): which showcase has each capability.
- [Contributing](CONTRIBUTING.md): building, validating, and submitting changes.

## The name

Hecate is the Greek goddess of magic, night, and crossroads.

## License

Hecate Framework is released under the [zlib/libpng License](LICENSE.md).

The libraries that it uses keep their own licenses.

The prototypes use the [Varela Round](https://github.com/google/fonts/tree/main/ofl/varelaround) font, under the
[SIL Open Font License 1.1](src/prototype/Fonts/VarelaRound-OFL.txt).
