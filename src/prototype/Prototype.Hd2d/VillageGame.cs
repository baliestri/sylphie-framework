// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Diagnostics;
using System.Numerics;
using Hecate.Assets;
using Hecate.Engine;
using Hecate.Graphics;
using Hecate.Hosting;
using Hecate.Input;
using Hecate.UI;
using FontAtlas = Hecate.UI.Atlas;

namespace Prototype.Hd2d;

/// <summary>Shows the village, where the player walks.</summary>
internal sealed class VillageGame : Game {
  private const float STEP_SECONDS = 1 / 60f; // Of a capture.
  private const double WARMUP_SECONDS = 2; // Of a benchmark.

  private readonly GameContext _context;
  private readonly Measurements? _measurements;
  private readonly VillageOptions _options;
  private readonly PlayerInput _player;
  private readonly Task<FontAtlas> _readFonts;
  private readonly Task<ModelData> _readModel;
  private readonly Task<ImageData[]> _readPictures;
  private readonly Readings _readings = new();
  private Canvas? _canvas;
  private FontAtlas? _fonts;
  private FrameSample? _last;
  private long _memory;
  private VillagePanel? _panel;
  private VillageStage? _stage;
  private long _start;

  /// <summary>Starts to read the files.</summary>
  /// <param name="context">What the host gives.</param>
  /// <param name="options">What was asked for on the command line.</param>
  /// <param name="drawn">Letters and images already drawn for the window, or null to read and draw them.</param>
  public VillageGame(GameContext context, VillageOptions options, FontAtlas? drawn = null) {
    (_context, _options) = (context, options);
    _context.Loading.Steps = 7;
    _readPictures = _context.Loading.Begin(() => Pictures.Files
      .Select(file => ImageLoader.Load(Path.Combine(AppContext.BaseDirectory, file))).ToArray());
    _readModel = _context.Loading.Begin(() => ModelLoader.Load(Path.Combine(AppContext.BaseDirectory, Models.FILE)));
    _readFonts = _context.Loading.Begin(() => drawn ?? ShowcaseTheme.CreateAtlas());
    _player = ShowcaseActions.CreatePlayer(context.Input);
    Choices = new Choices(options);
    _measurements = options.BenchmarkSeconds is null ? null : new Measurements();
    Camera = new VillageCamera { HasPerspective = options.HasPerspective };
  }

  /// <summary>Whether the interface moves.</summary>
  internal bool IsAnimated { private get; init; } = true;

  /// <summary>Whether the panel shows what each frame takes, which is never the same twice.</summary>
  internal bool ShowsReadings { private get; init; } = true;

  /// <summary>The camera that follows the player.</summary>
  internal VillageCamera Camera { get; }

  /// <summary>What the player chose.</summary>
  internal Choices Choices { get; }

  /// <summary>The panel, after the loading.</summary>
  internal VillagePanel Panel => _panel!;

  /// <summary>The village, after the loading.</summary>
  internal VillageStage Stage => _stage!;

  /// <inheritdoc />
  public override void Load() {
    var stage = _stage = CreateStage();
    Camera.Target = stage.Target;
    Camera.Turn(_options.Turns);
    Camera.Zoom(_options.Zoom);
    var fonts = _fonts = _context.Loading.Wait(_readFonts);
    _canvas = new Canvas(fonts);
    _panel = new VillagePanel(fonts, _player, Choices, _readings, _context.GetLabel,
      _options.BenchmarkSeconds is null ? _options.Panel : null) {
      IsAnimated = IsAnimated
    };
    var frame = new RenderFrame();
    if (_options.Capture is { } path) {
      var target = new Vector2(_options.Width, _options.Height);
      Begin(stage, target);
      // The second frame has the focus that the first one gave.
      for (var step = 0; step < 2; step++) UpdatePanel(target, 1);

      Fill(frame, target);
      _context.Capture(frame, _options.Width, _options.Height, path);
      _context.Exit();
      return;
    }

    // With everything, so that no effect stops the village for a moment when it is turned on.
    var size = _context.Size;
    Choices.Apply(stage, Camera);
    frame.Projection = Camera.GetProjection(size.X / size.Y);
    stage.FillToPrepare(frame, Camera);
    _context.Graphics.Prepare(frame);
    _context.Loading.Step();
    _context.Loading.Wait(_context.Loading.Begin(() => fonts.Update(size.Y, 0)));
    _context.SetOverlayImage(fonts.Image);
    if (_measurements is not null) {
      Begin(stage, size);
      _context.SetVerticalSync(false);
    }

    Console.WriteLine("W, A, S, D: walk. Q, E: turn. Wheel: zoom. F1: panel. L: day or night. R: rain. " +
                      "K: camera. Space: stop the time. Escape: close.");
  }

