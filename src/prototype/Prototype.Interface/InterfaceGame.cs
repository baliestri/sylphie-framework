// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Hecate.Engine;
using Hecate.Graphics;
using Hecate.Hosting;
using Hecate.Input;
using Hecate.UI;

namespace Prototype.Interface;

/// <summary>Shows the pages of controls.</summary>
internal sealed class InterfaceGame : Game {
  private readonly GameContext _context;
  private readonly InterfaceFiles _files = new();
  private readonly InterfaceOptions _options;
  private readonly PlayerInput _player;
  private readonly Task _readFiles;
  private Atlas? _atlas;
  private Canvas? _canvas;
  private bool _isEditing;
  private InterfaceStage? _stage;

  /// <summary>Starts to read the files, while the device is created.</summary>
  /// <param name="context">What the host gives.</param>
  /// <param name="options">What was asked for on the command line.</param>
  public InterfaceGame(GameContext context, InterfaceOptions options) {
    (_context, _options) = (context, options);
    _player = ShowcaseActions.CreatePlayer(context.Input);
    _context.Loading.Steps = 3;
    _readFiles = _context.Loading.Begin(_files.LoadAsync);
  }

  /// <inheritdoc />
  public override void Load() {
    _context.Loading.Wait(_readFiles);
    var atlas = _atlas = _files.CreateAtlas();
    _canvas = new Canvas(atlas);
    _stage = new InterfaceStage(atlas, _player, _context.GetLabel, _options.Page);
    _context.Loading.Step();
    if (_options.Capture is { } path) {
      Capture(path);
      return;
    }

    var height = _context.Size.Y;
    _context.Loading.Wait(_context.Loading.Begin(() => atlas.Update(height, 0)));
    _context.SetOverlayImage(atlas.Image);
  }

  /// <inheritdoc />
  public override void Update(in GameTime time) {
    Update(_context.Size, time.Seconds);
    if (_stage!.IsQuitting) {
      _context.Exit();
      return;
    }

    // The window only sends typed text while it is asked to.
    if (_stage.IsEditing != _isEditing) { _context.SetTextInput(_isEditing = _stage.IsEditing); }
  }

  /// <inheritdoc />
  public override void Draw(RenderFrame frame, in FrameView view)
    => Fill(frame, view.Size);

  private void Capture(string path) {
    var frame = new RenderFrame();
    var size = new Vector2(_options.Width, _options.Height);
    for (var step = 0; step < Simulation.FRAMES; step++) {
      _player.State.BeginFrame();
      Simulation.Play(_player.State, _options.Page, _options.Device, step);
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
