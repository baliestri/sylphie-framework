// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Assets;
using Prototype.Assets.Format;
using Prototype.Assets.Interface;
using Prototype.Assets.Scenes;

namespace Prototype.Assets.Packs;

/// <summary>Takes the assets from a pack, each one with a function of the reader.</summary>
/// <param name="reader">Reader of the pack.</param>
internal sealed class PackSource(PackReader reader) : IAssetSource {
  private readonly static TextureFormat[] _formats = [TextureFormat.Rgba8Srgb, TextureFormat.Bc7Srgb];

  public Func<SceneContent> AddScene(AssetSet set, string scene,
    Func<IReadOnlyList<TextureFormat>, TextureFormat> choose) {
    var description = set.AddAsync(scene, reader.LoadSceneAsync);
    // The index already says which parts there are, so the set has all of them from the start.
    var start = $"{scene}/";
    var parts = reader.Entries.Where(entry => entry.Name.StartsWith(start, StringComparison.Ordinal)).ToArray();
    var meshes = parts.Where(entry => entry.Kind == PackKind.Mesh)
      .ToDictionary(entry => entry.Name, entry => set.AddAsync(entry.Name, reader.LoadMeshAsync),
        StringComparer.Ordinal);
    var textures = parts.Where(entry => entry.Kind is PackKind.TextureRgba8 or PackKind.TextureBc7)
      .Select(entry => entry.Name).Distinct(StringComparer.Ordinal).ToDictionary(name => name, name =>
      {
        TextureFormat[] available = [.. _formats.Where(format => reader.Has(name, PackReader.GetKind(format)))];
        var format = choose(available);
        return (Available: available,
          Asset: set.AddAsync(name, (_, stop) => reader.LoadTextureAsync(name, format, stop)));
      }, StringComparer.Ordinal);
    var readBytes = reader.Find(scene, PackKind.Scene).StoredSize +
                    parts.Where(entry => entry.Kind == PackKind.Mesh).Sum(entry => (long)entry.StoredSize);
    return () =>
    {
      var (used, shapes, nodes) = description.Value;
      var ready = used.Select(texture =>
      {
        var (available, asset) = Find(textures, texture.Name);
        var stored = reader.Find(texture.Name, PackReader.GetKind(asset.Value.Format)).StoredSize;
        return new SceneTexture(texture.Name, texture.Filter, asset.Value, null, available, stored);
      }).ToArray();
      return new SceneContent(scene, [
        .. shapes.Select((shape, index) => Find(meshes, PackScene.GetMeshName(scene, index)).Value with {
          Name = shape.Name, Image = shape.Image, AlphaCutoff = shape.AlphaCutoff
        })
      ], nodes, ready, readBytes + ready.Sum(texture => (long)texture.StoredSize));
    };
  }

  public Func<InterfaceFiles> AddInterface(AssetSet set, IEnumerable<string> pictures) {
    var font = set.AddAsync(OriginalFiles.FONT_NAME, reader.LoadFontAsync);
    var images = pictures.Distinct(StringComparer.Ordinal).ToDictionary(path => path,
      path => set.AddAsync(OriginalFiles.GetSymbolName(path), reader.LoadPictureAsync), StringComparer.Ordinal);
    return () => new InterfaceFiles(font.Value,
      images.ToDictionary(image => image.Key, image => image.Value.Value, StringComparer.Ordinal));
  }

  public ValueTask<ImageData> LoadPictureAsync(CancellationToken cancellation)
    => reader.LoadPictureAsync(OriginalFiles.LOADING_NAME, cancellation);

  /// <summary>Finds a part that the scene asks for, which a pack can forget.</summary>
  private static T Find<T>(Dictionary<string, T> parts, string name)
    => parts.TryGetValue(name, out var part) ? part : throw new AssetException($"The pack has no '{name}'.");
}
