# Getting started

## Requirements

Hecate is developed in WSL and runs on Windows x64. It needs:

- WSL with access to Windows executables, and a graphics card that supports Direct3D 12.
- The .NET SDK **10.0.405** or a later patch of the same band.
- [`dxc`](https://github.com/microsoft/DirectXShaderCompiler/releases) in the `PATH`, to compile the shaders of
  [Graphics](Graphics.md). The packages have them compiled, so a game that installs them does not need it.

The repository has a [devenv](https://devenv.sh) with the SDK, `dxc`, and
[tasks](../CONTRIBUTING.md#building-and-testing) for the usual commands, and a `mise.toml` with the SDK.

Only [Platform](Platform.md) and [Graphics](Graphics.md) need Windows, and only when they run. Everything builds on
Linux, the tests run there, and so does a server.

## Building from source

```bash
dotnet build Hecate.slnx
dotnet test --solution Hecate.slnx
```

What to run before a commit is in [CONTRIBUTING](../CONTRIBUTING.md#before-you-submit).

## Referencing the modules

The modules are on [NuGet](https://www.nuget.org/profiles/baliestri), as pre-releases. `Hecate.Hosting` opens the window
and runs the game. `Hecate.Engine` brings every module that a game needs to draw, and
[Roxy DOTS](https://github.com/baliestri/roxy-dots) with its generators:

```bash
dotnet add package Hecate.Hosting --prerelease
dotnet add package Hecate.Engine --prerelease
```

[Animation](Animation.md), [Audio](Audio.md), and [Network](Network.md) are installed on their own, and
[Testing](Testing.md) in the project of the tests. Use the same version
of every `Hecate.*` package: they change together, and the API changes without notice.

A project can also reference the modules straight from the repository, such as from a submodule:

```xml
<ItemGroup>
  <ProjectReference Include="path/to/src/Hecate.Engine/Hecate.Engine.csproj" />
  <ProjectReference Include="path/to/src/Hecate.Hosting/Hecate.Hosting.csproj" />
  <PackageReference Include="Roxy.Entities" Version="1.6.0" />
</ItemGroup>
```

Inside the repository, projects declare every module they use, even the ones that another reference would bring, and
take package versions from `Directory.Packages.props`.

## A first window

This complete `Program.cs` opens a window with a cube on the ground. `Q` and `E` turn the camera, the wheel zooms, and
`Esc` closes it. [Hosting](Hosting.md) opens the window and calls the game:

```csharp
using System;
using System.Collections.Generic;
using System.Numerics;
using Hecate.Assets;
using Hecate.Core;
using Hecate.Engine;
using Hecate.Graphics;
using Hecate.Hosting;
using Hecate.Input;

return GameHost.Run(new GameOptions("First window"), context => new FirstGame(context));

internal sealed class FirstGame(GameContext context) : Game {
  private readonly OrbitCamera _camera = new();

  private readonly MeshInstance _cube = new(Matrix4x4.CreateTranslation(0, 0.5f, 0), LinearColor.FromRgb(0x5FD9B4));

  private readonly MeshInstance _ground = new(
    Matrix4x4.CreateScale(8, 0.2f, 8) * Matrix4x4.CreateTranslation(0, -0.1f, 0), LinearColor.FromRgb(0xD9A858));

  private MeshId _box;

  public override void Load()
    => _box = context.Graphics.AddMesh(CreateBox());

  public override void Update(in GameTime time) {
    var input = context.Input;
    if (input.WasPressed(Key.Escape)) { context.Exit(); }

    if (input.WasPressed(Key.Q)) { _camera.Turn(-1); }

    if (input.WasPressed(Key.E)) { _camera.Turn(1); }

    _camera.Zoom(input.Wheel);
    _camera.Update(time.Seconds);
  }

  public override void Draw(RenderFrame frame, in FrameView view) {
    frame.View = _camera.View;
    frame.Projection = _camera.GetProjection(view.Aspect);
    frame.AddInstance(_box, _ground);
    frame.AddInstance(_box, _cube);
  }

  // A box of 1 x 1 x 1 around the origin. Games load their meshes from files instead.
  private static MeshData CreateBox() {
    var vertices = new List<MeshVertex>();
    var indices = new List<uint>();
    ReadOnlySpan<Vector3> normals =
      [Vector3.UnitX, -Vector3.UnitX, Vector3.UnitY, -Vector3.UnitY, Vector3.UnitZ, -Vector3.UnitZ];
    foreach (var normal in normals) {
      var side = new Vector3(normal.Y, normal.Z, normal.X);
      var up = Vector3.Cross(normal, side);
      var first = (uint)vertices.Count;
      ReadOnlySpan<Vector3> corners = [-side - up, side - up, side + up, up - side];
      foreach (var corner in corners)
        vertices.Add(new MeshVertex((normal + corner) / 2, normal, new Vector4(1, 1, 1, 0)));

      indices.AddRange([first, first + 1, first + 2, first, first + 2, first + 3]);
    }

    return new MeshData("Box", [.. vertices], [.. indices]);
  }
}
```

From WSL, publish it for Windows and open the executable:

```bash
dotnet publish -c Release -r win-x64 --self-contained -o publish
```

The compiled shaders of [Graphics](Graphics.md) follow the package or the reference and end in `Shaders`, next to the
executable. The symbols of [UI](Screens.md#symbols) end in `Symbols`.

### Native AOT

Every module is compatible with [Native AOT](https://learn.microsoft.com/dotnet/core/deploying/native-aot/), which
compiles the game to machine code: the player does not need .NET, and the files take much less space. Add it to the
project of the game:

```xml
<PropertyGroup>
  <PublishAot>true</PublishAot>
</PropertyGroup>
```

The compiler cannot make a Windows program from Linux, so this publish does not work from WSL. Run it on Windows, in
another copy of the game, with the C++ tools of Visual Studio installed:

```powershell
dotnet publish -c Release -r win-x64 -o publish
```

A game that loads models gets warnings about `SharpGLTF.Core`, the library that [Assets](Assets.md) uses to read them.
Models load the same, and only the message about an invalid one has less detail. If the project has
`TreatWarningsAsErrors`, they stop the publish, unless it also has this property:

```xml
<IlcTreatWarningsAsErrors>false</IlcTreatWarningsAsErrors>
```

## Without the host

The host is a convenience: a program can create the window, the device, and the renderer, and have a loop of its own.
This is the same window, with the same `CreateBox`:

```csharp
// Declared in the order of creation, so that they are disposed in the opposite one.
using var window = new SdlWindow(1280, 720, "First window");
using var device = new GpuDevice(window);
using var renderer = new SceneRenderer(device, Path.Combine(AppContext.BaseDirectory, "Shaders"));

var box = renderer.AddMesh(CreateBox());
var ground = new MeshInstance(Matrix4x4.CreateScale(8, 0.2f, 8) * Matrix4x4.CreateTranslation(0, -0.1f, 0),
  LinearColor.FromRgb(0xD9A858));
var cube = new MeshInstance(Matrix4x4.CreateTranslation(0, 0.5f, 0), LinearColor.FromRgb(0x5FD9B4));

var input = new InputState();
var camera = new OrbitCamera();
var frame = new RenderFrame();
var previous = Stopwatch.GetTimestamp();
while (true) {
  input.BeginFrame();
  if (!window.PumpEvents(input) || input.WasPressed(Key.Escape)) { break; }

  var now = Stopwatch.GetTimestamp();
  var seconds = (float)Stopwatch.GetElapsedTime(previous, now).TotalSeconds;
  previous = now;

  if (input.WasPressed(Key.Q)) { camera.Turn(-1); }

  if (input.WasPressed(Key.E)) { camera.Turn(1); }

  camera.Zoom(input.Wheel);
  camera.Update(seconds);

  var size = window.PixelSize;
  frame.Clear();
  frame.View = camera.View;
  frame.Projection = camera.GetProjection(size.X / size.Y);
  frame.AddInstance(box, ground);
  frame.AddInstance(box, cube);
  if (!renderer.Render(frame)) { Thread.Sleep(16); } // Nothing to show, such as when minimized.
}
```

[Platform](Platform.md#rules-of-use) and [Graphics](Graphics.md#device-and-renderer) have the rules of these objects.

## Where to go next

- [Hosting](Hosting.md) for loading behind a screen, fixed steps, and sound.
- [Modules](Modules.md) for how the parts fit together.
- [Engine](Engine.md) to keep the scene in a World instead of adding instances by hand.
- [Assets](Assets.md) to load models made in Blender.
- [Animation](prototypes/animation/Home.md), [Audio](prototypes/audio/Home.md),
  [Effects](prototypes/effects/Home.md), [Images](prototypes/images/Home.md), [Input](prototypes/input/Home.md),
  [Interface](prototypes/interface/Home.md), [Lighting](prototypes/lighting/Home.md),
  [Liquids](prototypes/liquids/Home.md), [Network](prototypes/network/Home.md), and [Scene](prototypes/scene/Home.md) for small programs that show one
  capability each.
- [Coverage](prototypes/Coverage.md) to find the showcase that has a capability.
