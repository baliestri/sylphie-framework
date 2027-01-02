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

namespace Prototype.Particles;

/// <summary>Shows the effects of each preset, and what each part of a frame takes.</summary>
internal sealed class ParticlesGame : Game {
  private const float STEP_SECONDS = 1 / 60f; // Of a capture.
  private const double WARMUP_SECONDS = 2;

  private readonly GameContext _context;
  private readonly Task<MeshData[]> _createShapes;
  private readonly Task<ImageData> _drawAtlas;
  private readonly Measurements _measurements = new();
  private readonly ParticleOptions _options;
  private readonly ImageData? _picture;
  private readonly PlayerInput _player;
  private readonly Task<FontAtlas> _readFonts;
  private readonly Readings _readings = new();
  private ImageId? _atlas;
  private Canvas? _canvas;
  private FontAtlas? _fonts;
  private FrameSample? _last;
  private long _memory;
  private PlaygroundPanel? _panel;
  private Playground? _playground;
  private long _rendering;

  /// <summary>Starts to create the shapes, to draw the image, and to read the fonts.</summary>
  /// <param name="context">What the host gives.</param>
  /// <param name="options">What was asked for on the command line.</param>
  /// <param name="drawn">Letters and images already drawn for the window, or null to read and draw them.</param>
  /// <param name="picture">Image of the particles, or null to draw it.</param>
  public ParticlesGame(GameContext context, ParticleOptions options, FontAtlas? drawn = null,
    ImageData? picture = null) {
    (_context, _options, _picture) = (context, options, picture);
    _player = ShowcaseActions.CreatePlayer(context.Input);
    _context.Loading.Steps = 5;
    _createShapes = _context.Loading.Begin(() => Shapes.CreateAll().ToArray());
    _drawAtlas = _context.Loading.Begin(DrawPicture);
    _readFonts = _context.Loading.Begin(() => drawn ?? ShowcaseTheme.CreateAtlas());
  }

  /// <summary>Whether the interface moves.</summary>
  internal bool IsAnimated { private get; init; } = true;

  /// <summary>Whether the panel shows what each frame takes, which is never the same twice.</summary>
  internal bool ShowsReadings { private get; init; } = true;

  /// <summary>The panel, after the loading.</summary>
  internal PlaygroundPanel Panel => _panel!;

  /// <summary>The effects, after the loading.</summary>
  internal Playground Playground => _playground!;

  /// <inheritdoc />
  public override void Load() {
    var shapes = _context.Loading.Wait(_createShapes);
    var meshes = shapes.Select(_context.Graphics.AddMesh).ToArray();
    _atlas = _options.IsPlain ? null : _context.Graphics.AddImage(_context.Loading.Wait(_drawAtlas));
    _context.Loading.Step();
    _playground = new Playground(meshes, _options);
    var fonts = _fonts = _context.Loading.Wait(_readFonts);
    _canvas = new Canvas(fonts);
    _panel = new PlaygroundPanel(fonts, _player, _playground, _readings, _context.GetLabel, _options.ShowsPanel) {
      IsAnimated = IsAnimated
    };
    if (_options.Capture is { } path) {
      Capture(path);
      return;
    }

    var height = _context.Size.Y;
    _context.Loading.Wait(_context.Loading.Begin(() => fonts.Update(height, 0)));
    _context.SetOverlayImage(fonts.Image);
    Console.WriteLine($"1 to {Playground.Presets.Count}: {string.Join(", ", Playground.Presets).ToLowerInvariant()}. " +
                      "F1: panel. T: stop or start the emitters. L: next light. I: image or colors. Q, E: turn. " +
                      "Wheel: zoom. Space: stop the time. Escape: close.");
    if (_options.BenchmarkSeconds is not null) { _context.SetVerticalSync(false); }
  }

