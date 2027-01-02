# Assets

`Hecate.Assets` reads files into plain data: models and animations from binary glTF, fonts from TrueType, images
from PNG, color tables from `.cube`, sounds from WAV, and music from OGG. It does not know the GPU or the sound card, so the same files can be
checked by tests.

## Example

This complete `Program.cs` loads the tower of the [scene showcase](prototypes/scene/Home.md) and the font of the
prototypes, from the root of the repository:

```csharp
using System;
using System.Linq;
using Hecate.Assets;

var model = ModelLoader.Load("src/prototype/Prototype.Scene/Assets/tower.glb");
var tower = model.Nodes.Single(node => node.Name == "Tower");
var mesh = model.Meshes[tower.Mesh!.Value];
Console.WriteLine(model.Nodes.Count);        // 2
Console.WriteLine(mesh.Indices.Length % 3);  // 0

var font = FontLoader.Load("src/prototype/Fonts/VarelaRound-Regular.ttf", 22);
Console.WriteLine(font.Image.Width);               // 512
Console.WriteLine(font.Glyphs.ContainsKey('ç'));   // True
Console.WriteLine(font.Image.Pixels.Length == font.Image.Width * font.Image.Height * 4); // True

try { ModelLoader.Load("missing.glb"); }
catch (AssetException) { Console.WriteLine("missing model"); } // missing model
```

## Reading from memory

Every loader also has a `Read`, which takes the whole content of a file and a name for the message of an error. `Load`
only reads the file and calls it. Use `Read` for what does not come from the disk, such as a download. It does not
change the content that it receives.

## Loading while the game runs

`AssetSet` reads and decodes files in the background, so the window goes on. This complete `Program.cs` loads two of
them:

```csharp
using System;
using System.Threading;
using Hecate.Assets;

using var cancellation = new CancellationTokenSource();
var set = new AssetSet();
var tower = set.Add("src/prototype/Prototype.Scene/Assets/tower.glb", ModelLoader.Read);
var font = set.Add("src/prototype/Fonts/VarelaRound-Regular.ttf",
  (content, name) => FontLoader.Read(content, name, 22));

var loading = set.LoadAsync(cancellation.Token);
while (!loading.IsCompleted) { Thread.Sleep(1); } // A game draws a frame here, with set.Progress.

loading.GetAwaiter().GetResult(); // Throws AssetException when a file is missing or damaged.
Console.WriteLine(set.Progress);                          // 1
Console.WriteLine(tower.Value.Nodes.Count);               // 2
Console.WriteLine(font.Value.Glyphs.ContainsKey('ç'));    // True
```

- **Look at the task, do not wait for it.** In the loop of a game, check `IsCompleted` in each frame, as above. The code
  after an `await` could run in another thread, and the window and the renderer only accept the one that created them.
- **Progress** counts the assets that are ready, from 0 to 1, and never goes back. Every asset counts the same, so it does
  not tell how much time is left. It reaches 1 only when all of them are ready.
- **The values** are available when the whole set is loaded. Before that, and after a failure or a cancellation, `Value`
  throws `InvalidOperationException`.
- **The first failure ends the set.** The task fails with an `AssetException` that has the path. Put what a game can
  live without in another set.
- **Cancelling** ends the task as cancelled, after the asset in progress stops.
- **Each set loads once.** To load again, create another.

