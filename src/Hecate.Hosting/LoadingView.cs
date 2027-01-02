// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using Hecate.Assets;
using Hecate.Graphics;
using Hecate.Input;

namespace Hecate.Hosting;

/// <summary>Keeps the window alive while the game loads, with a screen or without one.</summary>
internal sealed class LoadingView : IDisposable {
  private const float LEAVE_SECONDS = 0.15f; // To hide what is over the background.
  private const float COVER_SECONDS = 0.3f;
  private const float LONGEST_SECONDS = 0.05f; // A frame that takes longer does not make the screen jump.

  private readonly static TimeSpan _slice = TimeSpan.FromMilliseconds(12); // Less than a frame at 60 Hz.
  private readonly static TimeSpan _pause = TimeSpan.FromMilliseconds(8); // While nothing else sets the pace.
  private readonly static TimeSpan _hidden = TimeSpan.FromMilliseconds(16); // While there is nothing to draw on.
  private readonly static Key[] _keys = Enum.GetValues<Key>();

  private readonly IGameBackend _backend;
  private readonly CancellationTokenSource _cancellation = new();
  private readonly RenderFrame _frame = new();
  private readonly InputState _input;
  private readonly List<OverlayQuad> _quads = [];
  private readonly ILoadingScreen? _screen;
  private readonly IGameWindow _window;
  private float _cover;
  private ImageData? _image;
  private float _opacity = 1;
  private TimeSpan _previous;
  private IGameRenderer? _renderer;

  internal LoadingView(IGameBackend backend, IGameWindow window, InputState input, ILoadingScreen? screen) {
    (_backend, _window, _input, _screen) = (backend, window, input, screen);
    _cover = screen is null ? 0 : 1;
    _previous = backend.Now;
  }

  internal LoadingProgress Progress { get; } = new();

  /// <summary>Whether the player closed the window.</summary>
  internal bool IsClosed { get; private set; }

  /// <summary>Whether there is a renderer.</summary>
  internal bool IsReady => _renderer is not null;

  internal CancellationToken Cancellation => _cancellation.Token;

  public void Dispose()
    => _cancellation.Dispose();

  internal void Cancel()
    => _cancellation.Cancel();

  internal void WaitFor(Task work)
    => _backend.WaitFor(work);

  /// <summary>Shows the window and creates its device.</summary>
  /// <exception cref="OperationCanceledException">The player closed the window.</exception>
  internal IGameDevice CreateDevice() {
    if (_screen is null) { _window.Show(); }

    using var setup = _window.BeginDevice();
    if (_screen is null) {
      while (!setup.IsReady) Show(true);
    }
    else {
      _image = _screen.LoadImage();
      var picture = new OverlayPicture(_image);
      DrawPicture(picture);
      _window.Show();
      do {
        DrawPicture(picture); // Also right after the window appears, which forgets what was drawn before.
        _backend.Wait(_pause);
      } while (!setup.IsReady);
    }

    Progress.SetDevice();
    return setup.Complete();
  }

  /// <summary>Creates the renderer.</summary>
  /// <exception cref="OperationCanceledException">The player closed the window.</exception>
  internal IGameRenderer CreateRenderer(IGameDevice device) {
    using var setup = device.BeginRenderer();
    if (_image is not null) { setup.SetOverlayImage(_image); }

    bool isLeft;
    do {
      if (_screen is null) { Pump(); }
      else { DrawFrame(setup.RenderOverlay); }

      isLeft = setup.Advance(_slice);
      Progress.SetRenderer(setup.Progress);
    } while (isLeft);

    return _renderer = setup.Complete();
  }

  /// <summary>Shows the next image of the screen, or only reads the events when there is no screen.</summary>
  /// <param name="isWaiting">Whether the game has nothing else to do in the meantime.</param>
  /// <exception cref="OperationCanceledException">The player closed the window.</exception>
  internal void Show(bool isWaiting) {
    if (_screen is not null) { DrawFrame(_renderer!.RenderOverlay); }
    else {
      Pump();
      if (isWaiting) { _backend.Wait(TimeSpan.FromMilliseconds(1)); }
    }
  }

  /// <summary>Waits until the whole progress was seen, or until a key is pressed, and hides the screen.</summary>
  /// <exception cref="OperationCanceledException">The player closed the window.</exception>
  internal void Leave() {
    if (_screen is null) { return; }

    Progress.Finish();
    while (Progress.Shown < 1 &&
           !Array.Exists(_keys, _input.WasPressed)) DrawFrame(_renderer!.RenderOverlay);

    while (_opacity > 0) _opacity = MathF.Max(_opacity - DrawFrame(_renderer!.RenderOverlay) / LEAVE_SECONDS, 0);
  }

  /// <summary>Covers the first frames of the game with the background, less in each one.</summary>
  internal void Cover(RenderFrame frame, Vector2 size) {
    if (_cover <= 0) { return; }

    frame.AddOverlay(CreateBackground(size, _cover));
    _cover -= GetSeconds() / COVER_SECONDS;
  }

  /// <summary>Gives the image of the screen back to the overlay, after the game used it.</summary>
  internal void RestoreImage() {
    if (_image is not null) { _renderer!.SetOverlayImage(_image); }
  }

  /// <summary>Returns a plain rectangle. The first corner of the image, without an area, is white in every interface.</summary>
  private OverlayQuad CreateBackground(Vector2 size, float opacity) {
    var area = new RectangleF(0, 0, size.X, size.Y);
    return new OverlayQuad(area, RectangleF.Empty, _screen!.Background with { W = opacity }, area);
  }

  private float GetSeconds() {
    var now = _backend.Now;
    var seconds = (float)(now - _previous).TotalSeconds;
    _previous = now;
    return MathF.Min(seconds, LONGEST_SECONDS);
  }

  /// <summary>Draws the screen without a graphics card.</summary>
  private void DrawPicture(OverlayPicture picture) {
    Advance();
    picture.Draw(_window.Size, _quads);
    _window.ShowPicture(picture.Pixels, picture.Width, picture.Height);
  }

  /// <summary>Draws the screen, and returns the time since the previous time.</summary>
  private float DrawFrame(Func<RenderFrame, bool> render) {
    var seconds = Advance();
    _frame.Clear();
    foreach (var quad in _quads) _frame.AddOverlay(quad);

    if (!render(_frame)) { _backend.Wait(_hidden); }

    return seconds;
  }

  private float Advance() {
    var seconds = GetSeconds();
    Pump();
    Progress.Update(seconds);
    var size = _window.Size;
    _quads.Clear();
    _quads.Add(CreateBackground(size, 1));
    _screen!.Draw(_quads, size, Progress.Shown, _opacity);
    return seconds;
  }

  private void Pump() {
    _input.BeginFrame();
    if (_window.PumpEvents(_input)) { return; }

    IsClosed = true;
    _cancellation.Cancel();
    _cancellation.Token.ThrowIfCancellationRequested();
  }
}
