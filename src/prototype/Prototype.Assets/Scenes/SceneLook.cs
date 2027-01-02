// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Hecate.Engine;
using Hecate.Graphics;

namespace Prototype.Assets.Scenes;

/// <summary>The camera and the light of a scene, which are not in its model.</summary>
internal sealed record SceneLook {
  /// <summary>Point at the center of the screen.</summary>
  public required Vector3 Target { get; init; }

  /// <summary>Meters from the bottom to the top of the screen.</summary>
  public required float Height { get; init; }

  /// <summary>Degrees around the target, and over the ground.</summary>
  public required Vector2 Angles { get; init; }

  public required Vector3 SunDirection { get; init; }
  public required Vector3 SunColor { get; init; }
  public required Vector3 AmbientSky { get; init; }
  public required Vector3 AmbientGround { get; init; }
  public required ColorGrading Colors { get; init; }

  public OrbitCamera CreateCamera()
    => new() {
      Target = Target, StartingHeight = Height, StartingYaw = float.DegreesToRadians(Angles.X),
      Elevation = float.DegreesToRadians(Angles.Y)
    };

  /// <summary>Gives a frame the light.</summary>
  public void Apply(RenderFrame frame) {
    (frame.SunDirection, frame.SunColor) = (SunDirection, SunColor);
    (frame.AmbientSky, frame.AmbientGround) = (AmbientSky, AmbientGround);
    frame.ColorGrading = Colors;
  }
}
