// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using Hecate.Core;
using Hecate.Engine;
using Hecate.Graphics;
using Hecate.Particles;

namespace Prototype.Images;

/// <summary>The images of a preset, and the shapes around them.</summary>
/// <remarks>It only writes to a frame, so everything here runs without a window.</remarks>
public sealed class ImageStage {
  /// <summary>Plants of <see cref="ImagePreset.Many" />.</summary>
  public const int MANY = 2_000;

  /// <summary>Seconds between two times that the chest of <see cref="ImagePreset.Clips" /> opens.</summary>
  public const float CHEST_SECONDS = 4;

  private const float CUTOFF = 0.5f;
  private const float SPEED = 1.7f;
  private const float TRAVELER_WIDTH = 1.3f;
  private const uint WALL = 0xA89C8C;

  private readonly static WalkPath _path = new(6.4f, 3);
  private readonly MeshId _box;
  private readonly MeshId _bulb;
  private readonly ImageCost _cost;
  private readonly ParticleEmitter[] _emitters = [];
  private readonly MeshId _floor;
  private readonly ImageId[] _images;
  private readonly MeshId[] _models;
  private readonly PreparedImages[] _prepared;
  private readonly ImagePreset _preset;
  private float _time;

  /// <summary>Creates the scene of a preset.</summary>
  /// <param name="meshes">
  ///   The meshes of <see cref="Shapes.CreateAll" />, the one of <see cref="Shapes.CreateFloor" />, and the ones of
  ///   <see cref="Models.Sort" />, in this order.
  /// </param>
  /// <param name="images">The images of <see cref="Pictures.Files" />, in the same order.</param>
  /// <param name="prepared">What <see cref="ImagePreset.Prepared" /> shows, from the left to the right.</param>
  /// <param name="preset">What to show.</param>
  /// <param name="cost">What the plants of <see cref="ImagePreset.Many" /> have.</param>
  public ImageStage(IReadOnlyList<MeshId> meshes, IReadOnlyList<ImageId> images,
    IReadOnlyList<PreparedImages> prepared, ImagePreset preset, ImageCost cost = ImageCost.Shadow) {
    ArgumentNullException.ThrowIfNull(meshes);
    ArgumentNullException.ThrowIfNull(images);
    ArgumentNullException.ThrowIfNull(prepared);
    if (meshes.Count != 3 + Enum.GetValues<Model>().Length) {
      throw new ArgumentException("The showcase has two shapes, a floor, and its models.", nameof(meshes));
    }

    if (images.Count != Pictures.Files.Count) {
      throw new ArgumentException($"The showcase has {Pictures.Files.Count} images.", nameof(images));
    }

    (_box, _bulb, _floor, _models) = (meshes[0], meshes[1], meshes[2], [.. meshes.Skip(3)]);
    (_images, _prepared, _preset, _cost) = ([.. images], [.. prepared], preset, cost);
    if (preset is not ImagePreset.Together) { return; }

    var fire = Matrix4x4.CreateTranslation(0, 0.3f, 0);
    _emitters = [
      new ParticleEmitter(Effects.Smoke, 1) { Place = fire * Matrix4x4.CreateTranslation(0, 1, 0) },
      new ParticleEmitter(Effects.Fire, 2) { Place = fire }
    ];
    foreach (var emitter in _emitters) emitter.Play();
  }

  /// <summary>Opacity of the images that have a mask, of the box that vanishes with them, and of the models.</summary>
  public float Opacity { get; set; } = 1;

  /// <summary>Returns how many meters the camera is zoomed in to see the whole of a preset, and little else.</summary>
  public static float GetDefaultZoom(ImagePreset preset)
    => preset switch {
      ImagePreset.Clips or ImagePreset.Mask => 6,
      ImagePreset.Facing or ImagePreset.Fade => 4,
      ImagePreset.Walk or ImagePreset.Light or ImagePreset.Together or ImagePreset.Textures
        or ImagePreset.Prepared => 3,
      ImagePreset.Many => -3,
      var _ => 1
    };

