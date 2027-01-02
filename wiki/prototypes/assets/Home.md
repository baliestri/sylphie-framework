# Assets showcase

`Prototype.Assets` shows two scenes and an interface that come from one file, `assets.hpak`. It is an example of how a
game can have its own pipeline: a tool prepares the files of the artists before, and the program only reads what is ready.

![The mill, with a panel that says what each texture took from the pack](mill.png)

**This is not a format of Hecate.** The pack belongs to the showcase, has only what the showcase needs, and can change in
any version. Hecate gives the parts that any format needs, and the format is for each game to choose. To write one,
start with [a pipeline of a game](../../Assets.md#a-pipeline-of-a-game).

## Run it

```bash
devenv tasks run prototype:assets
```

| Option              | Does                                                                                       |
| ------------------- | ------------------------------------------------------------------------------------------ |
| `--scene`           | First scene: `mill` or `village`                                                           |
| `--texture`         | Takes the textures in `bc7` or in `rgba8`. Without it, the showcase chooses                |
| `--source`          | With `files`, reads the original files and not the `pack`                                  |
| `--originals <dir>` | The `src` directory of the repository, for `--source files`                                |
| `--size WxH`        | Size of the window or of the capture                                                       |
| `--capture <file>`  | Saves a frame to a PNG file instead of playing                                             |
| `--panel`           | With `on`, the capture has the panel too, whose times are never the same                   |
| `--measure <n>`     | Loads each scene this many times, one after the other, and writes the times and the memory |

`1` and `2`, or the buttons, change the scene. `Q` and `E` turn the camera, the wheel changes the zoom, and `Esc` closes.

## From the files to the screen

| Step                                                         | Where                        | With                                                                                                                    |
| ------------------------------------------------------------ | ---------------------------- | ----------------------------------------------------------------------------------------------------------------------- |
| Reads the GLB, PNG, and TTF files                            | `Prototype.Assets.Builder`   | `ModelLoader` and `ImageLoader`                                                                                         |
| Prepares the vertices and the textures                       | `Prototype.Assets.Builder`   | `MeshVertex` and [`TextureData`](../../Graphics.md#textures-prepared-before)                                            |
| Writes the pack                                              | `Prototype.Assets.Builder`   | Code of the showcase                                                                                                    |
| Reads one asset, and checks it                               | `Packs/PackReader.cs`        | Code of the showcase                                                                                                    |
| Loads the parts of a scene, outside the thread of the window | `Packs/PackSource.cs`        | [`AssetSet.AddAsync`](../../Assets.md#assets-that-a-game-loads-by-itself)                                               |
| Chooses the format of each texture                           | `Scenes/TextureChoice.cs`    | `IGraphicsResources.Supports`                                                                                           |
| Sends a part in each frame                                   | `Scenes/SceneLoader.cs`      | [`BeginImageUpload`](../../Graphics.md#sending-images-in-parts) and [`BeginUpload`](../../Graphics.md#sending-in-parts) |
| Draws the interface                                          | `Interface/ShowcaseTheme.cs` | [`Atlas`](../../UI.md#fonts-and-images-from-anywhere) with functions                                                    |

The build of the showcase runs the builder, which works on Linux and on Windows and needs no graphics card. It runs again
when one of the files, the builder, or the format changes.

## Changing the scene

There is one scene at a time in the memory. `SceneSwitcher` removes the one that is there before it asks for another one,
and this also works in the middle: what is being read is cancelled, an upload that is not complete is disposed, and the
images that are already in the GPU are removed. The interface is loaded apart and stays. The tests do this in each step,
and with failures, without a graphics card.

![The village, whose houses come from the same pack](village.png)

## What is in the pack

The file has a header, an index, and each asset by itself, so that reading one reads only its bytes. `PackFormat.cs` has
the details.

- **Vertices and indices** are as `MeshVertex` has them in memory. The header has a vertex with another value in each
  number, and a program whose vertices are not the same refuses the file, even when they have the same size.
- **Textures** are ready for the GPU. The large ones are there twice, in RGBA8 and in BC7. Small pixel art is only in
  RGBA8, because BC7 mixes its colors.
- **The font** is the TTF file, because the interface draws it again for each height of the window.
- **Compression** is Brotli, which .NET has, for each asset by itself. What does not become 5% smaller stays as it is.
- **Numbers of the format**, such as the one that means BC7, belong to it and are not the ones of an `enum` of Hecate.

A pack can be damaged, old, or made by someone else, so the reader believes nothing: every place, size, and reference is
checked before memory is taken for it, and each asset has a SHA-256. The hash finds damage. It does not say who made the
file.

The compressor of BC7 in the builder is only an example, with two of the eight modes. A game would use a tool made for it.

## With Native AOT

On Windows, this compiles the showcase to [machine code](../../Getting-Started.md#native-aot):

```powershell
dotnet publish src/prototype/Prototype.Assets -c Release -r win-x64 -p:NativeAot=true -o publish
```

A feature switch, `OriginalReaders`, then leaves out what only the original files need, and `--source files` says so. With
`-p:HasOriginals=true` the program keeps it, which is only good to compare both:

|                                  | Only the pack | With the original files |
| -------------------------------- | ------------- | ----------------------- |
| The program, without `SDL3.dll`  | 4.3 MB        | 8.2 MB                  |
| `SharpGLTF.Core`                 | No            | Yes, with its warnings  |
| `StbImageSharp`, which reads PNG | 62 KB         | 68 KB                   |

The reader of PNG stays because `Atlas` can also read files by itself, and the compiler cannot know that it never will.

## What it changes

Both sources give the same image: the captures of the original files and of the pack in RGBA8 are equal, byte by byte. With
BC7, 12% of the pixels of the mill and 16% of the village are different, by 0.3 and 1.0 of 255 on average.

These are of the version compiled with Native AOT, in a window of 1280 × 720, on a Ryzen 5 5600G with a GeForce RTX 3060.
Each time is the middle of 50 loads, and then the middle of three runs:

|                                        | Original files | Pack, RGBA8 | Pack, BC7     |
| -------------------------------------- | -------------- | ----------- | ------------- |
| Files on the disk                      | 8.8 MB         | 4.0 MB      | The same file |
| Mill: read and decompressed            | 83 ms          | 43 ms       | 42 ms         |
| Mill: sent to the GPU                  | 25 ms          | 28 ms       | 26 ms         |
| Mill: from the request to the image    | 114 ms         | 79 ms       | 74 ms         |
| Mill: memory allocated by .NET         | 60.8 MB        | 14.4 MB     | 10.6 MB       |
| Village: read and decompressed         | 7 ms           | 4 ms        | 3 ms          |
| Village: sent to the GPU               | 13 ms          | 14 ms       | 14 ms         |
| Village: from the request to the image | 32 ms          | 33 ms       | 33 ms         |
| Village: memory allocated by .NET      | 6.8 MB         | 2.6 MB      | 1.4 MB        |
| Longest frame while a scene loads      | 14 ms          | 15 ms       | 15 ms         |
| Peak of the memory of the program      | 423 MB         | 334 MB      | 294 MB        |
| Memory of the GPU, with the mill open  | 188 MB         | 188 MB      | 185 MB        |

The times change from one run to another, by up to 35 ms in the mill, so only the large differences mean something: the
pack is read in half of the time and allocates much less. Most of the memory of the GPU is of the renderer and not of the
scenes, and for this reason BC7 changes it little here.

With 2,400 loads, one after the other, the memory of the program goes up at the start, and then stays between 225 and
260 MB. The one of the GPU stays between 257 and 268 MB, without growing.

## Modules

| Module                        | Used for                                                    |
| ----------------------------- | ----------------------------------------------------------- |
| [Assets](../../Assets.md)     | The sets that load, and the data that the pack has          |
| [Core](../../Core.md)         | The signals that the panel follows                          |
| [Engine](../../Engine.md)     | The camera, and the interface in the frame                  |
| [Graphics](../../Graphics.md) | The scenes, the uploads, and the formats of the textures    |
| [Input](../../Input.md)       | The keys that change the scene and move the camera          |
| [Hosting](../../Hosting.md)   | The window, the loading, and the frames                     |
| [Platform](../../Platform.md) | The error of the graphics card                              |
| [UI](../../UI.md)             | The panel, with a font and images that are only in the pack |
