// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using System.Runtime.InteropServices;
using Hecate.Assets;
using Hecate.Engine;
using Hecate.Graphics;

namespace Prototype.Watermill;

/// <summary>Everything that a frame shows, from the file that <c>Assets/build_models.py</c> makes.</summary>
internal sealed class Stage {
  /// <summary>The model, from the directory of the program.</summary>
  public const string FILE = "Assets/watermill.glb";

  /// <summary>The drawings of the characters, from the same directory.</summary>
  private const string PEOPLE = "Assets/Images/people.png";

  private const int MOTES = 300;

  // The size of a drawing of a character, and where the feet are, in pixels.
  private const int PERSON_WIDTH = 32;
  private const int PERSON_HEIGHT = 46;
  private const int PERSON_FEET = 1;
  private const int PERSON_FRAMES = 2;

  /// <summary>Pixels of a character in each meter. They are larger than the ones of the place, as in the reference.</summary>
  private const float PERSON_DENSITY = 24;

  /// <summary>Characters in the order of their image.</summary>
  private readonly static string[] _names = ["Miller", "Elder", "Traveler", "Boy"];

  private readonly MeshId _canopy;
  private readonly PointLight _lantern;
  private readonly ImageId _people;
  private readonly Placed[] _placed;
  private readonly Vector3[] _standing;
  private readonly Water _water;
  private readonly (MeshId Mesh, Matrix4x4 World) _wheel;

  /// <param name="graphics">What receives the meshes and the images.</param>
  /// <param name="options">What to show.</param>
  /// <param name="model">What <see cref="LoadModel" /> returns.</param>
  /// <param name="canopy">The leaves over the place, from <see cref="Canopy.Build" />.</param>
  public Stage(IGraphicsResources graphics, Options options, ModelData model, MeshData canopy) {
    var meshes = model.Meshes;
    // The first mesh of each image has its name, so another density can replace it.
    var images = model.Images.Select((image, index) => options.Images is { } directory
      ? graphics.AddImage(ImageLoader.Load(Path.Combine(directory,
          $"{meshes.First(mesh => mesh.Image == index && IsMaterial(mesh.Name)).Name.ToLowerInvariant()}.png")),
        image.Filter)
      : graphics.AddImage(image)).ToArray();
    var ids = meshes.Select(mesh => graphics.AddMesh(mesh, images[mesh.Image.GetValueOrDefault()])).ToArray();
    _canopy = graphics.AddMesh(canopy, images[Find("Leaves").Image.GetValueOrDefault()]);
    _placed = [
      .. model.Nodes.Where(node => node.Mesh is not null && node.Name is not "Wheel").Select((node, index)
        => new Placed(ids[node.Mesh.GetValueOrDefault()], new MeshInstance(node.World, GetTint(node.Name, index))))
    ];
    var wheel = GetNode("Wheel");
    _wheel = (ids[wheel.Mesh.GetValueOrDefault()], wheel.World);
    _standing = [.. _names.Select(name => GetNode(name).World.Translation)];
    _lantern = new PointLight(GetNode("Lantern").World.Translation, 4.2f, new Vector3(1, 0.6f, 0.26f) * 3.4f);
    _people = graphics.AddImage(ImageLoader.Load(Path.Combine(AppContext.BaseDirectory, PEOPLE)), ImageFilter.Nearest);
    _water = new Water(graphics, model, images, options.SunDirection);

    MeshData Find(string name) {
      return meshes.First(mesh => string.Equals(mesh.Name, name, StringComparison.Ordinal));
    }

    ModelNode GetNode(string name) {
      return model.Nodes.First(node => string.Equals(node.Name, name, StringComparison.Ordinal));
    }
  }

  /// <summary>Gives the model its colors back. A file has none above 1, so the script writes half of each one.</summary>
  internal static Vector4 Tint { get; } = new(2, 2, 2, 1);

