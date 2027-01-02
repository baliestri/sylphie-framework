// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Globalization;
using System.Numerics;
using System.Runtime.CompilerServices;
using Hecate.Graphics;
using Hecate.Hosting;
using Hecate.Input;

namespace Hecate.Testing;

/// <summary>A game that runs only when the test asks, and whose devices are the test.</summary>
/// <remarks>An error of the game goes through the method that ran it, after everything is released.</remarks>
/// <typeparam name="T">Type of the game.</typeparam>
public sealed class TestRun<T> : IDisposable where T : Game {
  private readonly TestBackend _backend;
  private readonly TimeSpan _frameTime;
  private readonly GameLoop _loop;

  internal TestRun(GameOptions options, Func<GameContext, T> create, TestOptions settings) {
    _frameTime = settings.FrameTime;
    _backend = new TestBackend(new Vector2(options.Width, options.Height), settings);
    _loop = new GameLoop(_backend, options, context => Game = create(context));
    IsRunning = true;
    Run(_loop.Start);
  }

  /// <summary>The game, also after its end.</summary>
  public T Game { get; private set; } = null!;

  /// <summary>Whether the game has not ended.</summary>
  public bool IsRunning { get; private set; }

  /// <summary>How many frames the game ran, also the ones that drew nothing because the window was minimized.</summary>
  public long FrameCount { get; private set; }

  /// <summary>Time of the game, which is the one of its frames. The loading does not count.</summary>
  public TimeSpan Elapsed { get; private set; }

  /// <summary>
  ///   What the last frame that was drawn has, also after the window is minimized or the game ends. It includes what is
  ///   left of the loading screen over the first ones.
  /// </summary>
  /// <remarks>Every frame uses the same object. To compare two, copy what matters before the next one.</remarks>
  /// <exception cref="InvalidOperationException">Nothing was drawn yet.</exception>
  public RenderFrame Frame
    => _backend.Frame ?? throw new InvalidOperationException("Nothing was drawn yet. Call Advance.");

  /// <summary>
  ///   Samples that the sound card would play in the last frame, of the left and of the right, which take turns, at
  ///   <see cref="Hecate.Assets.SoundData.SAMPLE_RATE" />. It is empty while there is no sound, and the next frame
  ///   replaces it. What a frame changes is heard in the following one.
  /// </summary>
  public ReadOnlySpan<float> Audio => _backend.Audio;

  /// <summary>Size of the window that does not exist, in pixels. Changing it is like the player doing it.</summary>
  /// <exception cref="ArgumentOutOfRangeException">A side is not positive.</exception>
  public Vector2 Size {
    get => _backend.Size;
    set
    {
      ArgumentOutOfRangeException.ThrowIfNegativeOrZero(value.X, nameof(value));
      ArgumentOutOfRangeException.ThrowIfNegativeOrZero(value.Y, nameof(value));
      _backend.Size = value;
    }
  }

  /// <summary>Whether the window that does not exist is minimized, when the game draws nothing.</summary>
  public bool IsMinimized {
    get => _backend.IsMinimized;
    set => _backend.IsMinimized = value;
  }

  /// <summary>Closes the game, as <see cref="Close" /> does.</summary>
  public void Dispose()
    => Close();

  /// <summary>Runs frames, or fewer of them when the game ends.</summary>
  /// <exception cref="InvalidOperationException">The game had already ended.</exception>
  public void Advance(int frames = 1) {
    ArgumentOutOfRangeException.ThrowIfNegativeOrZero(frames);
    Verify();
    for (; frames > 0 && IsRunning; frames--) RunFrame();
  }

  /// <summary>Runs frames until something happens, or none when it already did.</summary>
  /// <param name="condition">What to wait for, asked before each frame.</param>
  /// <param name="limit">Most time of the game to wait, which does not depend on the computer.</param>
  /// <param name="expression">Text of the condition, which the compiler gives.</param>
  /// <exception cref="TimeoutException">It did not happen within the limit.</exception>
  /// <exception cref="InvalidOperationException">The game ended before it.</exception>
  public void RunUntil(Func<bool> condition, TimeSpan limit,
    [CallerArgumentExpression(nameof(condition))]
    string? expression = null) {
    ArgumentNullException.ThrowIfNull(condition);
    var (start, first) = (Elapsed, FrameCount);
    while (!condition()) {
      var waited = string.Create(CultureInfo.InvariantCulture,
        $"{(Elapsed - start).TotalSeconds:0.###} s of the game, in {FrameCount - first} frames: {expression}");
      if (!IsRunning) { throw new InvalidOperationException($"The game ended before this happened, after {waited}"); }

      if (Elapsed - start >= limit) { throw new TimeoutException($"This did not happen after {waited}"); }

      RunFrame();
    }
  }

