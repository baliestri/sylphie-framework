// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using Hecate.Assets;
using Hecate.Graphics;

namespace Prototype.Watermill;

/// <summary>
///   The stream, which has no surface: what is around it is there again, upside down and with less light, and lines of
///   light float over that. The renderer has no reflections, so this is an approximation for water that does not move
///   much.
/// </summary>
internal sealed class Water {
  /// <summary>Height of the water, as in <c>Assets/land.py</c>.</summary>
  public const float HEIGHT = -0.6f;

  private const string FILE = "Assets/Images/water.png";
  private const int DROPS = 260;
  private const int SPLASHES = 70;

  /// <summary>Meters of the image of the lines of light.</summary>
  private const float TILE = 4;

  /// <summary>Radius of the wheel, with its boards.</summary>
  private const float WHEEL = 2.3f;

  /// <summary>How much of the light comes back from the water.</summary>
  private const float REFLECTION = 0.42f;

  // What can appear in the water. The rest would only take time.
  private readonly static Vector3 _least = new(-4, HEIGHT, -14);
  private readonly static Vector3 _most = new(19, 14, 13);

  private readonly static Matrix4x4 _flip = Matrix4x4.CreateScale(1, -1, 1);
  private readonly static Quaternion _flat = Quaternion.CreateFromAxisAngle(Vector3.UnitX, -MathF.PI / 2);

  private readonly ImageId _lines;
  private readonly MeshId[] _reflections;
  private readonly MeshId _wheel;

  public Water(IGraphicsResources graphics, ModelData model, ImageId[] images, Vector3 sun) {
    var meshes = model.Meshes;
    var groups = model.Nodes.Where(node => node.Mesh is not null && node.Name is not "Wheel")
      .GroupBy(node => meshes[node.Mesh.GetValueOrDefault()].Image.GetValueOrDefault());
    _reflections = [
      ..
      from picture in groups
      let mesh = Reflect(picture.Select(node => (meshes[node.Mesh.GetValueOrDefault()], node.World)), sun)
      where mesh.Indices.Length > 0
      select graphics.AddMesh(mesh, images[picture.Key])
    ];
    var wheel = meshes.First(mesh => mesh.Name is "Wheel");
    _wheel = graphics.AddMesh(Flip(wheel), images[wheel.Image.GetValueOrDefault()]);
    _lines = graphics.AddImage(ImageLoader.Load(Path.Combine(AppContext.BaseDirectory, FILE)), ImageFilter.Nearest);
  }

  /// <param name="frame">Frame that shows the water.</param>
  /// <param name="wheel">Place of the wheel, with its turn.</param>
  /// <param name="time">Seconds since the start.</param>
  public void Fill(RenderFrame frame, Matrix4x4 wheel, float time) {
    foreach (var mesh in _reflections) frame.AddInstance(mesh, new MeshInstance(Matrix4x4.Identity, Stage.Tint));

    frame.AddInstance(_wheel, new MeshInstance(_flip * wheel * _flip * Matrix4x4.CreateTranslation(0, 2 * HEIGHT, 0),
      Stage.Tint));
    AddLines(frame, time);
    AddDrops(frame, wheel.Translation, time);
  }

  /// <summary>Returns the same shapes under the water, whose light was calculated here because the sun is over them.</summary>
  internal static MeshData Reflect(IEnumerable<(MeshData Mesh, Matrix4x4 World)> parts, Vector3 sun) {
    var vertices = new List<MeshVertex>();
    var indices = new List<uint>();
    float? cutoff = null;
    foreach (var (mesh, world) in parts) {
      cutoff = mesh.AlphaCutoff;
      var places = Array.ConvertAll(mesh.Vertices, vertex => Vector3.Transform(vertex.Position, world));
      var known = new Dictionary<uint, uint>();
      for (var index = 0; index < mesh.Indices.Length; index += 3) {
        var corners = mesh.Indices.AsSpan(index, 3);
        if (!IsNear(places[corners[0]]) ||
            !IsNear(places[corners[1]]) ||
            !IsNear(places[corners[2]])) { continue; }

        // In the other order, because a mirror changes which side is the front.
        foreach (var corner in (ReadOnlySpan<uint>)[corners[0], corners[2], corners[1]]) {
          if (!known.TryGetValue(corner, out var vertex)) {
            vertex = (uint)vertices.Count;
            known.Add(corner, vertex);
            vertices.Add(Light(mesh.Vertices[corner], places[corner],
              Vector3.Normalize(Vector3.TransformNormal(mesh.Vertices[corner].Normal, world)), sun));
          }

          indices.Add(vertex);
        }
      }
    }

    return new MeshData("Reflection", [.. vertices], [.. indices]) { AlphaCutoff = cutoff };

    static bool IsNear(Vector3 place) {
      return Vector3.Clamp(place, _least, _most) == place;
    }
  }

