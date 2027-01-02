// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Hecate.Assets;
using Prototype.Assets.Format;

namespace Prototype.Assets.Tests;

public sealed class PackSceneTests {
  private readonly static ModelNode _node = new("Node", null, Matrix4x4.Identity, Matrix4x4.Identity, null);

  private readonly static PackScene _scene = new([new PackTexture("a", ImageFilter.Nearest)],
    [new PackMesh("Mesh", 0, 0.5f)], [_node with { Mesh = 0 }]);

  [Theory]
  [InlineData(1)]
  [InlineData(-2)]
  public void RefusesATextureThatDoesNotExist(int image)
    => Refuse(_scene with { Meshes = [new PackMesh("Mesh", image, null)] }, $"refers to the number {image} of 1");

  [Fact]
  public void RefusesAMeshThatDoesNotExist()
    => Refuse(_scene with { Nodes = [_node with { Mesh = 1 }] }, "refers to the number 1 of 1");

  [Fact]
  public void RefusesAParentThatDoesNotExist()
    => Refuse(_scene with { Nodes = [_node with { Parent = 1 }] }, "refers to the number 1 of 1");

  [Fact]
  public void RefusesNodesThatAreAboveThemselves() {
    Refuse(_scene with { Nodes = [_node with { Parent = 0 }] }, "is above itself");
    Refuse(
      _scene with { Nodes = [_node, _node with { Parent = 2 }, _node with { Parent = 3 }, _node with { Parent = 1 }] },
      "is above itself");
  }

  [Fact]
  public void AcceptsAParentThatComesLater() {
    var nodes = new[] { _node with { Parent = 2 }, _node with { Parent = 2 }, _node };
    Assert.Equal(nodes, PackScene.Read((_scene with { Nodes = nodes }).Write()).Nodes);
  }

  [Fact]
  public void RefusesASceneThatEndsAnywhereBeforeItsEnd() {
    var content = _scene.Write();
    for (var length = 0; length < content.Length; length++)
      Assert.Throws<InvalidDataException>(() => PackScene.Read(content[..length]));

    Assert.Throws<InvalidDataException>(() => PackScene.Read([.. content, 0]));
  }

  [Fact]
  public void RefusesAnUnknownFilter() {
    var content = _scene.Write();
    content[6] = 9; // After the count, and the name with its length.
    var error = Assert.Throws<InvalidDataException>(() => PackScene.Read(content));
    Assert.Equal("There is no filter 9.", error.Message);
  }

  private static void Refuse(PackScene scene, string reason) {
    var error = Assert.Throws<InvalidDataException>(() => PackScene.Read(scene.Write()));
    Assert.Contains(reason, error.Message, StringComparison.Ordinal);
  }
}
