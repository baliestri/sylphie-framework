// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Assets;
using Prototype.Assets.Interface;
using Prototype.Assets.Scenes;

namespace Prototype.Assets;

/// <summary>Where the assets come from. The methods that add only tell a set what to load.</summary>
internal interface IAssetSource {
  /// <summary>Adds a scene, and returns what puts it together after the set is loaded.</summary>
  /// <param name="set">Set that loads it.</param>
  /// <param name="scene">Name of the scene.</param>
  /// <param name="choose">Chooses a format among the ones that a texture has. Original files have only pixels.</param>
  Func<SceneContent> AddScene(AssetSet set, string scene, Func<IReadOnlyList<TextureFormat>, TextureFormat> choose);

  /// <summary>Adds what the interface needs, and returns what puts it together after the set is loaded.</summary>
  /// <param name="set">Set that loads it.</param>
  /// <param name="pictures">Paths of the images that the interface asks for.</param>
  Func<InterfaceFiles> AddInterface(AssetSet set, IEnumerable<string> pictures);

  /// <summary>Loads the picture of the loading screen, which is there before any set.</summary>
  /// <exception cref="AssetException">It is missing or damaged.</exception>
  ValueTask<ImageData> LoadPictureAsync(CancellationToken cancellation);
}
