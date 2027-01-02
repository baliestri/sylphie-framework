// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using Hecate.Core;
using Hecate.Engine;
using Hecate.Graphics;

namespace Prototype.Hd2d;

/// <summary>The village, and who walks in it.</summary>
/// <remarks>It only writes to a frame, so everything here runs without a window.</remarks>
public sealed class VillageStage {
  /// <summary>Height of the point that the camera follows.</summary>
  private const float EYES = 1;

  private const float CUTOFF = 0.5f;
  private const float FOLLOW_RATE = 8;

  /// <summary>How fast the light changes when the rain starts or stops, which takes about a second.</summary>
  private const float SKY_RATE = 3;

  /// <summary>Height of the wood that burns.</summary>
  private const float WOOD = 0.12f;

  /// <summary>Color of the glass by day, which is the sky, with its opacity.</summary>
  private readonly static Vector4 _dayGlass = new(0.42f, 0.6f, 0.78f, 0.35f);

  /// <summary>Color of the glass at night, in front of the light of the house.</summary>
  private readonly static Vector4 _nightGlass = new(1, 0.62f, 0.2f, 0.35f);

  private readonly int?[] _directions = new int?[1 + Village.Villagers.Length];
  private readonly ImageId[] _images;
  private readonly MeshId[] _models;
  private readonly Occlusion _occlusion = new(Village.Buildings);
  private readonly Pane[] _panes;
  private float _rain;
  private float _time;

  /// <summary>Creates the village.</summary>
  /// <param name="models">The meshes of <see cref="Models" />, in the order of <see cref="Model" />.</param>
  /// <param name="panes">The glass of the windows.</param>
  /// <param name="images">The images of <see cref="Pictures.Files" />, in the same order.</param>
  /// <param name="walker">Who the player moves.</param>
  public VillageStage(IReadOnlyList<MeshId> models, IReadOnlyList<Pane> panes, IReadOnlyList<ImageId> images,
    Walker walker) {
    ArgumentNullException.ThrowIfNull(models);
    ArgumentNullException.ThrowIfNull(panes);
    ArgumentNullException.ThrowIfNull(images);
    ArgumentNullException.ThrowIfNull(walker);
    (_models, _panes, _images, Walker) = ([.. models], [.. panes], [.. images], walker);
  }

  /// <summary>Whether it is night.</summary>
  public bool IsNight { get; set; }

  /// <summary>Whether the windows have glass and the buildings vanish. The particles do not follow it.</summary>
  public bool HasTransparency { get; init; } = true;

  /// <summary>The fire, the rain, and the altar.</summary>
  public VillageEffects Effects { get; } = new();

  /// <summary>The effects of the image.</summary>
  public ImageMix Image { get; } = new();

  /// <summary>Who the player moves.</summary>
  public Walker Walker { get; }

  /// <summary>Point that the camera must look at to see the character.</summary>
  public Vector3 Target => Walker.Feet + new Vector3(0, EYES, 0);

  /// <summary>Advances everything, and makes the camera follow the character.</summary>
  /// <param name="stick">Where the player points to on the screen.</param>
  /// <param name="camera">Camera that sees the village.</param>
  /// <param name="aspect">Width of the screen divided by its height.</param>
  /// <param name="seconds">Time since the previous frame.</param>
  public void Update(Vector2 stick, ICamera camera, float aspect, float seconds) {
    ArgumentNullException.ThrowIfNull(camera);
    // The village opens with the light of the rain, if it rains.
    _rain = _time == 0 ? GetClouds() : Easing.Damp(_rain, GetClouds(), SKY_RATE, seconds);
    _time += seconds;
    Walker.Update(stick, camera, Village.Obstacles.AsSpan(), seconds);
    camera.Target = Vector3.Lerp(Target, camera.Target, MathF.Exp(-FOLLOW_RATE * seconds));
    _occlusion.Update(camera, aspect, Walker.Feet, seconds);
    Effects.Update(camera, aspect, seconds);
  }

  /// <summary>Adds the village to a frame, which the caller clears and gives a camera.</summary>
  public void Fill(RenderFrame frame, ICamera camera) {
    ArgumentNullException.ThrowIfNull(frame);
    ArgumentNullException.ThrowIfNull(camera);
    Daylight.Fill(frame, IsNight, _rain, _time);
    Place(frame, Model.Grass, Matrix4x4.Identity, Vector4.One);
    Place(frame, Model.Street, Matrix4x4.Identity, Vector4.One);
    for (var index = 0; index < Village.Buildings.Length; index++)
      AddBuilding(frame, Village.Buildings[index], HasTransparency ? _occlusion.GetOpacity(index) : 1);

    foreach (var prop in Village.Props) AddProp(frame, prop);

    AddPerson(frame, camera, Person.Walker, Walker.Feet, Walker.Facing);
    for (var index = 0; index < Village.Villagers.Length; index++) {
      var (place, facing) = Village.Villagers[index];
      AddPerson(frame, camera, Person.FirstVillager + index, new Vector3(place.X, 0, place.Y), facing);
    }

    foreach (var plant in Garden.Plants) AddPlant(frame, camera, plant);

    AddFlame(frame, camera);
    Effects.Fill(frame, _images[Pictures.EFFECTS]);
    Image.Fill(frame, Looks.Get(IsNight, _rain), camera.Distance);
  }