  /// <summary>Returns the point that the camera looks at.</summary>
  public static Vector3 GetTarget(ImagePreset preset)
    => preset is ImagePreset.Many ? Vector3.Zero : new Vector3(0, 1, 0);

  /// <summary>Advances what moves.</summary>
  public void Update(float seconds) {
    _time += seconds;
    foreach (var emitter in _emitters) emitter.Update(seconds);
  }

  /// <summary>Adds the scene to the frame, which the caller clears and gives a camera.</summary>
  /// <param name="frame">Frame to add it to.</param>
  /// <param name="camera">Camera that sees it.</param>
  /// <param name="sun">Light of the sky.</param>
  public void Fill(RenderFrame frame, ICamera camera, in Sunlight sun) {
    ArgumentNullException.ThrowIfNull(frame);
    ArgumentNullException.ThrowIfNull(camera);
    sun.Fill(frame);
    Place(frame, _box, new Vector3(80, 0.2f, 80), new Vector3(0, -0.2f, 0), 0x7E8F74);
    switch (_preset) {
      case ImagePreset.Walk:
        AddWalk(frame, camera, sun.IsNight);
        break;
      case ImagePreset.Facing:
        AddFacing(frame, camera);
        break;
      case ImagePreset.Mask:
        AddCrossing(frame, camera);
        break;
      case ImagePreset.Fade:
        AddFade(frame, camera);
        break;
      case ImagePreset.Filter:
        AddFilters(frame, camera);
        break;
      case ImagePreset.Light:
        AddShadows(frame, camera);
        break;
      case ImagePreset.Clips:
        AddClips(frame, camera);
        break;
      case ImagePreset.Together:
        AddTogether(frame, camera);
        break;
      case ImagePreset.Many:
        AddMany(frame, camera);
        break;
      case ImagePreset.Textures:
        AddModels(frame, camera, sun.IsNight);
        break;
      case ImagePreset.Prepared:
        AddPrepared(frame, camera);
        break;
      default:
        throw new InvalidOperationException($"{_preset} is not a preset.");
    }
  }

  private void AddWalk(RenderFrame frame, ICamera camera, bool isNight) {
    Place(frame, _box, new Vector3(3.6f, 2.4f, 0.4f), Vector3.Zero, WALL);
    Place(frame, _box, new Vector3(0.5f, 1.1f, 0.5f), new Vector3(2.3f, 0, 0), WALL);
    var (place, direction) = _path.Follow(_time * SPEED);
    AddTraveler(frame, camera, place, Pictures.Walk.Sample(_time), direction);
    AddPlant(frame, camera, 0, new Vector3(-4.4f, 0, -2.8f), 3.2f);
    AddPlant(frame, camera, 1, new Vector3(4.5f, 0, -1.2f), 1.7f);
    if (isNight) { AddLamp(frame, new Vector3(1, 1.9f, 0.5f), 7, 9); }
  }

  /// <summary>Plants that stand, signs and a drawing that are fixed, and a glow that goes with the camera.</summary>
  private void AddFacing(RenderFrame frame, ICamera camera) {
    AddPlant(frame, camera, 1, new Vector3(-3, 0, 1.4f), 2);
    AddPlant(frame, camera, 2, new Vector3(-1.4f, 0, 2.7f), 1.6f);

    Place(frame, _box, new Vector3(0.16f, 1.5f, 0.16f), new Vector3(0, 0, -1.6f), 0x6A4834);
    frame.AddBillboard(Fix(Picture.Sign, new Vector3(0, 1.7f, -1.5f), new Vector2(1.92f, 1.2f), Quaternion.Identity));

    // On the side of a wall, which looks to +X.
    Place(frame, _box, new Vector3(0.4f, 2.4f, 2.6f), new Vector3(-3.4f, 0, -2), WALL);
    frame.AddBillboard(Fix(Picture.Sign, new Vector3(-3.18f, 1.4f, -2), new Vector2(1.6f, 1),
      Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.PI / 2)) with {
      CastsShadow = false
    });

