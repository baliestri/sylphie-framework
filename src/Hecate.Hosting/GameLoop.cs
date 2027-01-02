// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Runtime.ExceptionServices;
using Hecate.Core;
using Hecate.Graphics;
using Hecate.Input;

namespace Hecate.Hosting;

/// <summary>
///   The life of a game, whatever is behind the window. It advances one frame at a time, so that a test can stop between
///   two of them.
/// </summary>
internal sealed class GameLoop(IGameBackend backend, GameOptions options, Func<GameContext, Game> create) {
  /// <summary>How long to wait when there is nothing to draw on.</summary>
  private readonly static TimeSpan _pause = TimeSpan.FromMilliseconds(16);

  private readonly FixedStepClock? _clock =
    options.FixedStepsPerSecond is { } rate ? new FixedStepClock(rate) : null;

  private readonly RenderFrame _frame = new();
  private readonly InputState _input = new();
  private GameContext? _context;
  private IGameDevice? _device;
  private Game? _game;
  private bool _isClosed;
  private TimeSpan _previous;
  private IGameRenderer? _renderer;
  private TimeSpan _start;
  private LoadingView? _view;
  private IGameWindow? _window;

  /// <summary>Runs the game from its start to its end.</summary>
  internal void Run() {
    try {
      var isRunning = Start();
      while (isRunning) isRunning = Advance();
    }
    catch {
      Close(true);
      throw;
    }

    Close(false);
  }

  /// <summary>Opens the window and loads the game. Returns false when it ends before its first frame.</summary>
  internal bool Start() {
    _window = backend.OpenWindow(options);
    _view = new LoadingView(backend, _window, _input, options.LoadingScreen);
    _context = new GameContext(_window, _input, _view);
    _game = create(_context);
    try {
      _device = _view.CreateDevice();
      _renderer = _view.CreateRenderer(_device);
      _context.SetRenderer(_device, _renderer);
      _game.Load();
      _context.Loading.End();
      if (_context.IsExiting) { return false; }

      _view.Leave();
    }
    catch (OperationCanceledException) when (_view.IsClosed) { return false; }

    _context.Start();
    _start = _previous = backend.Now;
    return true;
  }

  /// <summary>Runs one frame. Returns false when it was the last one.</summary>
  internal bool Advance() {
    _input.BeginFrame();
    if (!_window!.PumpEvents(_input)) { return false; }

    _context!.VerifySound();
    var now = backend.Now;
    var elapsed = now - _previous;
    _previous = now;
    var seconds = MathF.Min((float)elapsed.TotalSeconds, GameOptions.LONGEST_FRAME_SECONDS);
    _game!.Update(new GameTime(seconds, elapsed, now - _start));
    Step(seconds);
    if (_context.IsExiting) { return false; }

    if (_window.IsMinimized) {
      backend.Wait(_pause);
      return true;
    }

    var size = _window.Size;
    _frame.Clear();
    _game.Draw(_frame, new FrameView(size, _clock is null ? 0 : (float)(_clock.Time - _clock.Tick)));
    if (_context.IsExiting) { return false; }

    _view!.Cover(_frame, size);
    if (!_renderer!.Render(_frame)) { backend.Wait(_pause); }

    return true;
  }

  /// <summary>
  ///   Releases everything, in the opposite order of the creation, and goes on when a part fails. The sound comes first,
  ///   because it uses what the game releases.
  /// </summary>
  /// <param name="hasFailed">Whether there is already an error, which matters more than the ones from here.</param>
  internal void Close(bool hasFailed) {
    if (_isClosed) { return; }

    _isClosed = true;
    ExceptionDispatchInfo? first = null;
    Try(() => _context?.StopSound());
    Try(() => _context?.Loading.Stop());
    var isBusy = _context?.Loading.IsBusy is true; // Then a work still uses what the game would release.
    if (!isBusy) { Try(() => _game?.Close()); }

    Try(() => _renderer?.Dispose());
    Try(() => _device?.Dispose());
    Try(() => _window?.Dispose());
    if (!isBusy) { _view?.Dispose(); }

    if (!hasFailed) { first?.Throw(); }

    void Try(Action release) {
      try { release(); }
      catch (Exception error) { first ??= ExceptionDispatchInfo.Capture(error); }
    }
  }

  private void Step(float seconds) {
    if (_clock is null ||
        _context!.IsExiting) { return; }

    _context.IsStepping = true;
    try {
      for (var left = _clock.Advance(seconds); left > 0 && !_context.IsExiting; left--)
        _game!.FixedUpdate(1f / _clock.TicksPerSecond);
    }
    finally { _context.IsStepping = false; }
  }
}
