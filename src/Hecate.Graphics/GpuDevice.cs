// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using Hecate.Assets;
using Hecate.Platform;
using SDL;

namespace Hecate.Graphics;

/// <summary>Direct3D 12 device bound to one window. Dispose the renderer first, then the device, then the window.</summary>
public sealed unsafe partial class GpuDevice : IDisposable {
#if DEBUG
  private const bool DEBUG_MODE = true;
#else
  private const bool DEBUG_MODE = false;
#endif

  private readonly SdlWindow _window;
  private SDL_GPUDevice* _handle;
  private bool _hasRenderer;
  private bool _hasWindow;
  private bool _isDisposed;

  /// <summary>Creates the device of a window, with VSync on.</summary>
  /// <exception cref="SdlException">The computer has no suitable graphics card.</exception>
  [SuppressMessage("ReSharper", "UnusedMember.Global",
    Justification = "For a program without Hecate.Hosting, which creates it in parts.")]
  public GpuDevice(SdlWindow window) : this(Attach(window), CreateHandle) { }

  /// <summary>Ends the creation of the device of a window that is already attached.</summary>
  internal GpuDevice(SdlWindow window, Func<nint> getHandle) {
    _window = window;
    try {
      _handle = (SDL_GPUDevice*)getHandle();
      _window.Claim();
      if (!SDL3.SDL_ClaimWindowForGPUDevice(_handle, _window.Handle)) {
        throw SdlException.FromLastError("SDL_ClaimWindowForGPUDevice");
      }

      _hasWindow = true;
      SetVerticalSync(true);
    }
    catch {
      Dispose();
      throw;
    }
  }

  /// <summary>What was done for the current frame, which the parts of the renderer count as they draw.</summary>
  internal RenderStatistics Statistics;

  internal SDL_GPUDevice* Handle {
    get
    {
      Verify();
      return _handle;
    }
  }

  internal SDL_Window* Window => _window.Handle;
  internal Vector2 WindowSize => _window.PixelSize;
  internal bool IsMinimized => _window.IsMinimized;

  /// <inheritdoc />
  public void Dispose() {
    _window.VerifyThread();
    if (_isDisposed) { return; }

    if (_hasRenderer) { throw new InvalidOperationException("Dispose the renderer before its GPU device."); }

    if (_hasWindow) {
      SDL3.SDL_ReleaseWindowFromGPUDevice(_handle, _window.Handle);
      _hasWindow = false;
    }

    if (_handle is not null) {
      SDL3.SDL_DestroyGPUDevice(_handle);
      _handle = null;
    }

    _window.DetachDevice();
    _isDisposed = true;
  }

  /// <summary>
  ///   Starts to create the device of a window in another thread, which takes more than half a second, so that the window
  ///   can show <see cref="SdlWindow.ShowPicture">pictures</see> in the meantime.
  /// </summary>
  public static GpuDeviceSetup Begin(SdlWindow window)
    => new(Attach(window));

  /// <summary>Chooses between waiting for the screen and drawing as fast as possible.</summary>
  public void SetVerticalSync(bool isEnabled) {
    const SDL_GPUSwapchainComposition COMPOSITION = SDL_GPUSwapchainComposition.SDL_GPU_SWAPCHAINCOMPOSITION_SDR;
    var mode = isEnabled
      ? SDL_GPUPresentMode.SDL_GPU_PRESENTMODE_VSYNC
      : SDL_GPUPresentMode.SDL_GPU_PRESENTMODE_IMMEDIATE;
    if (!SDL3.SDL_SetGPUSwapchainParameters(Handle, _window.Handle, COMPOSITION, mode)) {
      throw SdlException.FromLastError("SDL_SetGPUSwapchainParameters");
    }
  }

  /// <summary>Returns whether the graphics card reads a format, so that a game can choose which textures to load.</summary>
  /// <remarks>It says nothing about how fast that is. With Direct3D 12, every graphics card reads all of them.</remarks>
  /// <exception cref="ArgumentOutOfRangeException">There is no such format.</exception>
  public bool Supports(TextureFormat format)
    => SDL3.SDL_GPUTextureSupportsFormat(Handle, TextureLayout.Get(format, nameof(format)).Format,
      SDL_GPUTextureType.SDL_GPU_TEXTURETYPE_2D, SDL_GPUTextureUsageFlags.SDL_GPU_TEXTUREUSAGE_SAMPLER);

  /// <summary>Creates what has nothing to do with the window, in any thread.</summary>
  internal static nint CreateHandle() {
    var handle = SDL3.SDL_CreateGPUDevice(SDL_GPUShaderFormat.SDL_GPU_SHADERFORMAT_DXIL, DEBUG_MODE, "direct3d12");
    return handle is not null ? (nint)handle : throw SdlException.FromLastError("SDL_CreateGPUDevice");
  }

  private static SdlWindow Attach(SdlWindow window) {
    ArgumentNullException.ThrowIfNull(window);
    window.AttachDevice();
    return window;
  }

  internal void Verify() {
    _window.Verify();
    ObjectDisposedException.ThrowIf(_isDisposed, this);
  }

  internal void AttachRenderer() {
    Verify();
    if (_hasRenderer) { throw new InvalidOperationException("The device already has a renderer."); }

    _hasRenderer = true;
  }

  internal void DetachRenderer()
    => _hasRenderer = false;
}
