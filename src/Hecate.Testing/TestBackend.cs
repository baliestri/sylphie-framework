// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Globalization;
using System.Numerics;
using Hecate.Assets;
using Hecate.Graphics;
using Hecate.Hosting;
using Hecate.Input;

namespace Hecate.Testing;

/// <summary>A computer without devices. Its time only passes when the events are read, once in each frame.</summary>
internal sealed class TestBackend(Vector2 size, TestOptions settings) : IGameBackend, IGameWindow {
  private readonly List<Action<InputState>> _changes = [];
  private TestSound? _sound;
  private int? _thread;

  internal ReadOnlySpan<float> Audio => _sound is null ? [] : _sound.Samples;
  internal RenderFrame? Frame { get; private set; }
  internal bool IsClosing { get; set; }
  internal bool IsTextEnabled { get; private set; }

  public TimeSpan Now { get; private set; }

  // The time of each frame is already the one that the test chose.
  public void Wait(TimeSpan time) { }

  /// <summary>Waits without running frames, whose number would depend on the computer.</summary>
  public void WaitFor(Task work) {
    if (!((IAsyncResult)work).AsyncWaitHandle.WaitOne(settings.WorkLimit)) {
      throw new TimeoutException(
        string.Create(CultureInfo.InvariantCulture,
          $"A work of the loading did not end in {settings.WorkLimit.TotalSeconds} s of the computer."));
    }
  }

  public IGameWindow OpenWindow(GameOptions options)
    => this;

  public Vector2 Size { get; set; } = size;
  public bool IsMinimized { get; set; }

  public void Show() { }

  public void ShowPicture(ReadOnlySpan<byte> pixels, int width, int height) { }

  public bool PumpEvents(InputState input) {
    Now += settings.FrameTime;
    Action<InputState>[] changes = [.. _changes];
    _changes.Clear();
    foreach (var change in changes) change(input);

    _sound?.Play(settings.FrameTime);
    return !IsClosing;
  }

  public void SetTextInput(bool isEnabled)
    => IsTextEnabled = isEnabled;

  public void Rumble(float strong, float weak, float seconds) { }

  /// <summary>Returns a name that does not depend on the keyboard of the computer.</summary>
  public string GetLabel(ButtonBinding binding, GamepadFamily family)
    => binding.ToString();

  public IGameSound OpenSound(Action<Span<float>> read)
    => _sound = new TestSound(read);

  public IGameDeviceSetup BeginDevice()
    => new Device(this);

  public void Dispose() { }

  internal void Change(Action<InputState> change)
    => _changes.Add(change);

  /// <summary>Starts to run the game in this thread, which is the one of the window until it leaves.</summary>
  internal void Enter()
    => _thread = Environment.CurrentManagedThreadId;

  internal void Leave()
    => _thread = null;

  /// <summary>Checks what the real objects check, because a game would only fail later, on Windows.</summary>
  /// <exception cref="InvalidOperationException">The game is running in another thread.</exception>
  internal void VerifyThread() {
    if (_thread is { } thread &&
        thread != Environment.CurrentManagedThreadId) {
      throw new InvalidOperationException("Only the thread of the window can use the graphics card.");
    }
  }

  /// <summary>Every part between the window and the renderer, which are ready at once.</summary>
  private sealed class Device(TestBackend backend) : IGameDeviceSetup, IGameDevice, IGameRendererSetup, IGameRenderer {
    private readonly TestGraphics _graphics = new(backend);

    public void SetVerticalSync(bool isEnabled) { }

    public IGameRendererSetup BeginRenderer()
      => this;

    public bool IsReady => true;

    public void Dispose() { }

    IGameDevice IGameDeviceSetup.Complete()
      => this;

    public IGraphicsResources Resources => _graphics;
    public RenderStatistics Statistics => default;

    public bool Render(RenderFrame frame) {
      _graphics.Verify(frame);
      backend.Frame = frame;
      return true;
    }

    public void Capture(RenderFrame frame, int width, int height, string path)
      => throw new NotSupportedException("A test has no graphics card to draw an image with.");

    public float Progress => 1;

    public bool Advance(TimeSpan time)
      => false;

    IGameRenderer IGameRendererSetup.Complete()
      => this;

    public void SetOverlayImage(ImageData image)
      => TestGraphics.Verify(image);

    public bool RenderOverlay(RenderFrame frame)
      => true;
  }
}
