// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Diagnostics;
using System.Numerics;
using Hecate.Assets;
using Hecate.Graphics;
using Hecate.Input;
using Hecate.Platform;

namespace Hecate.Hosting;

/// <summary>A real window, with a graphics card, sound, and the time of the computer.</summary>
internal sealed class SdlBackend : IGameBackend {
  public TimeSpan Now => Stopwatch.GetElapsedTime(0);

  public void Wait(TimeSpan time)
    => Thread.Sleep(time);

  // The window has to go on in the meantime.
  public void WaitFor(Task work) { }

  public IGameWindow OpenWindow(GameOptions options)
    => new Window(new SdlWindow(options.Width, options.Height, options.Title, true));

  private sealed class Window(SdlWindow window) : IGameWindow {
    public bool IsMinimized => window.IsMinimized;
    public Vector2 Size => window.PixelSize;

    public void Dispose()
      => window.Dispose();

    public void Show()
      => window.Show();

    public void ShowPicture(ReadOnlySpan<byte> pixels, int width, int height)
      => window.ShowPicture(pixels, width, height);

    public bool PumpEvents(InputState input)
      => window.PumpEvents(input);

    public void SetTextInput(bool isEnabled)
      => window.SetTextInput(isEnabled);

    public void Rumble(float strong, float weak, float seconds)
      => window.Rumble(strong, weak, seconds);

    public string GetLabel(ButtonBinding binding, GamepadFamily family)
      => window.GetLabel(binding, family);

    public IGameSound OpenSound(Action<Span<float>> read)
      => new Sound(new AudioOutput(window, read));

    public IGameDeviceSetup BeginDevice()
      => new DeviceSetup(GpuDevice.Begin(window));
  }

  private sealed class Sound(AudioOutput output) : IGameSound {
    public Exception? Failure => output.Failure;

    public void Dispose()
      => output.Dispose();
  }

  private sealed class DeviceSetup(GpuDeviceSetup setup) : IGameDeviceSetup {
    public bool IsReady => setup.IsReady;

    public void Dispose()
      => setup.Dispose();

    public IGameDevice Complete()
      => new Device(setup.Complete());
  }

  private sealed class Device(GpuDevice device) : IGameDevice {
    public void Dispose()
      => device.Dispose();

    public void SetVerticalSync(bool isEnabled)
      => device.SetVerticalSync(isEnabled);

    public IGameRendererSetup BeginRenderer()
      => new RendererSetup(SceneRenderer.Begin(device, Path.Combine(AppContext.BaseDirectory, "Shaders")));
  }

  private sealed class RendererSetup(Graphics.RendererSetup setup) : IGameRendererSetup {
    public float Progress => setup.Progress;

    public void Dispose()
      => setup.Dispose();

    public bool Advance(TimeSpan time)
      => setup.Advance(time);

    public void SetOverlayImage(ImageData image)
      => setup.SetOverlayImage(image);

    public bool RenderOverlay(RenderFrame frame)
      => setup.RenderOverlay(frame);

    public IGameRenderer Complete()
      => new Renderer(setup.Complete());
  }

  private sealed class Renderer(SceneRenderer renderer) : IGameRenderer {
    public IGraphicsResources Resources => renderer;
    public RenderStatistics Statistics => renderer.Statistics;

    public void Dispose()
      => renderer.Dispose();

    public void SetOverlayImage(ImageData image)
      => renderer.SetOverlayImage(image);

    public bool Render(RenderFrame frame)
      => renderer.Render(frame);

    public bool RenderOverlay(RenderFrame frame)
      => renderer.RenderOverlay(frame);

    public void Capture(RenderFrame frame, int width, int height, string path)
      => renderer.Capture(frame, width, height, path);
  }
}
