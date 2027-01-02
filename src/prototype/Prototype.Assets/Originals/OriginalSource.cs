// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Assets;
using Prototype.Assets.Format;
using Prototype.Assets.Interface;
using Prototype.Assets.Scenes;

namespace Prototype.Assets.Originals;

/// <summary>Takes the assets from the files that the pack is made of, with the loaders of the framework.</summary>
/// <param name="directory">The <c>src</c> directory of the repository.</param>
internal sealed class OriginalSource(string directory) : IAssetSource {
  public Func<SceneContent> AddScene(AssetSet set, string scene,
    Func<IReadOnlyList<TextureFormat>, TextureFormat> choose) {
    var (_, file) = OriginalFiles.Scenes.First(known => string.Equals(known.Scene, scene, StringComparison.Ordinal));
    var path = Path.Combine(directory, file);
    var model = set.Add(path, ModelLoader.Read);
    return () =>
    {
      var (nodes, meshes, _) = model.Value;
      return new SceneContent(scene, meshes, nodes, [
        .. model.Value.Images.Select((image, index) => new SceneTexture(
          $"{scene}/{meshes.First(mesh => mesh.Image == index).Name.ToLowerInvariant()}", image.Filter, null, image, [],
          0))
      ], new FileInfo(path).Length);
    };
  }

  public Func<InterfaceFiles> AddInterface(AssetSet set, IEnumerable<string> pictures) {
    var font = set.Add(Path.Combine(directory, OriginalFiles.FONT), (content, _) => content);
    var images = pictures.Distinct(StringComparer.Ordinal).ToDictionary(path => path,
      path => set.Add(Path.Combine(directory, OriginalFiles.SYMBOLS, path), ImageLoader.Read), StringComparer.Ordinal);
    return () => new InterfaceFiles(font.Value,
      images.ToDictionary(image => image.Key, image => image.Value.Value, StringComparer.Ordinal));
  }

  public ValueTask<ImageData> LoadPictureAsync(CancellationToken cancellation)
    => ValueTask.FromResult(ImageLoader.Load(Path.Combine(directory, OriginalFiles.LOADING)));
}
