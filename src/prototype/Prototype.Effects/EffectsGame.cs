// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Hecate.Assets;
using Hecate.Engine;
using Hecate.Graphics;
using Hecate.Hosting;
using Hecate.Input;
using Hecate.UI;

namespace Prototype.Effects;

/// <summary>Shows a scene for each effect of the image, and turns the effects on and off.</summary>
internal sealed class EffectsGame : Game {
  private const float MOVE_SPEED = 10; // Meters per second.
  private const float AIR_SPEED = 2; // Also meters per second.
  private const double WARMUP_SECONDS = 2;

  private readonly GameContext _context;
  private readonly Task<MeshData[]> _createShapes;
  private readonly EffectOptions _options;
  private readonly Task<Font> _readFont;
  private readonly FrameStatistics _statistics = new();
  private ICamera[] _cameras;
  private Canvas? _canvas;
  private bool _hasDrawnNewScene;
  private bool _isNewScene;
  private EffectMix _mix;
  private SceneResolution _resolution;
  private int _seen;
  private ImageEffect _shown;
  private EffectStage? _stage;
  private TableCycle? _table;
  private (string Name, ColorTableId Table)[] _tables = [];

  /// <summary>Starts to create the shapes and to read the font.</summary>
  /// <param name="context">What the host gives.</param>
  /// <param name="options">What was asked for on the command line.</param>
  public EffectsGame(GameContext context, EffectOptions options) {
    (_context, _options, _shown, _resolution) = (context, options, options.Preset, options.Resolution);
    _context.Loading.Steps = 5;
    _createShapes = _context.Loading.Begin(() => Shapes.CreateAll().ToArray());
    _readFont = _context.Loading.Begin(ShowcaseFont.Load);
    _cameras = CreateCameras(options.Zoom);
    _seen = options.HasPerspective ? 1 : 0;
    foreach (var camera in _cameras) {
      camera.Turn(options.Turns);
      camera.Update(options.Turns * OrbitCamera.TURN_SECONDS + 2); // Enough to finish the turns and the zoom.
    }

    _mix = new EffectMix(_shown, _cameras[_seen].Distance, options.AmbientOcclusion, options.Bloom, options.Fog,
      options.DepthOfField, options.ColorGrading, options.Air) { Shape = options.Shape };
  }

  /// <inheritdoc />
  public override void Load() {
    var graphics = _context.Graphics;
    var shapes = _context.Loading.Wait(_createShapes);
    _stage = new EffectStage([.. shapes.Select(graphics.AddMesh)], graphics.AddImage(Pictures.CreateScene()));
    _context.Loading.Step();
    _tables = LoadTables();
    _table = new TableCycle(_tables, _options.Table);
    _context.Loading.Step();
    _canvas = new Canvas(_context.Loading.Wait(_readFont));
    _context.SetOverlayImage(_canvas.Font.Data.Image);
    var frame = new RenderFrame();
    if (_options.Capture is { } path) {
      Fill(frame, new Vector2(_options.Width, _options.Height));
      _context.Capture(frame, _options.Width, _options.Height, path);
      _context.Exit();
      return;
    }

    Console.WriteLine("1 to 6: scenes of occlusion, bloom, fog, focus, colors, and air. " +
                      "O, B, F, D, G, L: turn each effect on and off. " +
                      "Z, X: make the effect of the scene weaker and stronger. R: change the resolution. " +
                      "T: go to the next color table. H: change the shape of the blur. C, V: lower and raise the air. " +
                      "S, P: turn the sun and the lanterns of its scene on and off. " +
                      "Arrows: move. Q, E: turn. Wheel: zoom. K: change the camera. Escape: close.");
    // So that no key that turns an effect on makes a frame late, while nothing moves yet. Going to another scene
    // releases what that scene does not use, and its keys then take the time to create it again.
    Fill(frame, _context.Size);
    _mix.FillToPrepare(frame);
    graphics.Prepare(frame);
    _context.Loading.Step();
    if (_options.BenchmarkSeconds is not null) { _context.SetVerticalSync(false); }
  }

  /// <inheritdoc />
  public override void Update(in GameTime time) {
    if (_hasDrawnNewScene) {
      // What the effects of the scene before needed, which can take a while to be used again.
      _context.Graphics.ReleaseUnusedTextures();
      _hasDrawnNewScene = false;
    }

    if (_context.Input.WasPressed(Key.Escape) ||
        HasMeasured(time)) {
      _context.Exit();
      return;
    }

    ChangeScene();
    ChangeEffects(time.Seconds);
    MoveCameras(time.Seconds);
  }

  /// <inheritdoc />
  public override void Draw(RenderFrame frame, in FrameView view) {
    Fill(frame, view.Size);
    (_hasDrawnNewScene, _isNewScene) = (_isNewScene, false);
  }

