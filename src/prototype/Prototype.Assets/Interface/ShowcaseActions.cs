// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Collections.Immutable;
using Hecate.Input;
using Hecate.UI;
using Prototype.Assets.Scenes;

namespace Prototype.Assets.Interface;

/// <summary>What the player can do.</summary>
internal static class ShowcaseActions {
  /// <summary>Meters of zoom in each second, with the stick at its end.</summary>
  private const float ZOOM_SPEED = 8;

  private readonly static ActionMap _map = new("Showcase");

  /// <summary>Brings the camera closer, or takes it away.</summary>
  public readonly static AxisAction Zoom =
    _map.Axis("Zoom", AxisBinding.Wheel, AxisBinding.Gamepad(GamepadAxis.RightY, ZOOM_SPEED));

  /// <summary>Turns the camera to one side.</summary>
  public readonly static ButtonAction TurnLeft = _map.Button("TurnLeft", Key.Q, GamepadButton.LeftShoulder);

  /// <summary>Turns the camera to the other side.</summary>
  public readonly static ButtonAction TurnRight = _map.Button("TurnRight", Key.E, GamepadButton.RightShoulder);

  /// <summary>Closes the showcase while the panel does not have the focus. With it, the key arrives through the panel.</summary>
  public readonly static ButtonAction Quit = _map.Button("Quit", Key.Escape);

  /// <summary>Loads each scene, in the order of <see cref="SceneDetails.All" />.</summary>
  public readonly static ImmutableArray<ButtonAction> Scenes =
    [_map.Button("FirstScene", Key.Digit1), _map.Button("SecondScene", Key.Digit2)];

  /// <summary>Returns the input of the player, with the actions already active.</summary>
  public static PlayerInput CreatePlayer(InputState state) {
    var player = new PlayerInput(state, _map, InterfaceActions.Map);
    player.Activate(_map);
    return player;
  }
}
