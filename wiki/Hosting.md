# Hosting

`Hecate.Hosting` runs a game: it opens the window, loads the game behind a screen, calls it in each frame, and releases
everything in the right order. The other modules [work without it](Getting-Started.md#without-the-host).

```csharp
using System;
using System.Numerics;
using Hecate.Assets;
using Hecate.Core;
using Hecate.Graphics;
using Hecate.Hosting;
using Hecate.Input;

return GameHost.Run(new GameOptions("My game") { Width = 1280, Height = 720 }, context => new MyGame(context));

internal sealed class MyGame(GameContext context) : Game {
  private float _angle;
  private MeshId _triangle;

  public override void Load()
    => _triangle = context.Graphics.AddMesh(new MeshData("Triangle", [
      new MeshVertex(new Vector3(-1, -1, 0), Vector3.UnitZ, new Vector4(1, 1, 1, 0)),
      new MeshVertex(new Vector3(1, -1, 0), Vector3.UnitZ, new Vector4(1, 1, 1, 0)),
      new MeshVertex(new Vector3(0, 1, 0), Vector3.UnitZ, new Vector4(1, 1, 1, 0))
    ], [0, 1, 2]));

  public override void Update(in GameTime time) {
    if (context.Input.WasPressed(Key.Escape)) { context.Exit(); }

    _angle += time.Seconds;
  }

  public override void Draw(RenderFrame frame, in FrameView view) {
    frame.View = Matrix4x4.CreateLookAt(new Vector3(0, 0, 5), Vector3.Zero, Vector3.UnitY);
    frame.Projection = Matrix4x4.CreateOrthographic(view.Aspect * 3, 3, 0.1f, 10);
    frame.AddInstance(_triangle, new MeshInstance(Matrix4x4.CreateRotationZ(_angle), LinearColor.FromRgb(0x5FD9B4)));
  }
}
```

It depends on Platform and Graphics, and not on Engine, UI, or Audio: a game chooses whether to use them.

## The life of a game

| Member        | When                                                                                            |
| ------------- | ----------------------------------------------------------------------------------------------- |
| Constructor   | There is a window, and still no graphics card. The place to start [reading files](#loading)     |
| `Load`        | Once, when there is a graphics card                                                             |
| `Update`      | Once in each frame, after the events of the window                                              |
| `FixedUpdate` | After `Update`, as many times as the [fixed steps](#time) need, which can be none               |
| `Draw`        | After them, with a frame that is already clear. The host draws it                               |
| `Close`       | Once, also after an error, when a part of the game may not exist. Dispose what the game created |

Everything runs in the thread of the window.

- `GameContext.Exit` ends the game before the next frame is drawn. In `Load`, the game never starts.
- `Run` returns 0, or 1 after it writes why a file or the computer does not let the game run, which are `AssetException`
  and `SdlException`. Other errors go through it.
- Everything is released before `Run` returns or throws: the sound, the game, the renderer, the device, and the window,
  in this order, each one even if another failed. The first error is the one that is seen.

## What a game receives

`GameContext` has the [input](Input.md#reading), the size of the window, and what `SdlWindow` does for a game:
`GetLabel`, `SetTextInput`, and `Rumble`. It also has:

- **`Graphics`**, an [`IGraphicsResources`](Graphics.md#what-a-game-sends): meshes, images, color tables, and the formats
  that the graphics card reads. It does not draw, which is what the host does.
- **`SetOverlayImage`**, which waits for the end of the loading, because the screen uses an image of its own.
- **`PlaySound`**, which takes the function that gives the samples, such as `AudioMixer.Read`, and starts when the
  loading ends. An error in the function ends the game.
- **`Statistics`** of the previous frame, and **`SetVerticalSync`**, to measure.
- **`Capture`**, which saves a frame that the game filled to a PNG file, also in `Load`.

## Time

- `GameTime.Seconds` is what the game advances, and is never more than 0.1 s. After a longer stop, the game goes on from
  where it was. `Elapsed` and `Total` have no limit, and are for measurements.
- `GameOptions.FixedStepsPerSecond` turns on `FixedUpdate`. A frame has at most the steps of 0.1 s, and one more that the
  previous frames left, so a slow computer makes the game slower and never accumulates steps.
- `FrameView.Interpolation` is the part of the next step that already passed, from 0 to 1. Draw what moves in the steps
  between its last two positions.
- **While the window is minimized**, `Update` and `FixedUpdate` go on, and `Draw` does not run.

**What the player pressed belongs to `Update`.** A frame can have no step, or several, so a step would miss a press or see
it again. Keep what the player asked for, and let a step take it:

```csharp
public override void Update(in GameTime time)
  => _isJumpAsked |= context.Input.WasPressed(Key.Space);

public override void FixedUpdate(float seconds) {
  if (_isJumpAsked) { Jump(); }

  _isJumpAsked = false;
}
```

`GameContext.Input` throws `InvalidOperationException` in a step. The host does not see who keeps the `InputState`, or
reads a [`PlayerInput`](Input.md#actions), which has the same problem there.

## Loading

`GameContext.Loading` keeps the window alive while the game loads:

```csharp
public MyGame(GameContext context) {
  _context = context;
  _context.Loading.Steps = 2;
  _readModel = _context.Loading.Begin(() => ModelLoader.Load("tower.glb")); // In another thread.
}

public override void Load() {
  var model = _context.Loading.Wait(_readModel); // The first step.
  using var upload = _context.Graphics.BeginUpload(model.Meshes);
  _meshes = _context.Loading.Send(upload);
  _context.Loading.Step(); // The second one.
}
```

- **Only the thread of the window uses the graphics card.** `Begin` takes to another thread what only needs the
  processor, from the constructor on.
- `Steps` says how many steps the progress has. `Wait` and `Step` count one each, and `Send` counts none.
- **When the player closes the window**, `Cancellation` is cancelled, and `Wait`, `Send`, and `Step` throw
  `OperationCanceledException`, which the host expects. It waits for the work that already started before `Close`, so
  work that takes long should receive the token.

### The screen

`GameOptions.LoadingScreen` takes an `ILoadingScreen`, which has an image, a color for the background, and the rectangles
to draw for a progress from 0 to 1. The host does the rest: it draws the screen before there is a graphics card, moves
the progress without jumps, and hides it at the end. Any key skips the end. Without a screen, the window has nothing in
it until the first frame.

`LogoScreen.cs`, in `src/prototype/Loading`, is the one of the showcases.

## Tests

[Testing](Testing.md) runs the same game without a window, in the same loop, with a clock that the test controls.

## More than one program

`GameOptions` is a record, so two programs of the same game can share a value and change a part of it:
`MyGameOptions.Default with { Title = "My game - Editor" }`. The theme and the fonts belong to the game, and the host does
not know them.
