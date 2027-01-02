// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Hecate.Engine;
using Hecate.Graphics;
using Hecate.Hosting;
using Hecate.Input;
using Hecate.UI;

namespace Prototype.Audio;

/// <summary>Plays the sounds, with the panel that controls them.</summary>
internal sealed class AudioGame : Game {
  private readonly GameContext _context;
  private readonly AudioOptions _options;
  private readonly PlayerInput _player;
  private readonly Task<Atlas> _readFonts;
  private readonly Task<SoundBoard> _readSounds;
  private Atlas? _atlas;
  private SoundBoard? _board;
  private Canvas? _canvas;
  private AudioStage? _stage;

  /// <summary>Starts to read the sounds and the fonts.</summary>
  /// <param name="context">What the host gives.</param>
  /// <param name="options">What was asked for on the command line.</param>
  /// <param name="drawn">Letters and images already drawn for the window, or null to read and draw them.</param>
  public AudioGame(GameContext context, AudioOptions options, Atlas? drawn = null) {
    (_context, _options) = (context, options);
    _player = ShowcaseActions.CreatePlayer(context.Input);
    _context.Loading.Steps = 4;
    _readSounds = _context.Loading.Begin(() => new SoundBoard());
    _readFonts = _context.Loading.Begin(() => drawn ?? ShowcaseTheme.CreateAtlas());
  }

  /// <summary>Whether the interface moves.</summary>
  internal bool IsAnimated { private get; init; } = true;

  /// <summary>What plays the sounds, after the loading.</summary>
  internal SoundBoard Board => _board!;

  /// <summary>What the window shows, after the loading.</summary>
  internal AudioStage Stage => _stage!;

  /// <inheritdoc />
  public override void Load() {
    var board = _board = _context.Loading.Wait(_readSounds);
    var atlas = _atlas = _context.Loading.Wait(_readFonts);
    _canvas = new Canvas(atlas);
    _stage = new AudioStage(atlas, _player, board) { IsAnimated = IsAnimated };
    _context.Loading.Step();
    if (_options.Capture is { } path) {
      // The second frame has the focus that the first one gave.
      var size = new Vector2(_options.Width, _options.Height);
      for (var step = 0; step < 2; step++) Update(size, 1);

      var frame = new RenderFrame();
      Fill(frame, size);
      _context.Capture(frame, _options.Width, _options.Height, path);
      _context.Exit();
      return;
    }

    var height = _context.Size.Y;
    _context.Loading.Wait(_context.Loading.Begin(() => atlas.Update(height, 0)));
    _context.SetOverlayImage(atlas.Image);
    _context.PlaySound(board.Mixer.Read);
  }

  /// <inheritdoc />
  public override void Update(in GameTime time) {
    Update(_context.Size, time.Seconds);
    if (_stage!.IsQuitting) { _context.Exit(); }
  }

  /// <inheritdoc />
  public override void Draw(RenderFrame frame, in FrameView view)
    => Fill(frame, view.Size);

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