  /// <inheritdoc />
  public override void Update(in GameTime time) {
    _start = Stopwatch.GetTimestamp();
    if (HasMeasured(time)) {
      _context.Exit();
      return;
    }

    var size = _context.Size;
    _player.Update(time.Seconds);
    UpdatePanel(size, time.Seconds);
    if (_panel!.IsQuitting) {
      _context.Exit();
      return;
    }

    // Nobody changes what is measured.
    var isPlayed = _measurements is null;
    if (isPlayed) { Choices.Respond(_player, Camera, _panel.IsPointerOver); }

    Choices.Apply(_stage!, Camera);
    Camera.Update(time.Seconds);
    if (!Choices.IsStopped.Value) {
      _stage!.Update(isPlayed ? _player.Read(ShowcaseActions.Walk) : Vector2.Zero, Camera, size.X / size.Y,
        time.Seconds);
    }
  }

  /// <inheritdoc />
  public override void Draw(RenderFrame frame, in FrameView view) {
    Fill(frame, view.Size);
    _last = new FrameSample {
      Preparation = Stopwatch.GetElapsedTime(_start), Alive = _stage!.Effects.AliveCount
    };
  }

  /// <summary>Counts the previous frame, which ends here. Returns whether there is nothing else to measure.</summary>
  private bool HasMeasured(in GameTime time) {
    var allocated = GC.GetAllocatedBytesForCurrentThread();
    var total = allocated - _memory;
    _memory = allocated;
    if (_last is not { } sample) { return false; }

    var statistics = _context.Statistics;
    sample = sample with {
      Frame = time.Elapsed, Allocated = total, Preparation = sample.Preparation + statistics.Recording,
      Statistics = statistics
    };
    if (ShowsReadings && _panel!.IsVisible) { _readings.Add(sample); }

    var measured = time.Total.TotalSeconds - WARMUP_SECONDS;
    if (measured > 0) { _measurements?.Add(sample); }

    if (!(measured >= _options.BenchmarkSeconds)) { return false; }

    Console.WriteLine(_measurements);
    return true;
  }

  private VillageStage CreateStage() {
    var graphics = _context.Graphics;
    var pictures = _context.Loading.Wait(_readPictures);
    using var pictureUpload = graphics.BeginImageUpload(pictures, ImageFilter.Nearest);
    var images = _context.Loading.Send(pictureUpload);
    _context.Loading.Step();
    var data = _context.Loading.Wait(_readModel);
    using var modelImages = graphics.BeginImageUpload(data.Images);
    using var upload = graphics.BeginUpload(Models.Sort(data), _context.Loading.Send(modelImages));
    var stage = new VillageStage(_context.Loading.Send(upload), Models.GetPanes(data), images,
      new Walker(_options.Place, float.DegreesToRadians(_options.Facing))) {
      HasTransparency = _options.HasTransparency
    };
    _context.Loading.Step();
    return stage;
  }

  /// <summary>
  ///   Advances by the same steps every time, so that what a capture shows and what a benchmark starts with do not change.
  /// </summary>
  private void Begin(VillageStage stage, Vector2 size) {
    Camera.Update(60);
    Choices.Apply(stage, Camera);
    for (var step = 1; step <= _options.CaptureMilliseconds * 60L / 1000; step++)
      stage.Update(_options.Walk, Camera, size.X / size.Y, STEP_SECONDS);
  }

  private void Fill(RenderFrame frame, Vector2 size) {
    frame.View = Camera.View;
    frame.Projection = Camera.GetProjection(size.X / size.Y);
    _stage!.Fill(frame, Camera);
    if (!_panel!.IsVisible) { return; }

    _canvas!.Begin(size);
    _panel.Draw(_canvas);
    CanvasExtractor.Extract(_canvas, frame);
  }

  private void UpdatePanel(Vector2 size, float seconds) {
    if (_fonts!.Update(size.Y, seconds)) { _context.SetOverlayImage(_fonts.Image); }

    _panel!.Update(size, seconds);
  }
}
