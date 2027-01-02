// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Hecate.Assets;
using Hecate.Engine;
using Hecate.Graphics;
using Hecate.Hosting;
using Hecate.Input;

namespace Prototype.Lighting;

/// <summary>Shows the shapes in the light of each preset.</summary>
internal sealed class LightingGame : Game {
  private const float MOVE_SPEED = 10; // Meters per second.
  private const double WARMUP_SECONDS = 2;

  private readonly OrbitCamera _camera;
  private readonly GameContext _context;
  private readonly Task<MeshData[]> _createShapes;
  private readonly LightingOptions _options;
  private readonly FrameStatistics _statistics = new();
  private bool _isStopped;
  private LightPreset _preset;
  private LightingScene? _scene;
  private float _time;

  /// <summary>Starts to create the shapes.</summary>
  /// <param name="context">What the host gives.</param>
  /// <param name="options">What was asked for on the command line.</param>
  public LightingGame(GameContext context, LightingOptions options) {
    (_context, _options, _preset) = (context, options, options.Preset);
    _context.Loading.Steps = 2;
    _createShapes = _context.Loading.Begin(() => LightingScene.CreateMeshes().ToArray());
    _camera = new OrbitCamera { Target = new Vector3(options.Target.X, 1, options.Target.Y) };
    _camera.Zoom(options.Zoom);
    _camera.Turn(options.Turns);
    _camera.Update(options.Turns * OrbitCamera.TURN_SECONDS + 2); // Enough to finish the turns and the zoom.
  }

  /// <inheritdoc />
  public override void Load() {
    var shapes = _context.Loading.Wait(_createShapes);
    _scene = new LightingScene([.. shapes.Select(_context.Graphics.AddMesh)]) {
      LampCount = _options.Lamps, Opacity = _options.Opacity
    };
    _context.Loading.Step();
    if (_options.Capture is { } path) {
      _time = _options.CaptureMilliseconds / 1000f;
      var frame = new RenderFrame();
      Fill(frame, _options.Width / (float)_options.Height);
      _context.Capture(frame, _options.Width, _options.Height, path);
      _context.Exit();
      return;
    }

    Console.WriteLine(
      "1, 2, 3, 4, 5, 6: day, dusk, night, wide, lamps, fade. Arrows: move. Q, E: turn. Wheel: zoom. " +
      "Space: stop the time. Escape: close.");
    if (_options.BenchmarkSeconds is not null) { _context.SetVerticalSync(false); }
  }

  /// <inheritdoc />
  public override void Update(in GameTime time) {
    var input = _context.Input;
    if (input.WasPressed(Key.Escape) ||
        HasMeasured(time)) {
      _context.Exit();
      return;
    }

    foreach (var preset in Enum.GetValues<LightPreset>())
      if (input.WasPressed(Key.Digit1 + (int)preset)) { _preset = preset; }

    if (input.WasPressed(Key.Space)) { _isStopped = !_isStopped; }

    if (input.WasPressed(Key.Q)) { _camera.Turn(-1); }

    if (input.WasPressed(Key.E)) { _camera.Turn(1); }

    var move = new Vector2(GetAxis(Key.Left, Key.Right), GetAxis(Key.Down, Key.Up));
    _camera.Target = LightingScene.Move(_camera.Target, _camera.Right, move * MOVE_SPEED * time.Seconds);
    _camera.Zoom(input.Wheel);
    _camera.Update(time.Seconds);
    if (!_isStopped) { _time += time.Seconds; }

    float GetAxis(Key negative, Key positive) {
      return (input.IsDown(positive) ? 1 : 0) - (input.IsDown(negative) ? 1 : 0);
    }
  }

  /// <inheritdoc />
  public override void Draw(RenderFrame frame, in FrameView view)
    => Fill(frame, view.Aspect);

  /// <summary>Counts the previous frame. Returns whether there is nothing else to measure.</summary>
  private bool HasMeasured(in GameTime time) {
    if (_options.BenchmarkSeconds is not { } duration) { return false; }

    var measured = time.Total.TotalSeconds - WARMUP_SECONDS;
    if (measured > 0) { _statistics.Add(time.Elapsed); }

    if (measured < duration) { return false; }

    Console.WriteLine(_statistics);
    return true;
  }

  private void Fill(RenderFrame frame, float aspect) {
    frame.View = _camera.View;
    frame.Projection = _camera.GetProjection(aspect);
    frame.Air = _options.Air;
    _scene!.Fill(frame, _preset, _time);
  }
}
