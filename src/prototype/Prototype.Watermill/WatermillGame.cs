// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Assets;
using Hecate.Graphics;
using Hecate.Hosting;
using Hecate.Input;

namespace Prototype.Watermill;

/// <summary>Shows the mill, and turns each part of the image on and off.</summary>
internal sealed class WatermillGame : Game {
  /// <summary>The keys that turn each effect on and off.</summary>
  private readonly static (Key Key, string Effect)[] _keys = [
    (Key.Digit1, "occlusion"), (Key.Digit2, "bloom"), (Key.Digit3, "fog"), (Key.Digit4, "air"), (Key.Digit5, "focus"),
    (Key.Digit6, "colors")
  ];

  private readonly Task<MeshData> _buildCanopy;
  private readonly GameContext _context;
  private readonly Task<ModelData> _readModel;
  private readonly CameraRig _rig;
  private Options _options;
  private Stage? _stage;
  private float _time;

  /// <summary>Starts to read the model and to place the leaves.</summary>
  /// <param name="context">What the host gives.</param>
  /// <param name="options">What was asked for on the command line.</param>
  public WatermillGame(GameContext context, Options options) {
    (_context, _options, _rig) = (context, options, new CameraRig(options));
    _context.Loading.Steps = 3;
    _readModel = _context.Loading.Begin(Stage.LoadModel);
    var sun = options.SunDirection;
    _buildCanopy = _context.Loading.Begin(() => Canopy.Build(sun));
  }

  /// <inheritdoc />
  public override void Load() {
    var model = _context.Loading.Wait(_readModel);
    var canopy = _context.Loading.Wait(_buildCanopy);
    _stage = new Stage(_context.Graphics, _options, model, canopy);
    _context.Loading.Step();
    if (_options.Capture is { } path) {
      _time = _options.Time;
      var frame = new RenderFrame();
      Fill(frame, _options.Width / (float)_options.Height);
      _context.Capture(frame, _options.Width, _options.Height, path);
      _context.Exit();
      return;
    }

    Console.WriteLine(
      "Left, Right: move the camera. Wheel: zoom. 1 to 6: occlusion, bloom, fog, air, focus, colors. C: camera. " +
      "T: trees. M: dust. R: water. Escape: close.");
  }

  /// <inheritdoc />
  public override void Update(in GameTime time) {
    var input = _context.Input;
    if (input.WasPressed(Key.Escape)) {
      _context.Exit();
      return;
    }

    foreach (var (key, effect) in _keys)
      if (input.WasPressed(key)) {
        _options = _options with {
          Effects = _options.Effects.Contains(effect) ? _options.Effects.Remove(effect) : _options.Effects.Add(effect)
        };
      }

    if (input.WasPressed(Key.C)) { _options = _options with { HasPerspective = !_options.HasPerspective }; }

    if (input.WasPressed(Key.T)) { _options = _options with { HasCanopy = !_options.HasCanopy }; }

    if (input.WasPressed(Key.M)) { _options = _options with { HasMotes = !_options.HasMotes }; }

    if (input.WasPressed(Key.R)) { _options = _options with { HasWater = !_options.HasWater }; }

    _rig.Move((input.IsDown(Key.Right) ? 1 : 0) - (input.IsDown(Key.Left) ? 1 : 0), input.Wheel, time.Seconds);
    _time = (float)time.Total.TotalSeconds;
  }

  /// <inheritdoc />
  public override void Draw(RenderFrame frame, in FrameView view)
    => Fill(frame, view.Aspect);

  private void Fill(RenderFrame frame, float aspect) {
    var camera = _rig.Get(_options.HasPerspective);
    _options.Apply(frame, camera, aspect);
    _stage!.Fill(frame, _options, camera, _time);
  }
}
