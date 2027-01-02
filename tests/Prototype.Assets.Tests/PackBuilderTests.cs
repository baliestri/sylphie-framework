// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.IO.Compression;
using System.Xml.Linq;
using Hecate.Assets;
using Hecate.UI;
using Prototype.Assets.Builder;
using Prototype.Assets.Format;
using Prototype.Assets.Interface;
using Prototype.Assets.Originals;
using Prototype.Assets.Packs;
using Prototype.Assets.Scenes;

namespace Prototype.Assets.Tests;

public sealed class PackBuilderTests {
  private static CancellationToken Stop => TestContext.Current.CancellationToken;

  [Fact]
  public async Task KeepsEverythingOfAModel() {
    var model = Packs.CreateModel();
    var scene = await LoadAsync(Packs.Build(builder => builder.AddModel("scene", model)), TextureFormat.Rgba8Srgb);
    AssertSame(model, scene);
    // The names come from the first mesh that shows each one.
    Assert.Equal(["scene/ground", "scene/leaves"], scene.Textures.Select(texture => texture.Name),
      StringComparer.Ordinal);
  }

  /// <summary>With the files of the showcase, as the loader of the framework reads them.</summary>
  [Theory]
  [InlineData("mill")]
  [InlineData("village")]
  public async Task TheScenesAreTheOnesOfTheirModels(string name) {
    var file = Path.Combine(Packs.Sources,
      OriginalFiles.Scenes.Single(scene => string.Equals(scene.Scene, name, StringComparison.Ordinal)).File);
    var scene = await LoadAsync(Packs.Build(builder => builder.AddModel(name, file)), TextureFormat.Rgba8Srgb);
    AssertSame(ModelLoader.Load(file), scene);
  }

  [Fact]
  public void RefusesAModelThatMoves() {
    var model = Packs.CreateModel() with { Animations = [new AnimationData("Walk", 1, [])] };
    var error = Assert.Throws<AssetException>(() => new PackBuilder().AddModel("scene", model));
    Assert.Contains("'scene' has animations", error.Message, StringComparison.Ordinal);
  }

  [Fact]
  public void RefusesTwoScenesWithTheSameName() {
    var builder = new PackBuilder();
    builder.AddModel("scene", Packs.CreateModel());
    var error = Assert.Throws<AssetException>(() => builder.AddModel("scene", Packs.CreateModel()));
    Assert.Contains("'scene' is there twice", error.Message, StringComparison.Ordinal);
  }

  [Fact]
  public async Task OnlyALargeTextureHasBlocks() {
    var reader = await Packs.OpenAsync(Packs.Build(builder => builder.AddModel("scene", Packs.CreateModel())));
    Assert.True(reader.Has("scene/ground", PackKind.TextureBc7));
    Assert.True(reader.Has("scene/leaves", PackKind.TextureRgba8));
    Assert.False(reader.Has("scene/leaves", PackKind.TextureBc7));
  }

  [Fact]
  public void TheSameFilesMakeTheSamePack()
    => Assert.Equal(Packs.Build(builder => builder.AddModel("scene", Packs.CreateModel())),
      Packs.Build(builder => builder.AddModel("scene", Packs.CreateModel())));

  /// <summary>Not even inside of what is compressed. The font stays as TTF, to be drawn in any size.</summary>
  [Fact]
  public async Task ThePackOfTheShowcaseHasNoOriginalFormat() {
    var directory = Directory.CreateTempSubdirectory("hecate-pack-").FullName;
    try {
      var path = Path.Combine(directory, "test.hpak");
      PackBuilder.Build(Packs.Sources, path);
      var content = await File.ReadAllBytesAsync(path, Stop);
      var reader = await Packs.OpenAsync(content);
      foreach (var entry in reader.Entries) {
        var stored = content.AsSpan(checked((int)entry.Offset), entry.StoredSize).ToArray();
        var asset = new byte[entry.Size];
        if (entry.IsCompressed) { Assert.True(BrotliDecoder.TryDecompress(stored, asset, out var _)); }
        else { asset = stored; }

        Assert.Equal(-1, asset.AsSpan().IndexOf("PNG\r\n"u8));
        Assert.Equal(-1, asset.AsSpan().IndexOf("glTF"u8));
      }

      Assert.Equal([OriginalFiles.FONT_NAME], reader.Entries.Where(entry => entry.Kind == PackKind.Font)
        .Select(entry => entry.Name), StringComparer.Ordinal);
    }
    finally { Directory.Delete(directory, true); }
  }

  [Fact]
  public void AFailureLeavesThePackThatWasThere() {
    var directory = Directory.CreateTempSubdirectory("hecate-pack-").FullName;
    try {
      var path = Path.Combine(directory, "test.hpak");
      File.WriteAllText(path, "the previous one");
      Assert.Throws<AssetException>(() => PackBuilder.Build(Path.Combine(directory, "missing"), path));
      Assert.Equal("the previous one", File.ReadAllText(path));
      Assert.Equal([path], Directory.GetFiles(directory));
    }
    finally { Directory.Delete(directory, true); }
  }