  /// <inheritdoc />
  public override void Update(in GameTime time) {
    if (HasMeasured(time)) {
      _context.Exit();
      return;
    }

    _player.Update(time.Seconds);
    var before = Stopwatch.GetTimestamp();
    UpdatePanel(_context.Size, time.Seconds);
    var panel = Stopwatch.GetElapsedTime(before);
    if (_panel!.IsQuitting) {
      _context.Exit();
      return;
    }

    _playground!.Respond(_player, _panel.IsPointerOver);
    if (_player.WasPressed(ShowcaseActions.Image)) { ChangeImage(); }

    _playground.Camera.Update(time.Seconds);
    var scene = GC.GetAllocatedBytesForCurrentThread();
    before = Stopwatch.GetTimestamp();
    _playground.Update(time.Seconds);
    _last = new FrameSample {
      Simulation = Stopwatch.GetElapsedTime(before), Interface = panel,
      Allocated = GC.GetAllocatedBytesForCurrentThread() - scene, Alive = _playground.Stage.AliveCount
    };
  }

  /// <inheritdoc />
  public override void Draw(RenderFrame frame, in FrameView view) {
    var sample = _last.GetValueOrDefault();
    var scene = GC.GetAllocatedBytesForCurrentThread();
    var extraction = FillScene(frame, view.Size);
    scene = GC.GetAllocatedBytesForCurrentThread() - scene;
    var before = Stopwatch.GetTimestamp();
    DrawPanel(frame, view.Size);
    _last = sample with {
      Extraction = extraction, Interface = sample.Interface + Stopwatch.GetElapsedTime(before),
      Allocated = sample.Allocated + scene
    };
    _rendering = GC.GetAllocatedBytesForCurrentThread(); // What comes next is the renderer.
  }

  /// <summary>Counts the previous frame, which ends here. Returns whether there is nothing else to measure.</summary>
  private bool HasMeasured(in GameTime time) {
    var allocated = GC.GetAllocatedBytesForCurrentThread();
    var (rendering, total) = (allocated - _rendering, allocated - _memory);
    _memory = allocated;
    if (_last is not { } sample) { return false; }

    sample = sample with {
      Frame = time.Elapsed, Allocated = sample.Allocated + rendering, TotalAllocated = total,
      Statistics = _context.Statistics
    };
    if (_options.BenchmarkSeconds is { } duration) {
      var measured = time.Total.TotalSeconds - WARMUP_SECONDS;
      if (measured > 0) { _measurements.Add(sample); }

      if (measured >= duration) {
        Console.WriteLine(_measurements);
        return true;
      }
    }

    if (ShowsReadings && _panel!.IsVisible) { _readings.Add(sample); }

    return false;
  }

  private void Capture(string path) {
    for (var step = 1; step <= _options.CaptureMilliseconds * 60L / 1000; step++) _playground!.Update(STEP_SECONDS);

    var frame = new RenderFrame();
    var size = new Vector2(_options.Width, _options.Height);
    FillScene(frame, size);
    // The second frame has the focus that the first one gave.
    for (var step = 0; step < 2; step++) UpdatePanel(size, 1);

    DrawPanel(frame, size);
    _context.Capture(frame, _options.Width, _options.Height, path);
    _context.Exit();
  }

  /// <summary>Removes the image of the particles, or sends it again.</summary>
  private void ChangeImage() {
    if (_atlas is { } image) {
      _context.Graphics.RemoveImage(image);
      _atlas = null;
    }
    else { _atlas = _context.Graphics.AddImage(DrawPicture()); }
  }

  private ImageData DrawPicture()
    => _picture ?? Atlas.Create();

  /// <summary>Returns the time to copy the particles.</summary>
  private TimeSpan FillScene(RenderFrame frame, Vector2 size) {
    _playground!.FillScene(frame, size.X / size.Y);
    var before = Stopwatch.GetTimestamp();
    _playground.Stage.FillParticles(frame, _atlas);
    return Stopwatch.GetElapsedTime(before);
  }

  private void UpdatePanel(Vector2 size, float seconds) {
    if (_fonts!.Update(size.Y, seconds)) { _context.SetOverlayImage(_fonts.Image); }

    _panel!.Update(size, seconds);
  }

  private void DrawPanel(RenderFrame frame, Vector2 size) {
    if (!_panel!.IsVisible) { return; }

    _canvas!.Begin(size);
    _panel.Draw(_canvas);
    CanvasExtractor.Extract(_canvas, frame);
  }
}
