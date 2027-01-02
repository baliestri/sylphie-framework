// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Hecate.Assets;
using Hecate.Graphics;
using Hecate.Input;

namespace Hecate.Hosting;

/// <summary>What the host gives to a game.</summary>
public sealed class GameContext {
  private readonly InputState _input;
  private readonly LoadingView _view;
  private readonly IGameWindow _window;
  private IGameDevice? _device;
  private bool _isStarted;
  private ImageData? _overlay;
  private Action<Span<float>>? _read;
  private IGameRenderer? _renderer;
  private IGameSound? _sound;

  internal GameContext(IGameWindow window, InputState input, LoadingView view) {
    (_window, _input, _view) = (window, input, view);
    Loading = new GameLoading(view);
  }

  /// <summary>State of the keyboard, of the mouse, and of the controllers.</summary>
  /// <remarks>
  ///   It cannot be used in <see cref="Game.FixedUpdate" />, which would see the same press several times, or never.
  ///   Something that reads it there by another way, such as a <see cref="PlayerInput" />, has the same problem, and the
  ///   host does not see it.
  /// </remarks>
  /// <exception cref="InvalidOperationException">The game is in a fixed step.</exception>
  public InputState Input
    => !IsStepping
      ? _input
      : throw new InvalidOperationException(
        "A fixed step can run several times in a frame, or none. Read the input in Update, and keep what it asks for.");

  /// <summary>What the game sends to the graphics card.</summary>
  /// <exception cref="InvalidOperationException">There is no graphics card before <see cref="Game.Load" />.</exception>
  public IGraphicsResources Graphics => Renderer.Resources;

  /// <summary>Loads the game while its window stays alive.</summary>
  public GameLoading Loading { get; }

  /// <summary>Size of the window in pixels, or (1, 1) while it has no area.</summary>
  public Vector2 Size => _window.Size;

  /// <summary>What it took to draw the previous frame.</summary>
  /// <exception cref="InvalidOperationException">There is no graphics card before <see cref="Game.Load" />.</exception>
  public RenderStatistics Statistics => Renderer.Statistics;

  /// <summary>Whether a fixed step is running.</summary>
  internal bool IsStepping { get; set; }

  /// <summary>Whether the game asked to end.</summary>
  internal bool IsExiting { get; private set; }

  private IGameRenderer Renderer
    => _renderer ?? throw new InvalidOperationException("There is no graphics card before Game.Load.");

  /// <summary>Ends the game before the next frame is drawn. In <see cref="Game.Load" />, the game never starts.</summary>
  public void Exit()
    => IsExiting = true;

  /// <summary>
  ///   Sets the image that the overlay of the frames uses. While the game loads, the screen uses its own, and this one
  ///   waits for the end of it.
  /// </summary>
  public void SetOverlayImage(ImageData image) {
    ArgumentNullException.ThrowIfNull(image);
    if (_isStarted) { Renderer.SetOverlayImage(image); }
    else { _overlay = image; }
  }

  /// <summary>
  ///   Plays the sound that a function gives, such as the one of a mixer, until the game ends. It starts when the loading
  ///   ends. An error in the function ends the game.
  /// </summary>
  /// <param name="read">
  ///   Replaces the content of a block with the next samples of the left and of the right, which take turns. It runs in
  ///   another thread and must return quickly.
  /// </param>
  /// <exception cref="InvalidOperationException">There is already a function.</exception>
  public void PlaySound(Action<Span<float>> read) {
    ArgumentNullException.ThrowIfNull(read);
    if (_read is not null) { throw new InvalidOperationException("The game already has a function for the sound."); }

    _read = read;
    if (_isStarted) { _sound = _window.OpenSound(read); }
  }

  /// <summary>Starts or stops turning key presses into <see cref="InputState.Text" />.</summary>
  public void SetTextInput(bool isEnabled)
    => _window.SetTextInput(isEnabled);

  /// <summary>Vibrates the controller in use, if there is one and it can. A new call replaces the previous one.</summary>
  /// <param name="strong">Strength of the motor that shakes slowly, from 0 to 1.</param>
  /// <param name="weak">Strength of the motor that shakes fast, from 0 to 1.</param>
  /// <param name="seconds">How long it takes.</param>
  public void Rumble(float strong, float weak, float seconds)
    => _window.Rumble(strong, weak, seconds);

  /// <summary>Returns the name of a binding in the layout of the keyboard and in a brand of controllers.</summary>
  /// <param name="binding">Key or button, with its modifiers.</param>
  /// <param name="family">Brand, such as <see cref="PlayerInput.EffectiveGamepadFamily" />.</param>
  public string GetLabel(ButtonBinding binding, GamepadFamily family)
    => _window.GetLabel(binding, family);

  /// <summary>Chooses between waiting for the screen, as at the start, and drawing as fast as possible.</summary>
  /// <exception cref="InvalidOperationException">There is no graphics card before <see cref="Game.Load" />.</exception>
  public void SetVerticalSync(bool isEnabled) {
    if (_device is null) { throw new InvalidOperationException("There is no graphics card before Game.Load."); }

    _device.SetVerticalSync(isEnabled);
  }

  /// <summary>Draws a frame outside the window and saves it as a PNG file.</summary>
  /// <param name="frame">Frame that the game filled, which is not the one of <see cref="Game.Draw" />.</param>
  /// <param name="width">Width of the image, in pixels.</param>
  /// <param name="height">Height of the image, in pixels.</param>
  /// <param name="path">File to write.</param>
  public void Capture(RenderFrame frame, int width, int height, string path) {
    if (!_isStarted &&
        _overlay is { } image) { Renderer.SetOverlayImage(image); }

    Renderer.Capture(frame, width, height, path);
    if (!_isStarted) { _view.RestoreImage(); }
  }

  /// <summary>Gives the graphics card to the game.</summary>
  internal void SetRenderer(IGameDevice device, IGameRenderer renderer)
    => (_device, _renderer) = (device, renderer);

  /// <summary>Gives the game what waited for the end of the loading.</summary>
  internal void Start() {
    _isStarted = true;
    if (_overlay is not null) { Renderer.SetOverlayImage(_overlay); }

    _overlay = null;
    if (_read is not null) { _sound = _window.OpenSound(_read); }
  }

  /// <exception cref="InvalidOperationException">The function that gives the sound failed.</exception>
  internal void VerifySound() {
    if (_sound?.Failure is { } failure) {
      throw new InvalidOperationException($"The function that gives the sound failed: {failure.Message}", failure);
    }
  }

  /// <summary>Stops asking for sound, so that the game can release what gives it.</summary>
  internal void StopSound() {
    _sound?.Dispose();
    _sound = null;
  }
}
