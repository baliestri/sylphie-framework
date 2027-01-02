// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Hecate.Assets;
using Hecate.Engine;
using Hecate.Graphics;
using Hecate.Hosting;
using Hecate.Input;
using Hecate.UI;

namespace Prototype.Liquids;

/// <summary>Shows the liquids of each preset, and lets the player change the water.</summary>
internal sealed class LiquidsGame : Game {
  private const double WARMUP_SECONDS = 2;
  private const float STEP_SECONDS = 1 / 60f;
  private const float FADE_SPEED = 0.6f;
  private const float LAMP_EMISSION = 2;
  private const float LOW_ELEVATION = 0.33f; // In radians, as the next one.
  private const float LOW_FIELD_OF_VIEW = 0.6f;

  private readonly static LiquidLook[] _looks = Enum.GetValues<LiquidLook>();
  private readonly static LiquidPreset[] _presets = Enum.GetValues<LiquidPreset>();

  /// <summary>Receive the same commands, so going from one to the other keeps the turn and the zoom.</summary>
  private readonly ICamera[] _cameras = [
    new OrbitCamera(), new PerspectiveCamera(),
    new PerspectiveCamera { Elevation = LOW_ELEVATION, FieldOfView = LOW_FIELD_OF_VIEW }
  ];

  private readonly GameContext _context;
  private readonly Task<(MeshData Tank, RiverParts River)> _createShapes;
  private readonly RiverFlow _flow;
  private readonly WaterMix _mix;
  private readonly LiquidOptions _options;
  private readonly Task<Font> _readFont;
  private readonly SceneResolution _resolution;
  private readonly FrameStatistics _statistics = new();
  private Canvas? _canvas;
  private bool _hasPanel;
  private bool _isStopped;
  private int _look;
  private long _memory;
  private int _shown;
  private LiquidStage[] _stages = [];
  private double _time;
  private int _view;

  /// <summary>Starts to create the shapes and to read the font.</summary>
  /// <param name="context">What the host gives.</param>
  /// <param name="options">What was asked for on the command line.</param>
  public LiquidsGame(GameContext context, LiquidOptions options) {
    (_context, _options) = (context, options);
    _context.Loading.Steps = 8;
    _createShapes = _context.Loading.Begin(()
      => (Shapes.CreateSurface(LiquidStage.TANK_SIDE), RiverShapes.CreateWater()));
    _readFont = _context.Loading.Begin(ShowcaseFont.Load);
    _flow = new RiverFlow(options.Speed, options.Shift);
    _mix = new WaterMix(options.CreateWater(), options.Speed);
    _look = Array.IndexOf(_looks, options.Look);
    _shown = Array.IndexOf(_presets, options.Preset);
    _view = (int)options.View;
    _resolution = SceneResolution.FromScale(options.Resolution);
    // Neither a capture nor a measure has the panel.
    _hasPanel = options is { Capture: null, BenchmarkSeconds: null };
    foreach (var camera in _cameras) {
      camera.Turn(options.Turns);
      camera.Zoom(options.Zoom);
      camera.Update(options.Turns * OrbitCamera.TURN_SECONDS + 2); // Enough to finish the turns and the zoom.
    }
  }

  /// <inheritdoc />
  public override void Load() {
    _stages = CreateStages();
    _canvas = new Canvas(_context.Loading.Wait(_readFont));
    _context.SetOverlayImage(_canvas.Font.Data.Image);
    var size = new Vector2(_options.Width, _options.Height);
    var frame = new RenderFrame();
    if (_options.Capture is { } path) {
      // The spray depends on what came before, so the time advances as it would in the window.
      for (var step = 1; step <= _options.CaptureMilliseconds * 60L / 1000; step++)
        _stages[_shown].Update(STEP_SECONDS);

      _time = _options.CaptureMilliseconds / 1000d;
      Fill(frame, size);
      _context.Capture(frame, _options.Width, _options.Height, path);
      _context.Exit();
      return;
    }

    // Each way of drawing the liquids that the keys can reach, so that none of them stops the image for a moment.
    foreach (var effects in Enum.GetValues<LiquidEffects>()) {
      foreach (var stage in _stages) stage.Effects = effects;

      frame.Clear();
      Fill(frame, size);
      _context.Graphics.Prepare(frame, hasLiquids: true);
      _context.Loading.Step();
    }

    foreach (var stage in _stages) stage.Effects = _options.Effects;

    Console.WriteLine(
      $"1 to 4: {string.Join(", ", _presets).ToLowerInvariant()}. N: day and night. K: change the camera. " +
      "R: calm, windy, or turbulent water. Up, Down: choose a value of the water. Left, Right: change it. " +
      "H: hide the values. L: liquids. F: effects. C: dark corners. O, P: opacity. Q, E: turn. Wheel: zoom. " +
      "G: stop the river, and let it run again. Space: stop the time. Escape: close.");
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

    for (var index = 0; index < _presets.Length; index++)
      if (input.WasPressed(Key.Digit1 + index)) { _shown = index; }

    if (input.WasPressed(Key.Space)) { _isStopped = !_isStopped; }

    if (input.WasPressed(Key.K)) { _view = (_view + 1) % _cameras.Length; }

    if (input.WasPressed(Key.G)) { _flow.IsStopped = !_flow.IsStopped; }

    if (input.WasPressed(Key.H)) { _hasPanel = !_hasPanel; }

    ChangeWater();
    ChangeStages(time.Seconds);
    var turn = GetPress(Key.Q, Key.E);
    foreach (var camera in _cameras) {
      camera.Turn(turn);
      camera.Zoom(input.Wheel);
      camera.Update(time.Seconds);
    }

    if (_isStopped) { return; }

    _time += time.Seconds;
    foreach (var stage in _stages) stage.Update(time.Seconds);
  }

