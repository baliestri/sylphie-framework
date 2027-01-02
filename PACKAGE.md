# Hecate

A modular .NET framework for 3D games seen from above, from rendering to multiplayer. It is a set of small modules,
where each one does a single job and can be used without the ones above it.

> **Early stage.** The API changes without notice between versions, and the client runs only on Windows x64. Use the same
> version of every `Hecate.*` package.

## Installing

`Hecate.Hosting` opens the window and runs the game, and `Hecate.Engine` brings every module that a game needs to draw:

```bash
dotnet add package Hecate.Hosting --prerelease
dotnet add package Hecate.Engine --prerelease
```

The others are installed on their own: `Hecate.Animation`, `Hecate.Audio`, and `Hecate.Network`. `Hecate.Testing` is for
the tests of a game, which it runs without a window.

## Documentation

- [Getting started](https://hecate.baliestri.dev/docs/getting-started), up to a window with a cube on it.
- [Modules](https://hecate.baliestri.dev/docs/modules), for what each package does and depends on.
- [Source code and issues](https://github.com/baliestri/hecate-framework).

Hecate is released under the zlib/libpng License, in `LICENSE.md`. The libraries that it uses keep their own licenses.