    // It lies on the ground, a little above it, and has no mask, because it hides nothing.
    frame.AddBillboard(new Billboard(new Vector3(2.2f, 0.02f, 1.2f), new Vector2(2.8f), new Vector4(1, 1, 1, 0.8f)) {
      Facing = BillboardFacing.Fixed, Image = GetImage(Picture.Circle), Lighting = BillboardLighting.Full,
      Orientation = Quaternion.CreateFromAxisAngle(Vector3.UnitX, -MathF.PI / 2)
    });

    Place(frame, _box, new Vector3(0.2f, 1.5f, 0.2f), new Vector3(3, 0, -1.8f), 0x55585F);
    AddLamp(frame, new Vector3(3, 1.6f, -1.8f), 3, 5);
  }

  /// <summary>
  ///   Two plants that cross as an X and someone between their leaves, blended at the left and with a mask at the right.
  /// </summary>
  private void AddCrossing(RenderFrame frame, ICamera camera) {
    foreach (var hasMask in new[] { false, true }) {
      var center = GetPlace(camera, hasMask ? 2.2f : -2.2f, 0);
      for (var index = 0; index < 2; index++) {
        var orientation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, camera.Yaw + (index * 2 - 1) * MathF.PI / 4);
        var plant = Fix(Picture.Fern, center, new Vector2(2.6f, 3), orientation) with { Pivot = new Vector2(0.5f, 0) };
        frame.AddBillboard(hasMask ? plant : plant with { Cutoff = 0, CastsShadow = false });
      }

      var person = CreateTraveler(camera, center + camera.Right * 0.8f, Pictures.Stand.Sample(_time), camera.Right);
      frame.AddBillboard(hasMask ? person : person with { Cutoff = 0, CastsShadow = false });
    }
  }

  private void AddFade(RenderFrame frame, ICamera camera) {
    Place(frame, _box, new Vector3(6, 1, 0.3f), new Vector3(0, 0, -1.6f), WALL);
    AddTraveler(frame, camera, new Vector3(-1.6f, 0, 0), Pictures.Stand.Sample(_time), camera.Right);
    AddPlant(frame, camera, 1, new Vector3(0.4f, 0, 0), 2);
    frame.AddBillboard(Stand(Picture.Fern, new RectangleF(0, 0, 1, 1), new Vector3(1.6f, 0, 1.8f), 2, Vector2.One,
      camera));
    Place(frame, _box, new Vector3(1.2f), new Vector3(2.6f, 0, 0), 0xC2543B, Opacity);
  }

  /// <summary>Parallel to the screen and without light, so that a pixel of the image has only one color.</summary>
  private void AddFilters(RenderFrame frame, ICamera camera) {
    for (var side = 0; side < 2; side++) {
      var isSmooth = side == 1;
      var middle = isSmooth ? 4.6f : -4.6f;
      for (var half = 0; half < 2; half++) {
        // Without an image, so the color is all there is.
        var tone = half == 0 ? 0xE8E4DAu : 0x2A2C38u;
        var (behind, part) = OnScreen(camera, middle - 2.1f + half * 4.2f, 0, -2);
        frame.AddBillboard(new Billboard(behind, new Vector2(4.2f, 10.8f) * part, LinearColor.FromRgb(tone)) {
          Cutoff = CUTOFF
        });
        Show(isSmooth ? Picture.SmoothTraveler : Picture.Traveler, Pictures.Stand.Sample(0),
          new Vector2(middle - 2.1f + half * 4.2f, 2), new Vector2(3.6f, 5.4f));
      }

      var parts = Pictures.SmallParts;
      for (var index = 0; index < parts.Count; index++) {
        var source = Pictures.GetSource(parts[index], Pictures.PartsPixels);
        var size = new Vector2(1.6f, 1.6f * parts[index].Height / parts[index].Width);
        var picture = isSmooth ? Picture.SmoothParts : Picture.Parts;
        Show(picture, source, new Vector2(middle - 3 + index * 1.8f, -2.2f), size);
        Show(picture, Pictures.Mirror(source), new Vector2(middle - 3 + index * 1.8f, -4), size);
      }

      Show(isSmooth ? Picture.SmoothParts : Picture.Parts, new RectangleF(0, 0, 1, 1), new Vector2(middle + 2.8f, -3),
        new Vector2(2, 1));
    }

    void Show(Picture picture, RectangleF source, Vector2 place, Vector2 size) {
      var (position, part) = OnScreen(camera, place.X, place.Y, 0);
      frame.AddBillboard(new Billboard(position, size * part, Fade()) {
        Image = GetImage(picture), Source = source, Cutoff = CUTOFF
      });
    }
  }

  /// <summary>People from the inside of the shadow of a wall to the outside, one in the shadow of another, and a lamp.</summary>
  private void AddShadows(RenderFrame frame, ICamera camera) {
    Place(frame, _box, new Vector3(4, 3, 0.4f), new Vector3(-2.6f, 0, 1.6f), WALL);
    // Narrower than a person, so that its shadow covers only a part of them.
    Place(frame, _box, new Vector3(0.3f, 3, 0.3f), new Vector3(2.4f, 0, 2.6f), WALL);
    var pose = Pictures.Stand.Sample(_time);
    foreach (var place in new[] {
               new Vector3(-2.6f, 0, 0.6f), new Vector3(-0.5f, 0, 0.2f), new Vector3(1.4f, 0, -0.6f),
               new Vector3(3.4f, 0, 0.8f), new Vector3(3.9f, 0, -0.4f)
             }) AddTraveler(frame, camera, place, pose, camera.Right);

    AddPlant(frame, camera, 1, new Vector3(-3.4f, 0, -1.8f), 1.7f);
    var (sine, cosine) = MathF.SinCos(_time * 0.8f);
    AddLamp(frame, new Vector3(cosine * 3.6f, 1.2f, -1.4f + sine * 1.6f), 6, 6);
  }

  private void AddClips(RenderFrame frame, ICamera camera) {
    var chest = _time % CHEST_SECONDS;
    AddChest(-2.2f, Pictures.Open.Sample(chest));
    AddChest(0, Pictures.OpenAlways.Sample(chest));
    AddTraveler(frame, camera, GetPlace(camera, 2.2f, 0), Pictures.Stand.Sample(_time), -camera.Right);

    void AddChest(float x, RectangleF source) {
      frame.AddBillboard(Stand(Picture.Chest, source, GetPlace(camera, x, 0), 1.8f, Pictures.ChestPixels, camera));
    }
  }

  private void AddTogether(RenderFrame frame, ICamera camera) {
    var pose = Pictures.Stand.Sample(_time);
    AddTraveler(frame, camera, new Vector3(-1.5f, 0, 0.9f), pose, Vector3.UnitX);
    AddTraveler(frame, camera, new Vector3(1.6f, 0, 0.6f), pose, -Vector3.UnitX);
    AddTraveler(frame, camera, new Vector3(0.6f, 0, -1.8f), pose, -Vector3.UnitX);
    AddPlant(frame, camera, 0, new Vector3(-3.4f, 0, -2.4f), 3.6f);
    AddPlant(frame, camera, 1, new Vector3(3.2f, 0, -1.6f), 1.9f);
    AddPlant(frame, camera, 2, new Vector3(-0.8f, 0, 3), 1.5f);
    // Two sheets of glass, with someone between them.
    Place(frame, _box, new Vector3(2.4f, 1.9f, 0.1f), new Vector3(3.6f, 0, 2.6f), 0x3F7FBF, 0.45f);
    Place(frame, _box, new Vector3(2.4f, 1.9f, 0.1f), new Vector3(3.6f, 0, 4.2f), 0xC2543B, 0.45f);
    AddTraveler(frame, camera, new Vector3(3.6f, 0, 3.4f), pose, -Vector3.UnitX);

    for (var index = 0; index < 5; index++) {
      var log = Matrix4x4.CreateScale(0.16f, 0.8f, 0.16f) * Matrix4x4.CreateRotationZ(1.1f) *
                Matrix4x4.CreateTranslation(0.72f, 0.05f, 0) * Matrix4x4.CreateRotationY(MathF.Tau * index / 5);
      frame.AddInstance(_box, new MeshInstance(log, LinearColor.FromRgb(0x6A452C)));
    }

    var flicker = 1 + 0.1f * MathF.Sin(_time * 11) + 0.07f * MathF.Sin(_time * 27 + 1);
    AddLight(frame, new Vector3(0, 1, 0), 0xFF9A40, 8 * flicker, 8);
    foreach (var emitter in _emitters) ParticleExtractor.Extract(emitter, frame, GetImage(Picture.Glow));
  }

  private void AddMany(RenderFrame frame, ICamera camera) {
    const int COLUMNS = 50;
    const int ROWS = MANY / COLUMNS;
    for (var index = 0; index < MANY; index++) {
      var (row, column) = Math.DivRem(index, COLUMNS);
      // Out of the lines of the grid, always in the same way.
      var shift = new Vector3(index * 37 % 11 - 5, 0, index * 53 % 13 - 6) * 0.03f;
      var place = new Vector3((column - COLUMNS * 0.5f) * 0.6f, 0, (row - ROWS * 0.5f) * 0.7f) + shift;
      var plant = Stand(Picture.Plants, Pictures.GetPlant(index % 3), place, 1.1f, Pictures.PlantPixels, camera);
      frame.AddBillboard(_cost switch {
        ImageCost.Plain => plant with {
          Facing = BillboardFacing.Camera, Cutoff = 0, CastsShadow = false, Lighting = BillboardLighting.Unlit
        },
        ImageCost.Mask => plant with { CastsShadow = false, Lighting = BillboardLighting.Unlit },
        ImageCost.Light => plant with { CastsShadow = false },
        var _ => plant
      });
    }
  }

  /// <summary>A house and a fence with each filter, on a floor that is one rectangle.</summary>
  private void AddModels(RenderFrame frame, ICamera camera, bool isNight) {
    // A little above the ground, which would hide it.
    Place(frame, _floor, Vector3.One, new Vector3(0, 0.02f, 0), 0xFFFFFF);
    foreach (var (house, fence, side) in new[] {
               (Model.House, Model.Fence, -1), (Model.SmoothHouse, Model.SmoothFence, 1)
             }) {
      var middle = side * 2.9f;
      AddModel(frame, house, new Vector3(middle, 0.02f, -2), 0);
      AddModel(frame, fence, new Vector3(middle, 0.02f, 2.6f), 0);
      AddModel(frame, fence, new Vector3(side * 4.9f, 0.02f, 0.6f), MathF.PI / 2);
      AddTraveler(frame, camera, new Vector3(middle + 0.6f, 0.02f, 1.6f), Pictures.Stand.Sample(_time), camera.Right);
    }

    if (isNight) { AddLamp(frame, new Vector3(0, 1.4f, 1.2f), 7, 9); }
  }

  /// <summary>A leaf without a mask, a tree with one, and a fence, for each way of having the images.</summary>
  private void AddPrepared(RenderFrame frame, ICamera camera) {
    for (var index = 0; index < _prepared.Length; index++) {
      var (fern, plants, fence) = _prepared[index];
      var right = (index - (_prepared.Length - 1) / 2f) * 4.4f;
      var leaf = Stand(Picture.Fern, new RectangleF(0, 0, 1, 1), GetPlace(camera, right - 1, 0), 2, Vector2.One,
        camera);
      frame.AddBillboard(leaf with { Image = fern, Cutoff = 0, CastsShadow = false });
      frame.AddBillboard(Stand(Picture.Plants, Pictures.GetPlant(0), GetPlace(camera, right + 1, 0), 2,
        Pictures.PlantPixels, camera) with {
        Image = plants
      });
      var place = Matrix4x4.CreateRotationY(camera.Yaw) * Matrix4x4.CreateTranslation(GetPlace(camera, right, -1.6f));
      frame.AddInstance(fence, new MeshInstance(place, Fade()));
    }
  }

  private void AddModel(RenderFrame frame, Model model, Vector3 position, float turn)
    => frame.AddInstance(_models[(int)model],
      new MeshInstance(Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(position),
        Fade()));

  private void AddTraveler(RenderFrame frame, ICamera camera, Vector3 feet, RectangleF source, Vector3 direction)
    => frame.AddBillboard(CreateTraveler(camera, feet, source, direction));

  /// <summary>The image looks to the right, so it is mirrored for who goes to the left of the screen.</summary>
  private Billboard CreateTraveler(ICamera camera, Vector3 feet, RectangleF source, Vector3 direction)
    => Stand(Picture.Traveler, Vector3.Dot(direction, camera.Right) < 0 ? Pictures.Mirror(source) : source, feet,
      TRAVELER_WIDTH, Pictures.TravelerPixels, camera);

  private void AddPlant(RenderFrame frame, ICamera camera, int index, Vector3 feet, float width)
    => frame.AddBillboard(Stand(Picture.Plants, Pictures.GetPlant(index), feet, width, Pictures.PlantPixels, camera));

  /// <summary>Something that stands on the ground and that the scene lights.</summary>
  private Billboard Stand(Picture picture, RectangleF source, Vector3 feet, float width, Vector2 pixels,
    ICamera camera)
    => new(feet, new Vector2(width, Pictures.GetHeight(width, pixels, camera.Direction)), Fade()) {
      Facing = BillboardFacing.Upright, Pivot = new Vector2(0.5f, 0), Image = GetImage(picture), Source = source,
      Cutoff = CUTOFF, CastsShadow = true, Lighting = BillboardLighting.Full
    };

  private Billboard Fix(Picture picture, Vector3 center, Vector2 size, Quaternion orientation)
    => new(center, size, Fade()) {
      Facing = BillboardFacing.Fixed, Orientation = orientation, Image = GetImage(picture), Cutoff = CUTOFF,
      CastsShadow = true, Lighting = BillboardLighting.Full
    };

  private Vector4 Fade()
    => new(1, 1, 1, Opacity);

  private ImageId GetImage(Picture picture)
    => _images[(int)picture];

  /// <summary>A point of the ground, from the center to the right and to the top of the screen.</summary>
  private static Vector3 GetPlace(ICamera camera, float right, float up)
    => camera.Right * right - Vector3.Normalize(camera.Direction with { Y = 0 }) * up;

  /// <summary>
  ///   A point of a plane parallel to the screen, halfway to the camera and far above the ground, and how much of its size
  ///   something there must have to look as if it were at the target. It is less than all of it with a perspective.
  /// </summary>
  private static (Vector3 Position, float Part) OnScreen(ICamera camera, float right, float up, float closer) {
    var away = camera.Distance / 2 + closer;
    var part = camera is PerspectiveCamera ? (camera.Distance - away) / camera.Distance : 1;
    return (camera.Target + camera.Right * (right * part) +
            Vector3.Cross(camera.Direction, camera.Right) * (up * part) + camera.Direction * away, part);
  }

  /// <summary>A small cube that lights the scene, with a glow around it.</summary>
  private void AddLamp(RenderFrame frame, Vector3 position, float strength, float radius) {
    const uint COLOR = 0xFFB45A;
    // The mesh goes from the ground up.
    Place(frame, _bulb, new Vector3(0.22f), position - new Vector3(0, 0.11f, 0), COLOR);
    frame.AddBillboard(new Billboard(position, new Vector2(1.6f), LinearColor.FromRgb(COLOR) with { W = 0.5f }) {
      Image = GetImage(Picture.Glow), IsAdditive = true
    });
    AddLight(frame, position, COLOR, strength, radius);
  }

  private static void AddLight(RenderFrame frame, Vector3 position, uint rgb, float strength, float radius) {
    var color = LinearColor.FromRgb(rgb);
    frame.AddLight(new PointLight(position, radius, new Vector3(color.X, color.Y, color.Z) * strength));
  }

  private static void Place(RenderFrame frame, MeshId mesh, Vector3 size, Vector3 position, uint rgb, float opacity = 1)
    => frame.AddInstance(mesh,
      new MeshInstance(Matrix4x4.CreateScale(size) * Matrix4x4.CreateTranslation(position),
        LinearColor.FromRgb(rgb) with { W = opacity }));
}