  /// <inheritdoc />
  public override void Draw(RenderFrame frame, in FrameView view) {
    _memory = GC.GetAllocatedBytesForCurrentThread();
    Fill(frame, view.Size);
  }

  /// <summary>Counts the previous frame, which ends here. Returns whether there is nothing else to measure.</summary>
  private bool HasMeasured(in GameTime time) {
    if (_options.BenchmarkSeconds is not { } duration) { return false; }

    var measured = time.Total.TotalSeconds - WARMUP_SECONDS;
    if (measured > 0) { _statistics.Add(time.Elapsed, GC.GetAllocatedBytesForCurrentThread() - _memory); }

    if (measured < duration) { return false; }

    Console.WriteLine(_statistics);
    return true;
  }

  private LiquidStage[] CreateStages() {
    var graphics = _context.Graphics;
    var (tank, river) = _context.Loading.Wait(_createShapes);
    var meshes = new StageMeshes(graphics.AddMesh(Shapes.CreateGround()), graphics.AddMesh(Shapes.CreateSurface(1)),
      graphics.AddMesh(Shapes.CreateBox()), graphics.AddMesh(Shapes.CreateSurface(LiquidStage.POND_SIDE)),
      graphics.AddMesh(tank), graphics.AddMesh(tank, graphics.AddImage(Shapes.CreateCrust(), ImageFilter.Nearest)),
      graphics.AddMesh(Shapes.CreateBox(LAMP_EMISSION)), graphics.AddMesh(RiverShapes.CreateGround()),
      graphics.AddMesh(river.Slope), graphics.AddMesh(river.Fall), graphics.AddMesh(river.Pool));
    _context.Loading.Step();
    var images = new StageImages(graphics.AddImage(Shapes.CreateBird(), ImageFilter.Nearest),
      graphics.AddImage(Shapes.CreateReeds(), ImageFilter.Nearest), graphics.AddImage(Shapes.CreatePuff()));
    _context.Loading.Step();
    return [
      .. _presets.Select(preset => new LiquidStage(meshes, images, preset) {
        HasLiquids = _options.HasLiquids, HasOcclusion = _options.HasOcclusion, Opacity = _options.Opacity,
        Water = _options.CreateWater(), Light = _options.Light, Effects = _options.Effects,
        Flow = _flow
      })
    ];
  }

  private void ChangeWater() {
    if (_context.Input.WasPressed(Key.R)) { _mix.Show(_looks[_look = (_look + 1) % _looks.Length]); }

    if (GetPress(Key.Up, Key.Down) is var step and not 0) { _mix.Choose(step); }

    if (GetPress(Key.Left, Key.Right) is var direction and not 0) { _mix.Change(direction); }
  }

  private void ChangeStages(float seconds) {
    var input = _context.Input;
    _flow.Speed = _mix.Speed;
    var fade = ((input.IsDown(Key.P) ? 1 : 0) - (input.IsDown(Key.O) ? 1 : 0)) * FADE_SPEED * seconds;
    foreach (var stage in _stages) {
      stage.Opacity = Math.Clamp(stage.Opacity + fade, 0, 1);
      stage.Water = _mix.Water;
      if (input.WasPressed(Key.N)) {
        stage.Light = stage.Light is LiquidLight.Day ? LiquidLight.Night : LiquidLight.Day;
      }

      if (input.WasPressed(Key.L)) { stage.HasLiquids = !stage.HasLiquids; }

      if (input.WasPressed(Key.C)) { stage.HasOcclusion = !stage.HasOcclusion; }

      if (input.WasPressed(Key.F)) { stage.Effects = (LiquidEffects)(((int)stage.Effects + 1) % 4); }
    }
  }

  private int GetPress(Key negative, Key positive)
    => (_context.Input.WasPressed(positive) ? 1 : 0) - (_context.Input.WasPressed(negative) ? 1 : 0);

  private void Fill(RenderFrame frame, Vector2 size) {
    var camera = _cameras[_view];
    frame.Resolution = _resolution;
    frame.View = camera.View;
    frame.Projection = camera.GetProjection(size.X / size.Y);
    _stages[_shown].Fill(frame, camera, _time);
    if (!_hasPanel) { return; }

    _canvas!.Begin(size);
    WaterPanel.Draw(_canvas, _mix.Lines);
    CanvasExtractor.Extract(_canvas, frame);
  }
}
