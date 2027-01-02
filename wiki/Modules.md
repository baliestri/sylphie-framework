# Modules

Hecate is a set of small projects in `src`, where each one does a single job. A game references only what it uses: a
server takes [Network](Network.md) and nothing that draws, and a game without multiplayer never loads a socket.

## Dependencies

| Module                    | Depends on                              | Outside packages                                                        |
| ------------------------- | --------------------------------------- | ----------------------------------------------------------------------- |
| [Core](Core.md)           | None                                    |                                                                         |
| [Input](Input.md)         | Core                                    |                                                                         |
| [Assets](Assets.md)       | None                                    | `SharpGLTF.Core`, `StbImageSharp`, `StbTrueTypeSharp`, `StbVorbisSharp` |
| [Animation](Animation.md) | Core, Assets                            |                                                                         |
| [Audio](Audio.md)         | Assets                                  |                                                                         |
| [Platform](Platform.md)   | Input                                   | `ppy.SDL3-CS`                                                           |
| [Graphics](Graphics.md)   | Assets, Platform                        | `ppy.SDL3-CS`                                                           |
| [Hosting](Hosting.md)     | Assets, Core, Graphics, Input, Platform |                                                                         |
| [Testing](Testing.md)     | Assets, Graphics, Hosting, Input        |                                                                         |
| [UI](UI.md)               | Assets, Core, Input                     |                                                                         |
| [Particles](Particles.md) | None                                    |                                                                         |
| [Network](Network.md)     | None                                    |                                                                         |
| [Engine](Engine.md)       | Core, Graphics, Particles, UI           | `Roxy.Entities`                                                         |

- Only Platform and Graphics know SDL, and no SDL type appears in their public members.
- Only Engine knows [Roxy DOTS](https://github.com/baliestri/roxy-dots). The other modules work without an ECS.
- Hosting runs a game without knowing the ECS, the interface, or the mixer. The others work without it.
- Only the tests of a game use Testing, which runs it with the loop of Hosting.
- UI and Particles do not know the renderer: they say what there is, and Engine copies it to the frame.
- Projects see only the references they declare (`DisableTransitiveProjectReferences`), so a dependency that is not in
  this table does not compile.

Every module is compatible with trimming and with [Native AOT](Getting-Started.md#native-aot), and the build fails when
one of them uses reflection that is not.

There is no ECS and no job system of its own, because both come from Roxy. Physics and the like enter when a prototype
needs them.

## Units and axes

- One unit is one meter. X points right, **Y points up**, and Z completes a right-handed system, as in glTF.
- Matrices are those of `System.Numerics`, with row vectors: `local * parent`, `view * projection`.
- Angles are in radians, and time is in seconds unless a name says ticks.
- Colors of the scene are linear; [`LinearColor`](Core.md#colors) converts them from `0xRRGGBB`. Colors of the
  interface are not converted; use [`UiColor`](UI.md#canvas) for them.
- Points of the screen that come from [Input](Input.md) go from (0, 0) at the top left to (1, 1) at the bottom right.
  Interface positions are in pixels, from the same corner.

## Errors

| Exception                                           | Means                                                                              |
| --------------------------------------------------- | ---------------------------------------------------------------------------------- |
| `AssetException`                                    | A model, font, sound, or shader file is missing or is not usable                   |
| `SdlException`                                      | An SDL operation failed; the message has the operation and the reason given by SDL |
| `ProtocolException`                                 | A peer sent data that does not follow the protocol                                 |
| `ArgumentException` and `InvalidOperationException` | The code that called the module has a mistake                                      |
