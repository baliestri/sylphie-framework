// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Hecate.Assets;
using Hecate.Engine;
using Hecate.Graphics;
using Hecate.Hosting;
using Hecate.Input;
using Hecate.UI;
using Prototype.Assets.Interface;
using Prototype.Assets.Scenes;

namespace Prototype.Assets;

/// <summary>Shows one of the scenes, with the panel that goes from one to the other.</summary>
internal sealed class AssetsGame : Game {
  private readonly GameContext _context;
  private readonly RenderFrame _frame = new();
  private readonly Func<InterfaceFiles> _getInterface;
  private readonly Options _options;
  private readonly string _origin;
  private readonly PlayerInput _player;
  private readonly Task _readInterface;
  private readonly IAssetSource _source;
  private Canvas? _canvas;
  private Atlas? _fonts;
  private LoadMeasurements? _measurements;
  private PackPanel? _panel;
  private PanelState? _state;
  private SceneSwitcher? _switcher;
  private SceneView? _view;

  /// <summary>Starts to read the interface.</summary>
  /// <param name="context">What the host gives.</param>
  /// <param name="options">What was asked for on the command line.</param>
  /// <param name="source">Where the scenes are.</param>
  /// <param name="origin">Name of the source, for the panel.</param>
  public AssetsGame(GameContext context, Options options, IAssetSource source, string origin) {
    (_context, _options, _source, _origin) = (context, options, source, origin);
    _player = ShowcaseActions.CreatePlayer(context.Input);
    _context.Loading.Steps = 1;
    var set = new AssetSet();
    _getInterface = source.AddInterface(set, ShowcaseTheme.Pictures);
    _readInterface = _context.Loading.Begin(set.LoadAsync);
  }

  /// <inheritdoc />
  public override void Load() {
    _context.Loading.Wait(_readInterface);
    _switcher = new SceneSwitcher(_source, TextureChoice.Create(_options.Texture, _context.Graphics.Supports),
      new RendererGpu(_context.Graphics));
    _fonts = ShowcaseTheme.CreateAtlas(_getInterface());
    _canvas = new Canvas(_fonts);
    _state = new PanelState(_origin);
    _panel = new PackPanel(_fonts, _player, _state, _context.GetLabel, _switcher.Request);
    _view = new SceneView(_switcher);
    if (_options.Capture is { } path) {
      Capture(path);
      return;
    }

    if (_options.Measure is { } count) {
      _measurements = new LoadMeasurements(_switcher, count);
      _context.SetVerticalSync(false);
      return;
    }

    _switcher.Request(_options.Scene);
    Console.WriteLine("1, 2: scene. Q, E: turn. Wheel: zoom. Escape: close.");
  }

  /// <inheritdoc />
  public override void Update(in GameTime time) {
    if (_measurements?.Advance(time.Elapsed) == false) {
      Console.WriteLine(_measurements);
      _context.Exit();
      return;
    }

    _switcher!.Advance();
    if (_measurements is not null &&
        _switcher.Error is { } error) { throw new AssetException(error); }

    Update(_context.Size, time.Seconds, true);
    if (_panel!.IsQuitting) { _context.Exit(); }
  }

  /// <inheritdoc />
  public override void Draw(RenderFrame frame, in FrameView view)
    => Fill(frame, view.Size, true);

  /// <inheritdoc />
  public override void Close()
    => _switcher?.Dispose();

  private void Capture(string path) {
    _switcher!.Request(_options.Scene);
    while (_switcher.Current is null) {
      _switcher.Advance();
      if (_switcher.Error is { } error) { throw new AssetException(error); }

      Thread.Sleep(1);
    }

    // With the panel, the second frame has what the first one only measured.
    var size = new Vector2(_options.Width, _options.Height);
    for (var step = 0; step < 2; step++) {
      Update(size, 1, _options.HasPanel);
      _frame.Clear();
      Fill(_frame, size, _options.HasPanel);
    }

    _context.Capture(_frame, _options.Width, _options.Height, path);
    _context.Exit();
  }

  private void Update(Vector2 size, float seconds, bool hasPanel) {
    _player.Update(seconds);
    if (hasPanel) {
      if (_fonts!.Update(size.Y, seconds)) { _context.SetOverlayImage(_fonts.Image); }

      _state!.Update(_switcher!);
      _panel!.Update(size, seconds);
    }

    // The panel can ask for another scene, which removes this one.
    if (_view!.Stage is { } stage) { MoveCamera(stage.Camera, seconds); }
  }

  private void Fill(RenderFrame frame, Vector2 size, bool hasPanel) {
    if (_view!.Stage is { } stage) {
      frame.View = stage.Camera.View;
      frame.Projection = stage.Camera.GetProjection(size.X / size.Y);
      stage.Fill(frame);
    }

    if (!hasPanel) { return; }

    _canvas!.Begin(size);
    _panel!.Draw(_canvas);
    CanvasExtractor.Extract(_canvas, frame);
  }

  private void MoveCamera(OrbitCamera camera, float seconds) {
    if (_player.WasPressed(ShowcaseActions.TurnLeft)) { camera.Turn(-1); }

    if (_player.WasPressed(ShowcaseActions.TurnRight)) { camera.Turn(1); }

    if (!_panel!.IsPointerOver) { camera.Zoom(_player.Read(ShowcaseActions.Zoom)); }

    camera.Update(seconds);
  }
}