  /// <summary>Counts the previous frame. Returns whether there is nothing else to measure.</summary>
  private bool HasMeasured(in GameTime time) {
    if (_options.BenchmarkSeconds is not { } duration) { return false; }

    var measured = time.Total.TotalSeconds - WARMUP_SECONDS;
    if (measured > 0) { _statistics.Add(time.Elapsed); }

    if (measured < duration) { return false; }

    _statistics.Last = _context.Statistics;
    var size = _context.Size;
    var (width, height) = _resolution.GetSize((int)size.X, (int)size.Y);
    Console.WriteLine($"scene={width}x{height} {_statistics}");
    return true;
  }

  private void ChangeScene() {
    foreach (var effect in Enum.GetValues<ImageEffect>())
      if (_context.Input.WasPressed(Key.Digit1 + (int)effect)) {
        _shown = effect;
        _cameras = CreateCameras(0);
        _mix = new EffectMix(_shown, _cameras[_seen].Distance);
        _table = new TableCycle(_tables);
        _isNewScene = true;
      }
  }

  private void ChangeEffects(float seconds) {
    var input = _context.Input;
    if (input.WasPressed(Key.O)) { _mix.Toggle(ImageEffect.Occlusion); }

    if (input.WasPressed(Key.B)) { _mix.Toggle(ImageEffect.Bloom); }

    if (input.WasPressed(Key.F)) { _mix.Toggle(ImageEffect.Fog); }

    if (input.WasPressed(Key.D)) { _mix.Toggle(ImageEffect.DepthOfField); }

    if (input.WasPressed(Key.H)) { _mix.Shape = ShapePanel.GetNext(_mix.Shape); }

    if (input.WasPressed(Key.G)) { _mix.Toggle(ImageEffect.ColorGrading); }

    if (input.WasPressed(Key.T)) { _table!.Advance(); }

    if (input.WasPressed(Key.L)) { _mix.Toggle(ImageEffect.Air); }

    if (input.WasPressed(Key.S)) { _stage!.HasSun = !_stage.HasSun; }

    if (input.WasPressed(Key.P)) { _stage!.HasLanterns = !_stage.HasLanterns; }

    if (input.WasPressed(Key.R)) { _resolution = ResolutionPanel.GetNext(_resolution); }

    _mix.Strengthen(_shown, GetAxis(Key.Z, Key.X) * seconds);
    _table!.Update(seconds);
    _mix.RaiseAir(GetAxis(Key.C, Key.V) * AIR_SPEED * seconds);
  }

  private void MoveCameras(float seconds) {
    var input = _context.Input;
    if (input.WasPressed(Key.K)) { _seen = (_seen + 1) % _cameras.Length; }

    var turn = (input.WasPressed(Key.E) ? 1 : 0) - (input.WasPressed(Key.Q) ? 1 : 0);
    foreach (var camera in _cameras) {
      camera.Turn(turn);
      var away = Vector3.Cross(Vector3.UnitY, camera.Right);
      camera.Target += (camera.Right * GetAxis(Key.Left, Key.Right) + away * GetAxis(Key.Down, Key.Up)) *
                       (MOVE_SPEED * seconds);
      camera.Zoom(input.Wheel);
      camera.Update(seconds);
    }
  }

  /// <summary>Sends the tables of the showcase, and then the files of the command line.</summary>
  private (string Name, ColorTableId Table)[] LoadTables() {
    string?[] asked = [_options.Table?.First, _options.Table?.Second];
    return [
      .. Looks.Names.Select(name => (name, _context.Graphics.AddColorTable(Looks.Create(name)))),
      .. asked.OfType<string>().Except(Looks.Names, StringComparer.Ordinal).Select(file
        => (file, _context.Graphics.AddColorTable(ColorTableLoader.Load(file))))
    ];
  }

  /// <summary>
  ///   Both cameras receive the same commands, so going from one to the other keeps the turn, the zoom, and the place.
  /// </summary>
  private ICamera[] CreateCameras(float zoom) {
    var target = new Vector3(0, 1, 0);
    ICamera[] created = [new OrbitCamera { Target = target }, new PerspectiveCamera { Target = target }];
    foreach (var camera in created) {
      camera.Zoom(EffectStage.GetDefaultZoom(_shown) + zoom);
      camera.Update(2);
    }

    return created;
  }

  private void Fill(RenderFrame frame, Vector2 size) {
    var camera = _cameras[_seen];
    _mix.Follow(camera.Distance);
    frame.View = camera.View;
    frame.Projection = camera.GetProjection(size.X / size.Y);
    _stage!.Fill(frame, _shown);
    _mix.Fill(frame);
    frame.ColorLookup = _table!.GetLookup();
    frame.Resolution = _resolution;
    _canvas!.Begin(size);
    Markers.Draw(_canvas, _mix);
    TextPanel.Draw(_canvas, [
      .. ResolutionPanel.Describe(_resolution, (int)size.X, (int)size.Y),
      .. _mix.IsOn(ImageEffect.DepthOfField) ? ShapePanel.Describe(_mix.Shape) : [], .. _table.Describe()
    ]);
    CanvasExtractor.Extract(_canvas, frame);
  }

  private float GetAxis(Key negative, Key positive)
    => (_context.Input.IsDown(positive) ? 1 : 0) - (_context.Input.IsDown(negative) ? 1 : 0);
}
