// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Assets;
using Prototype.Assets.Interface;
using Prototype.Assets.Scenes;

namespace Prototype.Assets.Tests;

/// <summary>Has a scene for any name, which is only read when the test allows it.</summary>
internal sealed class FakeSource : IAssetSource {
  /// <summary>Ends the reading of each scene, in the order in which they were asked for.</summary>
  public List<TaskCompletionSource> Gates { get; } = [];

  /// <summary>Tokens that each reading received.</summary>
  public List<CancellationToken> Tokens { get; } = [];

  public Func<SceneContent> AddScene(AssetSet set, string scene,
    Func<IReadOnlyList<TextureFormat>, TextureFormat> choose) {
    var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
    Gates.Add(gate);
    Tokens.Add(CancellationToken.None);
    var place = Tokens.Count - 1;
    set.AddAsync(scene, async (_, stop) =>
    {
      Tokens[place] = stop;
      await gate.Task.WaitAsync(stop).ConfigureAwait(false);
      return scene;
    });
    return () => new SceneContent(scene, [Packs.CreateMesh("A", 3), Packs.CreateMesh("B", 3)], [], [
      CreateTexture("a", ImageFilter.Nearest), CreateTexture("b", ImageFilter.Linear),
      CreateTexture("c", ImageFilter.Nearest)
    ], 7);
  }

  public Func<InterfaceFiles> AddInterface(AssetSet set, IEnumerable<string> pictures)
    => throw new NotSupportedException();

  public ValueTask<ImageData> LoadPictureAsync(CancellationToken cancellation)
    => throw new NotSupportedException();

  private static SceneTexture CreateTexture(string name, ImageFilter filter)
    => new(name, filter, new TextureData(1, 1, TextureFormat.Rgba8Srgb, new byte[4]), null, [TextureFormat.Rgba8Srgb],
      4);
}
