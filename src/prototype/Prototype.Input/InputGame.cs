// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Hecate.Engine;
using Hecate.Graphics;
using Hecate.Hosting;
using Hecate.Input;
using Hecate.UI;

namespace Prototype.Input;

/// <summary>Moves a piece with the actions, and lets the player change them.</summary>
internal sealed class InputGame : Game {
  private readonly GameContext _context;
  private readonly BindingsFile _file;
  private readonly InputOptions _options;
  private readonly PlayerInput _player;
  private readonly Task<Atlas> _readFonts;
  private Atlas? _atlas;
  private Canvas? _canvas;
  private InputStage? _stage;

  /// <summary>Starts to read the fonts.</summary>
  /// <param name="context">What the host gives.</param>
  /// <param name="options">What was asked for on the command line.</param>
  /// <param name="file">Where the choices of the player are.</param>
  public InputGame(GameContext context, InputOptions options, BindingsFile file) {
    (_context, _options, _file) = (context, options, file);
    _player = ShowcaseActions.CreatePlayer(context.Input);
    _player.PreferredGamepadFamily = options.Family;
    _context.Loading.Steps = 3;
    _readFonts = _context.Loading.Begin(ShowcaseTheme.CreateAtlas);
  }

  /// <summary>What the window shows, after the loading.</summary>
  internal InputStage Stage => _stage!;

  /// <inheritdoc />
  public override void Load() {
    var atlas = _atlas = _context.Loading.Wait(_readFonts);
    _canvas = new Canvas(atlas);
    _stage = new InputStage(atlas, _player, _context.GetLabel, () => _file.Save(_player.Bindings), _options.Look) {
      IsAnimated = _options.Capture is null, GalleryPage = _options.Page
    };
    _context.Loading.Step();
    if (_options.Capture is { } path) {
      Capture(path);
      return;
    }

    var height = _context.Size.Y;
    _context.Loading.Wait(_context.Loading.Begin(() => atlas.Update(height, 0)));
    _context.SetOverlayImage(atlas.Image);
    _stage.Notify(_file.Load(_player.Bindings));
  }

  /// <inheritdoc />
  public override void Update(in GameTime time) {
    Update(_context.Size, time.Seconds);
    if (_stage!.IsQuitting) { _context.Exit(); }
    else if (_stage.Piece.HasLanded) { _context.Rumble(0.4f, 0.2f, 0.12f); }
  }

  /// <inheritdoc />
  public override void Draw(RenderFrame frame, in FrameView view)
    => Fill(frame, view.Size);

  private void Capture(string path) {
    const int FRAMES = 30;
    var frame = new RenderFrame();
    var size = new Vector2(_options.Width, _options.Height);
    for (var step = 0; step < FRAMES; step++) {
      _player.State.BeginFrame();
      if (step == 0) { Simulation.Press(_player.State, _options.Device); }

      if (step == FRAMES - 2) { Simulation.Open(_player.State, _options.Device, _options.View); }

      Update(size, 1f / 60);
      frame.Clear();
      Fill(frame, size);
    }

    _context.Capture(frame, _options.Width, _options.Height, path);
    _context.Exit();
  }

  private void Update(Vector2 size, float seconds) {
    if (_atlas!.Update(size.Y, seconds)) { _context.SetOverlayImage(_atlas.Image); }

    _player.Update(seconds);
    _stage!.Update(size, seconds);
  }

  private void Fill(RenderFrame frame, Vector2 size) {
    _canvas!.Begin(size);
    _stage!.Draw(_canvas);
    CanvasExtractor.Extract(_canvas, frame);
  }
}