A set has nothing to dispose of. When it ends, it no longer refers to what it loaded, which stays in memory while the
game keeps the `Asset` that it received. The meshes of a model are not needed after they are in the
[GPU](Graphics.md#sending-in-parts). What two scenes use can go in a set of its own, which is not loaded again.

### Files from somewhere else

`AssetSet` receives a function that returns the content of a path, in place of reading from the disk:

```csharp
var set = new AssetSet(async (path, cancellation) => await http.GetByteArrayAsync(path, cancellation));
```

It should stop when the token is cancelled. Any error that it throws becomes an `AssetException` with the path.

### Assets that a game loads by itself

`Add` needs the whole content of a file before it decodes it. `AddAsync` receives one function that does everything, from
the name to the value, so that a game can read its own formats, from its own packs, with its own compression and
buffers. A set can mix both. This complete `Program.cs` makes a small pack, and loads one asset from it, a file, and an
asset made in code:

```csharp
using System;
using System.Buffers;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Hecate.Assets;

// A tool of the game does this before. Each asset is compressed on its own, and has its place in an index.
var stream = new MemoryStream();
var index = new Dictionary<string, (long Start, int Count)>();
foreach (var (name, count) in new[] { ("hill", 30_000), ("tower", 300) }) {
  index[name] = (stream.Length, count);
  using var compressor = new BrotliStream(stream, CompressionLevel.Fastest, leaveOpen: true);
  compressor.Write(MemoryMarshal.AsBytes<MeshVertex>(new MeshVertex[count]));
}

using var cancellation = new CancellationTokenSource();
var set = new AssetSet();
var font = set.Add("src/prototype/Fonts/VarelaRound-Regular.ttf",
  (content, name) => FontLoader.Read(content, name, 22));
var tower = set.AddAsync("tower", LoadVerticesAsync);
var noise = set.AddAsync("noise", CreateNoiseAsync, memory => memory.Dispose()); // Of the set, until all is loaded.

var loading = set.LoadAsync(cancellation.Token);
while (!loading.IsCompleted) { Thread.Sleep(1); } // A game draws a frame here, with set.Progress.

loading.GetAwaiter().GetResult();
Console.WriteLine(font.Value.Glyphs.ContainsKey('ç')); // True
Console.WriteLine(tower.Value.Length);                 // 300
Console.WriteLine(noise.Value.Memory.Length);          // 256
noise.Value.Dispose(); // Now it belongs to the game.

// Goes from the pack to the final array, without the other assets and without an array for the whole content.
ValueTask<MeshVertex[]> LoadVerticesAsync(string name, CancellationToken stop) {
  var (start, count) = index[name];
  stream.Position = start;
  using var source = new BrotliStream(stream, CompressionMode.Decompress, leaveOpen: true);
  var vertices = new MeshVertex[count];
  source.ReadExactly(MemoryMarshal.AsBytes(vertices.AsSpan()));
  return ValueTask.FromResult(vertices);
}

async ValueTask<IMemoryOwner<float>> CreateNoiseAsync(string name, CancellationToken stop) {
  var memory = MemoryPool<float>.Shared.Rent(256);
  try {
    for (var value = 0; value < 256; value++) {
      if (value % 64 == 0) { await Task.Yield(); } // Lets a frame run, when there is a single thread.

      stop.ThrowIfCancellationRequested();
      memory.Memory.Span[value] = Random.Shared.NextSingle();
    }

    return memory;
  }
  catch {
    memory.Dispose(); // The set never knew it.
    throw;
  }
}
```

#### Who owns a value

The set cannot know whether a value belongs to it, to a cache, or to another set, so it never guesses. Whoever adds the
asset says it, with a function that releases the value:

| When                                               | Who releases it                                           |
| -------------------------------------------------- | --------------------------------------------------------- |
| Before the function returns it                     | The function, when it fails or is cancelled in the middle |
| After that, when the set has a function to release | The set, once, if it fails or is cancelled                |
| After that, when it has none                       | Whoever already owned it. The set only forgets it         |
| After the whole set is loaded                      | The game, even if it never reads the `Value`              |

```csharp
var mesh = set.AddAsync("tower", pack.LoadMeshAsync);                         // Managed memory: nothing to release.
var clip = set.AddAsync("clip", OpenClipAsync, clip => clip.Dispose());       // Of the set, until all is loaded.
var level = set.AddAsync("level", OpenLevelAsync, level => level.DisposeAsync());
var shared = set.AddAsync("shared", (name, _) => cache.GetAsync(name));       // Of the cache.
```

- **Releasing** goes from the last value to the first, one at a time, and the task only ends after it. It does not
  receive the token, because it also happens after a cancellation.
- **One that fails** does not stop the others, and does not take the place of the error that ended the set. It is in
  `ReleaseErrors` when the task ends.

#### Where the function runs

- **With several threads**, the function starts outside the thread of the window, and so does what releases a value. What
  comes after an `await` inside the function runs where that `await` decides.
- **With a single thread**, everything runs in it. The set lets other work run between two assets, and inside an asset
  only the function can do it, with `await Task.Yield()`.

#### Content written as it is in memory

Reading straight into a `MeshVertex[]` is fast, but its size and the order of its fields can change between versions of
Hecate. A format that does this needs a version of its own, and has to refuse or prepare again what another one wrote.

### A pipeline of a game

PNG, GLB, and TTF are good to work with, and the loaders are enough to start. Later, a game can prepare its files before,
with its own tool and its own format. Hecate has no format for this and does not ask for one. It has what each step needs:

| Step                                       | Use                                                                                                         |
| ------------------------------------------ | ----------------------------------------------------------------------------------------------------------- |
| A tool reads the files of the artists      | `ModelLoader`, `ImageLoader`, and the others, which need no window                                          |
| It prepares the meshes                     | `MeshVertex`, `MeshData`, and [its warning](#content-written-as-it-is-in-memory)                            |
| It prepares the textures                   | [`TextureData`](Graphics.md#textures-prepared-before), in the formats that suit each one                    |
| The game loads many at once, with progress | [`AddAsync`](#assets-that-a-game-loads-by-itself), with a function that reads the format                    |
| It sends them without stopping the frames  | [`BeginUpload`](Graphics.md#sending-in-parts) and [`BeginImageUpload`](Graphics.md#sending-images-in-parts) |
| The interface takes its fonts and images   | [`Atlas` with functions](UI.md#fonts-and-images-from-anywhere)                                              |

What to decide in a format, and what goes wrong without it:

- **A version**, and a vertex with known values. An old file is then refused, and not shown with broken shapes.
- **Names in the format** for its kinds of data. The numbers of an `enum` of Hecate can change.
- **An index**, with each asset compressed by itself. Otherwise, one texture needs the whole file.
- **Limits.** Check every size, place, and reference before taking memory for it. A damaged file can ask for all of it.
- **Both formats of a texture**, or a rule for the card that does not read one of them. Choose before reading.
- **What happens when the player leaves in the middle:** cancel the set, dispose the uploads, and remove what is already in
  the GPU, first the meshes and then their images.

The [assets showcase](prototypes/assets/Home.md) does all of this with two scenes, in code that is there to be read and
copied, and not to be used as a library.

### With a single thread

Files are decoded one at a time, outside the thread of the window. Where there is only one thread, such as in a browser,
the set lets other work run between two files, but each file is still decoded at once: a large one stops a frame.

## Models

- `ModelData` has the nodes, meshes, and animations of a file, in the order of the file, and the images of its
  materials. Nodes point to their parent and to their mesh by index, and a mesh points to its [image](#textures).
- `ModelNode.Local` is relative to the parent and `World` is relative to the model.
- All the primitives of a mesh become a single list of vertices, with the [color](#colors) of each material written in
  them.
- A mesh needs positions and normals.

### Colors

`MeshVertex.Color` is the base color of the material multiplied by the color of the vertex, `COLOR_0`, such as a shade
that was painted or baked. Each one goes from 0 to 1, so a model that needs more gets it from the
[tint](Graphics.md#frames) of its instances. A mesh can have colors only in some of its materials. Other sets, such as
`COLOR_1`, are ignored.

The W is not transparency: it is how much the surface shines by itself. Zero means that only light makes it visible. It
is the strength of the emission of the material, multiplied by the brightest channel of its color. The image of an
emission and the tone of its color are ignored.

The alpha of a material or of a vertex is ignored where there is no [mask](#textures).

### Textures

The image of the base color of a material goes to `ModelData.Images`. `MeshData.Image` is its place in that list, or null
when the mesh has only colors, and `MeshVertex.TextureCoordinate` says which part of it each vertex shows, from the top
left. The [renderer](Graphics.md#textures) multiplies it by the color of the material.

- **`ModelImage`** has the pixels and the filter. Its colors are not multiplied by the alpha, unlike the ones of an
  [`ImageData`](#images). When two materials use the same image, it is in the list once for each filter, and once more
  when only one of them has a mask.
- **The filter** is the one that enlarges the image: `Nearest`, or `Linear` when the file has none. The one that reduces
  it is ignored, because there are no smaller versions of the image.
- **A mask**, which leaves holes where the alpha is low, is the `MASK` of glTF. `MeshData.AlphaCutoff` is the least alpha
  of the image that appears. It already counts the alpha of the material, but not the one of the vertices, so they need an
  alpha of 1.
- Without a mask, the alpha of the image is ignored, as glTF asks, and every pixel of a `ModelImage` is opaque.

A mesh has one image, one filter, and one mask. When its materials do not agree, `ModelLoader` throws, and the message
says which mesh to divide into one object for each.

These also throw, but only in a material with an image:

| In the file                                             | In its place                                      |
| ------------------------------------------------------- | ------------------------------------------------- |
| An image blended with what is behind it (`BLEND`)       | A mask, or the opacity of the instance            |
| An image that is mirrored, or that stops at its edges   | Coordinates from 0 to 1, or an image that repeats |
| An image that is moved, turned, or scaled by a material | The change in the coordinates of the vertices     |
| A mesh without the coordinates that the material uses   | A UV map in the mesh                              |
| Vertices with an alpha below 1 in a mesh with a mask    | The alpha only in the image                       |

## Animations

- Each `AnimationTrack` moves one node, with keys for translation, rotation, or both. Scale is ignored.
- Keys are linear. Cubic curves are refused, and stepped ones are accepted only when their value never changes, which
  is how Blender exports a channel that stands still.

[Animation](Animation.md) plays them.

## Fonts

- `FontLoader.Load` draws the characters once, in white, at the given line size in pixels. Another size needs another
  load. `FontData.Size` has the size, which tells the [atlas](UI.md#fonts-and-images-from-anywhere) how much to stretch
  the characters. A game that makes its own `FontData` fills it too.
- It includes the Latin letters with their accents, digits, punctuation, dashes, curved quotes, the bullet, the
  ellipsis, and the euro sign, as long as the font has them.
- A font has a checksum of its own, which is checked first. One that was damaged or cut throws `AssetException`, and so
  does a font of symbols, without Unicode.
- The checksum does not protect from a file that was changed on purpose, which can end the program. Load only fonts that
  you trust.
- The image is 512 pixels wide, as tall as needed, and has a solid block at its corner, which lets
  [UI](UI.md) draw plain shapes with the same image.

## Images

`ImageLoader.Load` returns an `ImageData`, with the red, green, blue, and alpha of each pixel. The colors are already
multiplied by the alpha, so an image has no dark outline when it is stretched. Fonts use the same format.

`TextureData` is for an image that a tool of the game prepared before, with or without compression. Nothing here reads it
from a file, because its format belongs to the game. Its colors are multiplied in another way, so the pixels of an
`ImageData` do not fit in it: see [Graphics](Graphics.md#textures-prepared-before).

## Color tables

`ColorTableLoader.Load` returns a `ColorTableData`, which says the final color for each color of an image. The renderer
uses it to [change the colors of the scene](Graphics.md#color-tables). DaVinci Resolve, Photoshop, and other editors
write these `.cube` files.

- The table has three dimensions, with 2 to 65 steps on each side. Files with 17, 33, and 65 are the usual ones.
- It is for colors from 0 to 1. A `DOMAIN_MIN`, `DOMAIN_MAX`, or `LUT_3D_INPUT_RANGE` with other limits is refused.
- The file does not say for which kind of color it was made. Export it for sRGB, and not for a logarithmic or HDR one,
  which would give wrong colors without an error.
- The message of an error has the number of the line, such as `Line 12: a color is three numbers, with a point for the
  decimals.`

A game can also make a `ColorTableData` in code. Its `Values` are the red, the green, and the blue of each color, and the
red of the color that is looked for changes first, then the green, and then the blue.

## Sounds

`SoundLoader.Load` returns a `SoundData`, with samples from -1 to 1, in mono or stereo.

- A WAV file can have 16 or 24 bits, or 32 bits in floating point.
- It must have 48000 samples per second, the only rate that Hecate uses. The error says which one the file has.

Many sounds come with 44100. This converts one, with [FFmpeg](https://ffmpeg.org):

```bash
ffmpeg -i original.wav -ar 48000 -c:a pcm_s16le converted.wav
```

## Music

`MusicLoader.Load` returns a `MusicData`, which stays compressed in memory: three minutes would take 69 MB as samples,
and take about 3 MB like this. `Open` returns a `MusicReader`, which decodes a block at a time, always in stereo. The
[mixer](Audio.md#music) opens and disposes of its readers by itself.

- An OGG file must have Vorbis inside, in mono or stereo, with 48000 samples per second.
- The loader checks the whole file, and refuses one that is damaged or not complete.

This converts any music:

```bash
ffmpeg -i original.mp3 -vn -ar 48000 -c:a libvorbis -q:a 5 converted.ogg
```

## Errors

Every failure, from a missing file to an unsupported curve, throws `AssetException` with the path in the message and
the original error inside it. In an [asset that a game loads by itself](#assets-that-a-game-loads-by-itself), the message
has its name.

## Models from Blender

Export as glTF Binary with +Y up and modifiers applied. Name the objects, because games find them by name, and keep
the scale of animated nodes equal to 1: a [skeleton](Animation.md#skeleton) refuses anything else. The scene showcase
builds its file [with a script](prototypes/scene/Home.md#the-models).

For a [texture](#textures), connect an Image Texture to the Base Color of the Principled BSDF:

- **Filter:** the interpolation `Closest` becomes `Nearest`, and `Linear` stays `Linear`.
- **Mask:** connect the Alpha of the image to the one of the shader through two Math nodes, `1 - (alpha < cutoff)`, which
  are a Less Than and a Subtract. The Alpha connected directly is a blend, which is refused.

The images showcase does both [with a script](prototypes/images/Home.md#the-models).

For the [colors](#colors) of the vertices, choose the active color attribute in the options of the exporter, because it
leaves out the ones that no material uses. The watermill showcase does it
[with a script](prototypes/watermill/Home.md#the-models).