  /// <summary>Gives a frame what the renderer can prepare before any effect of the image is turned on.</summary>
  public void FillToPrepare(RenderFrame frame, ICamera camera) {
    ArgumentNullException.ThrowIfNull(camera);
    Image.FillToPrepare(frame, Looks.Get(IsNight, _rain), camera.Distance);
  }

  private float GetClouds()
    => Effects.IsRaining ? 1 : 0;

  /// <summary>Adds the fire, which has no light but its own.</summary>
  private void AddFlame(RenderFrame frame, ICamera camera)
    => frame.AddBillboard(new Billboard(new Vector3(Village.Fire.X, WOOD, Village.Fire.Y),
      Pictures.GetSize(Pictures.FlamePixels, camera.Direction), Vector4.One) {
      Facing = BillboardFacing.Upright, Pivot = new Vector2(0.5f, 0), Image = _images[Pictures.FLAME],
      Source = Pictures.Flame.Sample(_time), Cutoff = CUTOFF, Emission = 0.4f
    });

  private void AddBuilding(RenderFrame frame, Building building, float opacity) {
    Place(frame, building.Model, Matrix4x4.CreateTranslation(building.Place), Vector4.One with { W = opacity });
    if (!building.IsHouse) { return; }

    if (IsNight) { Daylight.AddHouse(frame, building.Place, opacity); }

    if (!HasTransparency) { return; }

    var color = IsNight ? _nightGlass : _dayGlass;
    // The glass vanishes with the house: what is left of each one is the same part.
    color.W *= opacity;
    foreach (var pane in _panes)
      if (pane.House == building.Model) {
        frame.AddBillboard(new Billboard(building.Place + pane.Place, pane.Size, color) {
          Facing = BillboardFacing.Fixed, Orientation = pane.Turn, Lighting = BillboardLighting.Full,
          Emission = IsNight ? 0.8f * opacity : 0
        });
      }
  }

  private void AddProp(RenderFrame frame, Prop prop) {
    Place(frame, prop.Model,
      Matrix4x4.CreateRotationY(prop.Angle) * Matrix4x4.CreateTranslation(prop.Place.X, 0, prop.Place.Y),
      GetTint(prop.Model));
  }

  /// <summary>Returns the color of a model. By day, what shines is only a little brighter than what does not.</summary>
  private Vector4 GetTint(Model model)
    => model switch {
      Model.LampLight => IsNight ? new Vector4(1, 0.8f, 0.5f, 1) : new Vector4(0.42f, 0.42f, 0.4f, 1),
      Model.Crystal => IsNight ? new Vector4(0.5f, 0.42f, 0.8f, 1) : new Vector4(0.35f, 0.33f, 0.42f, 1),
      var _ => Vector4.One
    };

  private void AddPlant(RenderFrame frame, ICamera camera, Plant plant) {
    var source = Pictures.GetPlant(plant.Kind);
    AddStanding(frame, camera, new Vector3(plant.Place.X, 0, plant.Place.Y), Pictures.PlantPixels, Pictures.PLANTS,
      plant.IsMirrored ? Pictures.Mirror(source) : source, plant.Tone);
  }

  private void AddPerson(RenderFrame frame, ICamera camera, Person person, Vector3 feet, float facing) {
    var direction = Views.GetDirection(facing, camera.Yaw, _directions[(int)person]);
    _directions[(int)person] = direction;
    var (view, isMirrored) = Views.GetView(direction);
    var source = person is not Person.Walker ? Pictures.GetStand(person, view).Sample(_time)
      : Walker.IsWalking ? Pictures.GetWalk(view).Sample(Walker.Time)
      : Pictures.GetStand(person, view).Sample(Walker.Time);
    AddStanding(frame, camera, feet, Pictures.CharacterPixels, Pictures.GetFile(person),
      isMirrored ? Pictures.Mirror(source) : source, Vector4.One);
  }

  /// <summary>Adds a drawing that stands on the ground and turns to the camera.</summary>
  private void AddStanding(RenderFrame frame, ICamera camera, Vector3 place, Vector2 pixels, int file,
    RectangleF source, Vector4 color)
    => frame.AddBillboard(new Billboard(place, Pictures.GetSize(pixels, camera.Direction), color) {
      Facing = BillboardFacing.Upright, Pivot = new Vector2(0.5f, 0), Image = _images[file], Source = source,
      Cutoff = CUTOFF, CastsShadow = true, Lighting = BillboardLighting.Full
    });

  private void Place(RenderFrame frame, Model model, Matrix4x4 world, Vector4 tint)
    => frame.AddInstance(_models[(int)model], new MeshInstance(world, tint));
}