  private static MeshVertex Light(MeshVertex vertex, Vector3 place, Vector3 normal, Vector3 sun) {
    var light = new Vector3(0.09f, 0.1f, 0.1f);
    if (Canopy.IsLit(place, sun)) { light += new Vector3(2.6f, 2.2f, 1.4f) * MathF.Max(Vector3.Dot(normal, sun), 0); }

    light += new Vector3(vertex.Color.W);
    // A vertex has one number for its own light, so the color takes the rest.
    var most = MathF.Max(light.X, MathF.Max(light.Y, light.Z));
    var color = new Vector3(vertex.Color.X, vertex.Color.Y, vertex.Color.Z) * light / most;
    return new MeshVertex(place with { Y = 2 * HEIGHT - place.Y }, normal with { Y = -normal.Y },
        new Vector4(color * new Vector3(0.8f, 1, 0.92f), most * REFLECTION))
      { TextureCoordinate = vertex.TextureCoordinate };
  }

  private static MeshData Flip(MeshData mesh) {
    var indices = mesh.Indices.ToArray();
    for (var index = 0; index < indices.Length; index += 3)
      (indices[index + 1], indices[index + 2]) = (indices[index + 2], indices[index + 1]);

    return mesh with {
      Indices = indices,
      Vertices = Array.ConvertAll(mesh.Vertices, vertex => vertex with {
        Position = vertex.Position with { Y = -vertex.Position.Y },
        Normal = vertex.Normal with { Y = -vertex.Normal.Y },
        Color = vertex.Color with { W = 0.3f * REFLECTION }
      })
    };
  }

  /// <summary>Adds dark lines that break the reflections, and light ones that only the sun shows.</summary>
  private void AddLines(RenderFrame frame, float time) {
    for (var row = 0; row < 7; row++)
      for (var column = 0; column < 4; column++) {
        var place = new Vector3(2 + column * TILE, HEIGHT, -9 + row * TILE);
        Add(place + new Vector3(MathF.Sin(time * 0.7f) * 0.1f, 0, time * 0.35f % TILE),
          new Vector4(0.01f, 0.018f, 0.016f, 0.8f),
          BillboardLighting.Unlit, false);
        Add(place + new Vector3(1.3f, 0.01f, time * 0.5f % TILE), new Vector4(0.014f, 0.022f, 0.02f, 0.9f),
          BillboardLighting.Unlit, true);
        Add(place + new Vector3(0.6f, 0.02f, time * 0.62f % TILE), new Vector4(0.45f, 0.45f, 0.36f, 0.8f),
          BillboardLighting.Full, true);
      }

    void Add(Vector3 place, Vector4 color, BillboardLighting lighting, bool isMirrored) {
      frame.AddBillboard(new Billboard(place, new Vector2(TILE), color) {
        Facing = BillboardFacing.Fixed, Orientation = _flat, Image = _lines, Lighting = lighting,
        Source = isMirrored ? new RectangleF(1, 0, -1, 1) : new RectangleF(0, 0, 1, 1)
      });
    }
  }

  /// <summary>Adds what falls from the flume, goes down with the wheel, and splashes at its foot.</summary>
  private static void AddDrops(RenderFrame frame, Vector3 axle, float time) {
    for (var index = 0; index < DROPS; index++) {
      var (across, depth) = (Noise.Hash(index, 1, 600) - 0.5f, (Noise.Hash(index, 2, 600) - 0.5f) * 0.9f);
      var progress = (time * (0.32f + Noise.Hash(index, 3, 600) * 0.08f) + Noise.Hash(index, 4, 600)) % 1;
      // From over the wheel, along its left side, and then straight down.
      Vector2 place;
      if (progress < 0.12f) {
        var part = progress / 0.12f;
        place = new Vector2(0.5f - part * 0.6f, WHEEL + 0.45f * (1 - part * part));
      }
      else if (progress < 0.7f) {
        var (sine, cosine) = MathF.SinCos(MathF.PI / 2 + (progress - 0.12f) / 0.58f * 1.9f);
        place = new Vector2(cosine, sine) * (WHEEL + across * 0.25f);
      }
      else {
        var part = (progress - 0.7f) / 0.3f;
        var (sine, cosine) = MathF.SinCos(MathF.PI / 2 + 1.9f);
        var start = new Vector2(cosine, sine) * (WHEEL + across * 0.25f);
        place = start with { Y = float.Lerp(start.Y, HEIGHT - axle.Y, part * part) };
      }

      var size = new Vector2(0.03f, progress > 0.7f ? 0.2f : 0.07f);
      frame.AddBillboard(new Billboard(axle + new Vector3(place + new Vector2(across * 0.12f, 0), depth + 0.1f), size,
        new Vector4(0.6f, 0.68f, 0.66f, 0.7f)) { Lighting = BillboardLighting.Full, Emission = 0.06f });
    }

    for (var index = 0; index < SPLASHES; index++) {
      var progress = (time * 0.9f + Noise.Hash(index, 5, 600)) % 1;
      var (sine, cosine) = MathF.SinCos(Noise.Hash(index, 6, 600) * MathF.Tau);
      var reach = 0.25f + progress * 0.9f * Noise.Hash(index, 7, 600);
      var place = new Vector3(axle.X - 1.4f + cosine * reach, HEIGHT + 0.05f + 1.6f * progress * (1 - progress) *
        Noise.Hash(index, 8, 600), axle.Z + 0.3f + sine * reach * 0.8f);
      frame.AddBillboard(
        new Billboard(place, new Vector2(0.05f), new Vector4(0.7f, 0.76f, 0.72f, 0.8f * (1 - progress))) {
          Lighting = BillboardLighting.Full, Emission = 0.08f
        });
    }
  }
}
