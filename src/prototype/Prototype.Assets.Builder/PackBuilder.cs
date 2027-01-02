// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Runtime.InteropServices;
using Hecate.Assets;
using Prototype.Assets.Format;

namespace Prototype.Assets.Builder;

/// <summary>Prepares the files of the showcase, and writes them in a pack. It needs no window and no graphics card.</summary>
public sealed class PackBuilder {
  /// <summary>Least pixels of a texture that also gets a version in BC7, which takes a lot from small pixel art.</summary>
  private const int LEAST_PIXELS = 256 * 256;

  private readonly PackWriter _writer = new();

  /// <summary>Prepares everything that the showcase uses.</summary>
  /// <param name="sources">The <c>src</c> directory of the repository.</param>
  /// <param name="output">File to write.</param>
  /// <exception cref="AssetException">A file is missing, or has something that the pack cannot have.</exception>
  public static void Build(string sources, string output) {
    var builder = new PackBuilder();
    foreach (var (scene, file) in OriginalFiles.Scenes) builder.AddModel(scene, Path.Combine(sources, file));

    builder.AddFont(OriginalFiles.FONT_NAME, Path.Combine(sources, OriginalFiles.FONT));
    builder.AddPicture(OriginalFiles.LOADING_NAME, Path.Combine(sources, OriginalFiles.LOADING));
    var symbols = Path.Combine(sources, OriginalFiles.SYMBOLS);
    // The order of a directory is not the same on every system.
    foreach (var file in Directory.GetFiles(Path.Combine(symbols, "Symbols"), "*.png").Order(StringComparer.Ordinal))
      builder.AddPicture(OriginalFiles.GetSymbolName($"Symbols/{Path.GetFileName(file)}"), file);

    builder.Save(output);
  }

  /// <summary>Adds a model that does not move, with its textures.</summary>
  /// <param name="scene">Name of the scene, which starts the name of each of its assets.</param>
  /// <param name="path">File of the model.</param>
  /// <exception cref="AssetException">The model cannot be read, or has animations.</exception>
  public void AddModel(string scene, string path)
    => AddModel(scene, ModelLoader.Load(path));

  /// <inheritdoc cref="AddModel(string, string)" />
  /// <param name="scene">Name of the scene.</param>
  /// <param name="model">The model.</param>
  public void AddModel(string scene, ModelData model) {
    ArgumentNullException.ThrowIfNull(model);
    if (model.Animations.Count > 0) {
      throw new AssetException($"The model of '{scene}' has animations, which the pack of this showcase cannot have.");
    }

    try {
      // An image has no name, so it takes the one of the first mesh that shows it.
      var textures = model.Images.Select((image, index) => new PackTexture(
        $"{scene}/{model.Meshes.First(mesh => mesh.Image == index).Name.ToLowerInvariant()}", image.Filter)).ToArray();
      var description = new PackScene(textures,
        [.. model.Meshes.Select(mesh => new PackMesh(mesh.Name, mesh.Image, mesh.AlphaCutoff))], model.Nodes);
      var content = description.Write();
      _ = PackScene.Read(content); // Refuses here what the program would refuse later.
      _writer.Add(scene, PackKind.Scene, 0, 0, content);
      for (var index = 0; index < model.Meshes.Count; index++) {
        var (vertices, indices) = (model.Meshes[index].Vertices, model.Meshes[index].Indices);
        _writer.Add(PackScene.GetMeshName(scene, index), PackKind.Mesh, vertices.Length, indices.Length,
          [.. MemoryMarshal.AsBytes(vertices), .. MemoryMarshal.AsBytes(indices)]);
      }

      for (var index = 0; index < textures.Length; index++) AddTexture(textures[index].Name, model.Images[index]);
    }
    catch (InvalidDataException error) {
      throw new AssetException($"Cannot prepare the model of '{scene}': {error.Message}", error);
    }
  }

  /// <summary>Adds the file of a font as it is.</summary>
  /// <exception cref="AssetException">The file cannot be read.</exception>
  public void AddFont(string name, string path)
    => Add(name, PackKind.Font, 0, 0, Read(path));

  /// <summary>Adds an image of the interface.</summary>
  /// <exception cref="AssetException">The file cannot be read.</exception>
  public void AddPicture(string name, string path) {
    var image = ImageLoader.Load(path);
    Add(name, PackKind.Picture, image.Width, image.Height, image.Pixels);
  }

  /// <summary>Writes the file. Another one in its place stays as it was until the new one is complete.</summary>
  /// <exception cref="AssetException">There are too many assets.</exception>
  public void Save(string output) {
    try { _writer.Save(output); }
    catch (InvalidDataException error) { throw new AssetException($"Cannot write the pack: {error.Message}", error); }
  }

  /// <summary>Every texture has a version that any graphics card reads, and a large one has a smaller version too.</summary>
  private void AddTexture(string name, ModelImage image) {
    var (width, height) = (image.Width, image.Height);
    var pixels = PreparedColors.Prepare(image.Pixels);
    _writer.Add(name, PackKind.TextureRgba8, width, height, pixels);
    if (width * height >= LEAST_PIXELS &&
        width % 4 == 0 &&
        height % 4 == 0) {
      _writer.Add(name, PackKind.TextureBc7, width, height, BlockCompressor.Compress(pixels, width, height));
    }
  }

  private void Add(string name, PackKind kind, int first, int second, byte[] content) {
    try { _writer.Add(name, kind, first, second, content); }
    catch (InvalidDataException error) { throw new AssetException($"Cannot add '{name}': {error.Message}", error); }
  }

  private static byte[] Read(string path) {
    try { return File.ReadAllBytes(path); }
    catch (Exception error) when (error is IOException or UnauthorizedAccessException) {
      throw new AssetException($"Cannot read '{path}': {error.Message}", error);
    }
  }
}