  /// <summary>Loads the model of the place.</summary>
  /// <exception cref="AssetException">The file is missing or damaged.</exception>
  public static ModelData LoadModel()
    => ModelLoader.Load(Path.Combine(AppContext.BaseDirectory, FILE));

  public void Fill(RenderFrame frame, Options options, ICamera camera, float time) {
    foreach (var (mesh, instance) in _placed) frame.AddInstance(mesh, instance);

    if (options.HasCanopy) { frame.AddCaster(_canopy, Matrix4x4.Identity); }

    var turn = Matrix4x4.CreateRotationZ(time * 0.5f) * _wheel.World;
    frame.AddInstance(_wheel.Mesh, new MeshInstance(turn, Tint));
    if (options.HasWater) { _water.Fill(frame, turn, time); }

    frame.AddLight(_lantern);
    AddPeople(frame, camera, time);
    if (options.HasMotes) { AddMotes(frame, time); }
  }

  private static bool IsMaterial(string name)
    => name is "Wood" or "Stone" or "Slate" or "Props" or "Bark" or "Rock" or "Ground" or "Grass" or "Leaves";

  /// <summary>Gives each copy a tone of its own, and less light to the ones that are far.</summary>
  private static Vector4 GetTint(string name, int index) {
    if (IsMaterial(name)) { return Tint; }

    var tone = (name.StartsWith("Far", StringComparison.Ordinal) ? 0.7f : 1) *
               (0.88f + Noise.Hash(index, 2, 500) * 0.24f);
    return new Vector4(tone * (0.96f + Noise.Hash(index, 1, 500) * 0.08f), tone, tone, 1) * Tint;
  }

  private void AddPeople(RenderFrame frame, ICamera camera, float time) {
    // A camera that looks down sees less of what stands, so this gives the pixels their shape back.
    var across = (camera.Direction with { Y = 0 }).Length();
    var size = new Vector2(PERSON_WIDTH, PERSON_HEIGHT / across) /
               PERSON_DENSITY;
    var part = new SizeF(1f / _names.Length, 1f / PERSON_FRAMES);
    for (var index = 0; index < _names.Length; index++) {
      var row = MathF.Sin(time * 2.2f + index * 1.7f) > 0.2f ? 1 : 0;
      frame.AddBillboard(new Billboard(_standing[index], size, new Vector4(0.62f, 0.62f, 0.62f, 1)) {
        Facing = BillboardFacing.Upright, Pivot = new Vector2(0.5f, PERSON_FEET / (float)PERSON_HEIGHT),
        Image = _people,
        Source = new RectangleF(new PointF(part.Width * index, part.Height * row), part), Cutoff = 0.5f,
        CastsShadow = true,
        Lighting = BillboardLighting.Full
      });
    }
  }

  /// <summary>Dust that takes the light of its place, so only the one in the sun can be seen.</summary>
  private static void AddMotes(RenderFrame frame, float time) {
    for (var index = 0; index < MOTES; index++) {
      var phase = Noise.Hash(index, 4, 400) * MathF.Tau;
      var place = new Vector3(Noise.Hash(index, 1, 400) * 26 - 13, Noise.Hash(index, 2, 400) * 7 + 0.2f,
        Noise.Hash(index, 3, 400) * 18 - 8);
      place += new Vector3(MathF.Sin(time * 0.3f + phase), MathF.Sin(time * 0.23f + phase * 2) * 0.5f,
        MathF.Cos(time * 0.2f + phase)) * 0.5f;
      var size = 0.022f + Noise.Hash(index, 5, 400) * 0.03f;
      frame.AddBillboard(new Billboard(place, new Vector2(size), new Vector4(0.9f, 0.85f, 0.65f, 0.75f)) {
        Lighting = BillboardLighting.Full
      });
    }
  }

  /// <summary>A mesh, and where it is.</summary>
  [StructLayout(LayoutKind.Auto)]
  private readonly record struct Placed(MeshId Mesh, MeshInstance Instance);
}
