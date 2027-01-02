// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Assets;
using Prototype.Assets.Format;
using Prototype.Assets.Interface;
using Prototype.Assets.Scenes;

namespace Prototype.Assets.Tests;

public sealed class SceneDetailsTests {
  [Fact]
  public void HasTheScenesOfThePackAndAKeyForEachOne() {
    Assert.Equal(OriginalFiles.Scenes.Select(scene => scene.Scene), SceneDetails.All.Select(scene => scene.Name),
      StringComparer.Ordinal);
    Assert.Equal(SceneDetails.All.Length, ShowcaseActions.Scenes.Length);
  }

  /// <summary>A model that gets another name would only disappear from the screen.</summary>
  [Theory]
  [InlineData("mill")]
  [InlineData("village")]
  public void EveryMeshOfTheModelHasAPlace(string name) {
    var file = OriginalFiles.Scenes.Single(scene => string.Equals(scene.Scene, name, StringComparison.Ordinal)).File;
    var model = ModelLoader.Load(Path.Combine(Packs.Sources, file));
    var details = SceneDetails.Get(name);
    Assert.Equal(
      model.Nodes.Where(node => node.Mesh is not null).Select(node => node.Mesh.GetValueOrDefault()).ToHashSet(),
      details.Place(model.Nodes).Select(part => part.Mesh).ToHashSet());
    Assert.Equal(details.Look.Height, details.Look.CreateCamera().Height);
  }
}
