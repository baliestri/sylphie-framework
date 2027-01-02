// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Hecate.Assets;
using Hecate.Graphics;
using Hecate.Hosting;
using Hecate.Input;

namespace Hecate.Tests.Hosting;

/// <summary>A computer without a window, whose time only passes when something waits or draws.</summary>
internal sealed class FakeBackend : IGameBackend, IGameWindow {
  /// <summary>What was created, drawn, and released, in order.</summary>
  public List<string> Log { get; } = [];

  public FakeGraphics Graphics { get; } = new();

  /// <summary>Time that the next frames take.</summary>
  public TimeSpan FrameTime { get; set; } = TimeSpan.FromMilliseconds(10);

  /// <summary>Name of what fails, as in the log, or null.</summary>
  public string? Failing { get; set; }

  /// <summary>Called when the events are read, with the state to change.</summary>
  public Action<InputState>? OnPump { get; set; }

  public bool IsClosing { get; set; }
  public Exception? Failure { get; set; }
  public ImageData? Overlay { get; private set; }
  public int Frames { get; private set; }
  public int Waits { get; private set; }

  /// <summary>Rectangles of the overlay in the last frame.</summary>
  public int OverlayCount { get; private set; }

  public TimeSpan Now { get; private set; }

  public void Wait(TimeSpan time) {
    Waits++;
    Now += time;
  }

  public void WaitFor(Task work) { }

  public IGameWindow OpenWindow(GameOptions options)
    => Create("window", this);

  public bool IsMinimized { get; set; }
  public Vector2 Size => new(200, 100);

  public void Show()
    => Log.Add("show");

  public void ShowPicture(ReadOnlySpan<byte> pixels, int width, int height)
    => Assert.Equal(width * height * 4, pixels.Length);

  public bool PumpEvents(InputState input) {
    OnPump?.Invoke(input);
    return !IsClosing;
  }

  public void SetTextInput(bool isEnabled)
    => Log.Add($"text {isEnabled}");

  public void Rumble(float strong, float weak, float seconds)
    => Log.Add("rumble");

  public string GetLabel(ButtonBinding binding, GamepadFamily family)
    => "label";

  public IGameSound OpenSound(Action<Span<float>> read)
    => Create("sound", new Sound(this));

  public IGameDeviceSetup BeginDevice()
    => new DeviceSetup(this);

  public void Dispose()
    => Release("-window");

  private bool Render(RenderFrame frame) {
    Frames++;
    OverlayCount = frame.Overlay.Length;
    Now += FrameTime;
    return true;
  }

  private T Create<T>(string name, T part) {
    if (string.Equals(Failing, name, StringComparison.Ordinal)) { throw new InvalidOperationException(name); }

    Log.Add(name);
    return part;
  }

  private void Release(string name) {
    Log.Add(name);
    if (string.Equals(Failing, name, StringComparison.Ordinal)) { throw new InvalidOperationException(name); }
  }

  private sealed class Sound(FakeBackend backend) : IGameSound {
    public Exception? Failure => backend.Failure;

    public void Dispose()
      => backend.Release("-sound");
  }

  private sealed class DeviceSetup(FakeBackend backend) : IGameDeviceSetup {
    private int _steps;

    public bool IsReady => ++_steps > 2;

    public void Dispose()
      => backend.Log.Add("-setup");

    public IGameDevice Complete()
      => backend.Create("device", new Device(backend));
  }

  private sealed class Device(FakeBackend backend) : IGameDevice {
    public void Dispose()
      => backend.Release("-device");

    public void SetVerticalSync(bool isEnabled)
      => backend.Log.Add($"sync {isEnabled}");

    public IGameRendererSetup BeginRenderer()
      => new RendererSetup(backend);
  }

  private sealed class RendererSetup(FakeBackend backend) : IGameRendererSetup {
    public float Progress { get; private set; }

    public void Dispose() { }

    public bool Advance(TimeSpan time)
      => (Progress += 0.5f) < 1;

    public void SetOverlayImage(ImageData image)
      => backend.Overlay = image;

    public bool RenderOverlay(RenderFrame frame)
      => backend.Render(frame);

    public IGameRenderer Complete()
      => backend.Create("renderer", new Renderer(backend));
  }

  private sealed class Renderer(FakeBackend backend) : IGameRenderer {
    public IGraphicsResources Resources => backend.Graphics;
    public RenderStatistics Statistics => default;

    public void Dispose()
      => backend.Release("-renderer");

    public void SetOverlayImage(ImageData image)
      => backend.Overlay = image;

    public bool Render(RenderFrame frame)
      => backend.Render(frame);

    public bool RenderOverlay(RenderFrame frame)
      => backend.Render(frame);

    public void Capture(RenderFrame frame, int width, int height, string path)
      => backend.Log.Add($"capture {path}");
  }
}