  [Fact]
  public void SavingReplacesThePackAndLeavesNothingElse() {
    var directory = Directory.CreateTempSubdirectory("hecate-pack-").FullName;
    try {
      var path = Path.Combine(directory, "test.hpak");
      File.WriteAllText(path, "the previous one");
      var builder = new PackBuilder();
      builder.AddModel("scene", Packs.CreateModel());
      Parallel.For(0, 4, _ => builder.Save(path)); // As two builds at the same time.
      Assert.Equal(Packs.Build(other => other.AddModel("scene", Packs.CreateModel())), File.ReadAllBytes(path));
      Assert.Equal([path], Directory.GetFiles(directory));
    }
    finally { Directory.Delete(directory, true); }
  }

  /// <summary>The build makes the pack again when one of its files changes, so it must know all of them.</summary>
  [Fact]
  public void TheBuildKnowsEveryOriginalFile() {
    var project = Path.Combine(Packs.Sources, "prototype", "Prototype.Assets");
    var known = XDocument.Load(Path.Combine(project, "Pack.targets")).Descendants("PackOriginal").Select(element
      => Path.GetRelativePath(Packs.Sources, Path.Combine(project, element.Attribute("Include")!.Value))
        .Replace('\\', '/'));
    Assert.Equal(
      OriginalFiles.Scenes.Select(scene => scene.File)
        .Concat([OriginalFiles.FONT, OriginalFiles.LOADING, $"{OriginalFiles.SYMBOLS}/Symbols/*.png"])
        .Order(StringComparer.Ordinal), known.Order(StringComparer.Ordinal));
  }

  [Fact]
  public async Task TheInterfaceIsTheSameFromBothSources() {
    string[] pictures = [PromptSymbols.Default.Images[0].Path];
    var pack = Packs.Build(builder =>
    {
      builder.AddFont(OriginalFiles.FONT_NAME, Path.Combine(Packs.Sources, OriginalFiles.FONT));
      builder.AddPicture(OriginalFiles.LOADING_NAME, Path.Combine(Packs.Sources, OriginalFiles.LOADING));
      builder.AddPicture(OriginalFiles.GetSymbolName(pictures[0]),
        Path.Combine(Packs.Sources, "Hecate.UI", pictures[0]));
    });
    IAssetSource[] sources = [new PackSource(await Packs.OpenAsync(pack)), new OriginalSource(Packs.Sources)];
    var files = new List<InterfaceFiles>();
    var loading = new List<ImageData>();
    foreach (var source in sources) {
      var set = new AssetSet();
      var get = source.AddInterface(set, pictures);
      await set.LoadAsync(Stop);
      files.Add(get());
      loading.Add(await source.LoadPictureAsync(Stop));
    }

    Assert.Equal(files[1].Font, files[0].Font);
    Assert.Equal(files[1].Pictures[pictures[0]].Pixels, files[0].Pictures[pictures[0]].Pixels);
    Assert.Equal(loading[1].Pixels, loading[0].Pixels);
  }

  private static async Task<SceneContent> LoadAsync(byte[] pack, TextureFormat format) {
    var set = new AssetSet();
    var name = (await Packs.OpenAsync(pack).ConfigureAwait(true)).Entries.Single(entry => entry.Kind == PackKind.Scene)
      .Name;
    var get = new PackSource(await Packs.OpenAsync(pack).ConfigureAwait(true)).AddScene(set, name,
      available => available.Contains(format) ? format : TextureFormat.Rgba8Srgb);
    await set.LoadAsync(Stop).ConfigureAwait(true);
    return get();
  }

  private static void AssertSame(ModelData model, SceneContent scene) {
    Assert.Equal(model.Nodes, scene.Nodes);
    Assert.Equal(model.Meshes.Select(mesh => (mesh.Name, mesh.Image, mesh.AlphaCutoff)),
      scene.Meshes.Select(mesh => (mesh.Name, mesh.Image, mesh.AlphaCutoff)));
    foreach (var (expected, actual) in model.Meshes.Zip(scene.Meshes)) {
      Assert.True(expected.Vertices.AsSpan().SequenceEqual(actual.Vertices), expected.Name);
      Assert.True(expected.Indices.AsSpan().SequenceEqual(actual.Indices), expected.Name);
    }

    Assert.Equal(model.Images.Select(image => (image.Width, image.Height, image.Filter)),
      scene.Textures.Select(texture => (texture.Prepared!.Width, texture.Prepared.Height, texture.Filter)));
    foreach (var (image, texture) in model.Images.Zip(scene.Textures))
      Assert.Equal(PreparedColors.Prepare(image.Pixels), texture.Prepared!.Content);
  }
}
