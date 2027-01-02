// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Collections.Immutable;
using System.Numerics;
using Hecate.Assets;
using Hecate.Graphics;

namespace Prototype.Assets.Scenes;

/// <summary>What the showcase knows about a scene, and the pack does not.</summary>
/// <param name="Name">Name in the pack.</param>
/// <param name="Title">Name on the screen.</param>
/// <param name="Look">Camera and light.</param>
/// <param name="Place">Returns what to draw from the nodes of the model.</param>
internal sealed record SceneDetails(
  string Name,
  string Title,
  SceneLook Look,
  Func<IReadOnlyList<ModelNode>, IEnumerable<PlacedMesh>> Place
) {
  /// <summary>Half of the width of the village, where the fence is.</summary>
  private const float VILLAGE_LIMIT = 12;

  private const float FENCE_PART = 2;

  /// <summary>A file has no color above 1, so the script of this model writes half of each one.</summary>
  private const float MILL_TONE = 2;

  /// <summary>By day, what shines at night is not much brighter than the rest.</summary>
  private const float LAMP_TONE = 0.42f;

  /// <summary>Every model of the village is at the center of its file, so this has the places of each one.</summary>
  private readonly static ILookup<string, (float X, float Z, float Angle)> _village = CreateVillage()
    .ToLookup(part => part.Name, part => (part.X, part.Z, part.Angle), StringComparer.Ordinal);

  /// <summary>Every scene, in the order of the buttons.</summary>
  public static ImmutableArray<SceneDetails> All { get; } = [
    new("mill", "Watermill", new SceneLook {
      Target = new Vector3(0.6f, 1.9f, 0), Height = 14, Angles = new Vector2(0, 19),
      SunDirection = Vector3.Normalize(new Vector3(-0.557f, 0.766f, 0.321f)), SunColor = new Vector3(3.4f, 2.8f, 1.9f),
      AmbientSky = new Vector3(0.1f, 0.105f, 0.12f), AmbientGround = new Vector3(0.08f, 0.064f, 0.045f),
      Colors = new ColorGrading(0, 0.14f, -0.08f, new Vector4(1, 0.93f, 0.78f, 0.5f))
    }, PlaceMill),
    new("village", "Village", new SceneLook {
      Target = new Vector3(0, 1, 0), Height = 16, Angles = new Vector2(45, 30),
      SunDirection = Vector3.Normalize(new Vector3(0.45f, 0.75f, 0.5f)), SunColor = new Vector3(1.5f, 1.3f, 1),
      AmbientSky = new Vector3(0.32f, 0.37f, 0.48f), AmbientGround = new Vector3(0.22f, 0.19f, 0.16f),
      Colors = new ColorGrading(0, 0.1f, 0.04f, new Vector4(1, 0.9f, 0.77f, 0.4f))
    }, PlaceVillage)
  ];

  /// <summary>Returns the details of a scene.</summary>
  public static SceneDetails Get(string name)
    => All.First(scene => string.Equals(scene.Name, name, StringComparison.Ordinal));

  /// <summary>The nodes of the mill already are in their places.</summary>
  private static IEnumerable<PlacedMesh> PlaceMill(IReadOnlyList<ModelNode> nodes) {
    foreach (var node in nodes)
      if (node.Mesh is { } mesh) { yield return new PlacedMesh(mesh, node.World, MILL_TONE); }
  }

  private static IEnumerable<PlacedMesh> PlaceVillage(IReadOnlyList<ModelNode> nodes) {
    foreach (var node in nodes) {
      if (node.Mesh is not { } mesh) { continue; }

      var tone = node.Name is "LampLight" or "Crystal" ? LAMP_TONE : 1;
      foreach (var (x, z, angle) in _village[node.Name])
        yield return new PlacedMesh(mesh,
          node.World * Matrix4x4.CreateRotationY(angle) * Matrix4x4.CreateTranslation(x, 0, z), tone);
    }
  }

  private static IEnumerable<(string Name, float X, float Z, float Angle)> CreateVillage() {
    yield return ("Grass", 0, 0, 0);
    yield return ("Street", 0, 0, 0);
    yield return ("Cottage", -6.5f, -6.5f, 0);
    yield return ("Workshop", 6.5f, -6.5f, 0);
    yield return ("Herbalist", -6.5f, 6.5f, 0);
    yield return ("Wall", 4.6f, 2.4f, 0);
    yield return ("Arch", 0, -9, 0);
    yield return ("Fire", 4.6f, 3.6f, 0);
    yield return ("Altar", 8.5f, 7.5f, 0.2f);
    yield return ("Crystal", 8.5f, 7.5f, 0);
    yield return ("Barrel", 9.5f, -4.85f, 0);
    yield return ("Barrel", 3.45f, -5.3f, 1);
    yield return ("Barrel", -3.55f, 8.9f, 0.7f);
    yield return ("Crate", 3.4f, -6.3f, 0.15f);
    yield return ("Crate", 9.6f, -8.1f, -0.2f);
    foreach (var (x, z) in new[] { (-2.1f, -2.1f), (2.1f, -2.1f), (-2.1f, 2.1f), (2.1f, 2.1f) }) {
      yield return ("Lamp", x, z, 0);
      yield return ("LampLight", x, z, 0);
    }

    for (var side = 0; side < 4; side++) {
      var angle = side * MathF.PI / 2;
      var (sine, cosine) = MathF.SinCos(angle);
      yield return ("Gate", sine * VILLAGE_LIMIT, cosine * VILLAGE_LIMIT, angle);
      for (var index = 0; index < 10; index++) {
        // The two in the middle are the gate.
        var along = (index < 5 ? index - 5.5f : index - 3.5f) * FENCE_PART;
        yield return (index == 3 ? "OldFence" : "Fence", sine * VILLAGE_LIMIT + cosine * along,
          cosine * VILLAGE_LIMIT - sine * along, angle);
      }
    }
  }
}
