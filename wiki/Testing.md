# Testing

`Hecate.Testing` runs a whole game in a test: its loading, its frames, and its end. There is no window, graphics card, or
sound card, so it also works on Linux, and the test controls the clock and the devices.

```csharp
using System;
using System.Numerics;
using Hecate.Assets;
using Hecate.Core;
using Hecate.Graphics;
using Hecate.Hosting;
using Hecate.Input;
using Hecate.Testing;

using var run = TestHost.Start(new GameOptions("My game"), context => new MyGame(context));
run.Press(Key.Enter);
run.RunUntil(() => run.Game.Distance > 2, TimeSpan.FromSeconds(5));
Console.WriteLine(run.Frame.Meshes.Count);

internal sealed class MyGame(GameContext context) : Game {
  private bool _isMoving;
  private MeshId _triangle;

  public float Distance { get; private set; }

  public override void Load()
    => _triangle = context.Graphics.AddMesh(new MeshData("Triangle", [
      new MeshVertex(new Vector3(-1, -1, 0), Vector3.UnitZ, new Vector4(1, 1, 1, 0)),
      new MeshVertex(new Vector3(1, -1, 0), Vector3.UnitZ, new Vector4(1, 1, 1, 0)),
      new MeshVertex(new Vector3(0, 1, 0), Vector3.UnitZ, new Vector4(1, 1, 1, 0))
    ], [0, 1, 2]));

  public override void Update(in GameTime time) {
    _isMoving |= context.Input.WasPressed(Key.Enter);
    if (_isMoving) { Distance += time.Seconds; }
  }

  public override void Draw(RenderFrame frame, in FrameView view)
    => frame.AddInstance(_triangle,
      new MeshInstance(Matrix4x4.CreateTranslation(Distance, 0, 0), LinearColor.FromRgb(0x5FD9B4)));
}
```

Install it only in the project of the tests, with the same version of the other packages. It knows no test framework: what
goes wrong is an exception.

It runs the same loop as [`GameHost`](Hosting.md), so what that page says about the order and the rules of a game is also
true here.

## Time

Every frame advances exactly `TestOptions.FrameTime`, which is 1/60 s, whatever the computer takes. `FrameCount` and
`Elapsed` say how much has passed since the loading.

- `Advance` runs one frame, or as many as asked for.
- `RunUntil` runs frames until something happens. Its limit is time of the game, so it gives the same result on every
  computer. A condition that is true exactly at the limit is a success.
- A frame of more than 0.1 s advances the game only 0.1 s, as in the window.
- While `IsMinimized` is true, the time passes and nothing is drawn.

**The same test gives the same result** when the game takes its time from `GameTime` and its chance from a `Random` with a
seed. A game that reads a `Stopwatch`, the date, or the memory in use does not repeat what it shows of them.

## Devices

| Method   | Does                                                                                                 |
| -------- | ---------------------------------------------------------------------------------------------------- |
| `Press`  | Presses and releases keys and buttons, one after the other, with a frame for each change             |
| `Point`  | Moves the pointer, with its left button held or not, in a frame                                      |
| `Click`  | Goes to a place, presses, and releases, in three frames                                              |
| `Type`   | Types a text in a frame, when the game asked for it with `SetTextInput`                              |
| `Change` | Changes anything that [`InputState`](Input.md#reading) has, in the next frame, which it does not run |

Setting `Size` changes the size of the window. `GameContext.GetLabel` gives names that do not depend on the keyboard of
the computer, such as `Key.Enter`.

## What the game did

- **`Game`** is the game itself, with its own type.
- **`Frame`** is the [frame](Graphics.md#frames) that was drawn last, with what is left of the loading screen over it.
  Nothing has to be drawn to read it. Every frame uses the same object: to compare two, copy what matters, such as
  `run.Frame.Overlay.ToArray()`, before the next one.
- **`Audio`** has the samples of the last frame. What a frame changes is heard in the following one.
- **`GameContext.Graphics`** refuses what the renderer refuses: an invalid mesh or image, one that was removed, or a call
  from another thread. It only reads textures in RGBA8, and `Capture` throws `NotSupportedException`.

## The end

The game ends by itself, with `Close`, as when the player closes the window, or when the test disposes it. `IsRunning` says
it. When it ends in the middle of a `Press`, a `Click`, or an `Advance` of several frames, the rest does not happen.
Calling them again is an error.

| Exception                   | When                                                                                            |
| --------------------------- | ----------------------------------------------------------------------------------------------- |
| `TimeoutException`          | `RunUntil` reached its limit, and says the condition, or a work of the loading took too long    |
| `InvalidOperationException` | The game ended before the condition, or had already ended                                       |
| Any other                   | An error of the game, after everything was released. An error while closing does not replace it |

A work that the loading started in another thread runs for real, and the test waits for it before the next frame.
`TestOptions.WorkLimit`, which is 30 s, is the most that it can take. When it goes on after that, even with its
`Cancellation` cancelled, the test fails without calling `Game.Close`, because the work still uses what the game has. An
`Update` that never returns cannot be stopped.

## Many tests

Nothing is shared between two games, so tests can run at the same time. Give each one its own directory for the files that
the game writes.

Drawing the letters of an [atlas](UI.md#atlas) takes longer than hundreds of frames. When many tests start the same game,
draw it once, call `Update` with the height of the window, and let the game receive it. It can be shared while no test
changes the height. Keep at least one test that loads everything from the files.