  /// <summary>
  ///   Changes the devices in the next frame, with what <see cref="InputState" /> has for it. Several changes are seen in
  ///   the same frame, in their order.
  /// </summary>
  /// <exception cref="InvalidOperationException">The game had already ended.</exception>
  public void Change(Action<InputState> change) {
    ArgumentNullException.ThrowIfNull(change);
    Verify();
    _backend.Change(change);
  }

  /// <summary>
  ///   Presses and releases keys and buttons, one after the other, with a frame for each change. A binding with modifiers
  ///   also presses them, and a button of the controller connects one when there is none. When the game ends in the middle,
  ///   the rest is not pressed.
  /// </summary>
  /// <exception cref="InvalidOperationException">The game had already ended.</exception>
  public void Press(params ReadOnlySpan<ButtonBinding> buttons) {
    Verify();
    foreach (var button in buttons) {
      Press(button, true);
      Press(button, false);
    }
  }

  /// <summary>Moves the pointer in a frame, with its left button held or not.</summary>
  /// <param name="position">Position from the top left of the window, in pixels.</param>
  /// <param name="isDown">Whether the button is held, which starts, continues, or ends a drag.</param>
  /// <exception cref="InvalidOperationException">The game had already ended.</exception>
  public void Point(Vector2 position, bool isDown = false) {
    Change(input =>
    {
      input.MovePointer(position, Size);
      if (input.IsDown(PointerButton.Left) != isDown) { input.SetButton(PointerButton.Left, isDown); }
    });
    Advance();
  }

  /// <summary>Moves the pointer to a place, and presses and releases its left button there.</summary>
  /// <param name="position">Position from the top left of the window, in pixels.</param>
  /// <exception cref="InvalidOperationException">The game had already ended.</exception>
  public void Click(Vector2 position) {
    Point(position);
    Press(PointerButton.Left, true);
    Press(PointerButton.Left, false);
  }

  /// <summary>Types a text in a frame.</summary>
  /// <exception cref="InvalidOperationException">
  ///   The game had already ended, or did not ask for text with <see cref="GameContext.SetTextInput" />, and a window would
  ///   not give it.
  /// </exception>
  public void Type(string text) {
    ArgumentNullException.ThrowIfNull(text);
    Verify();
    if (!_backend.IsTextEnabled) {
      throw new InvalidOperationException("The game does not wait for text. It asks for it with SetTextInput.");
    }

    Change(input => input.AddText(text));
    Advance();
  }

  /// <summary>Closes the window, as the player does, and releases everything. Nothing happens when the game had ended.</summary>
  public void Close() {
    if (!IsRunning) { return; }

    _backend.IsClosing = true;
    Run(_loop.Advance);
  }

  private void Press(ButtonBinding button, bool isDown) {
    if (!IsRunning) { return; } // What was pressed before can end the game, and nobody releases it.

    Change(input => Devices.Set(input, button, isDown));
    Advance();
  }

  private void Verify() {
    if (!IsRunning) { throw new InvalidOperationException("The game has ended."); }
  }

  private void RunFrame() {
    FrameCount++;
    Elapsed += _frameTime;
    Run(_loop.Advance);
  }

  /// <summary>Runs a part of the game, which ends when it returns false or fails.</summary>
  private void Run(Func<bool> part) {
    _backend.Enter();
    try {
      if (part()) { return; }

      IsRunning = false;
    }
    catch {
      IsRunning = false;
      _loop.Close(true);
      throw;
    }
    finally {
      if (IsRunning) { _backend.Leave(); }
    }

    try { _loop.Close(false); }
    finally { _backend.Leave(); }
  }
}
