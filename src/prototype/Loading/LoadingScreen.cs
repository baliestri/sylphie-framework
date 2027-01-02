// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Drawing;
using System.Numerics;
using Hecate.Assets;
using Hecate.Graphics;
using Hecate.Input;
using Hecate.Platform;

namespace Prototype.Loading;

/// <summary>Builds the logo in the window while a showcase loads, and then uncovers what the showcase draws.</summary>
/// <remarks>
///   The steps are the calls to <see cref="Wait{T}" /> and to <see cref="Step" />. The image of the overlay belongs to the
///   screen until <see cref="Finish" />.
/// </remarks>
/// <param name="window">Window of the showcase, still hidden. It appears with the first picture.</param>
/// <param name="input">Input of the showcase, which would otherwise not know about a controller that is already there.</param>
/// <param name="steps">How many steps the showcase has after its renderer.</param>
/// <param name="isShown">False for what nobody looks at, such as a capture, which then loads as if this did not exist.</param>
internal sealed class LoadingScreen(SdlWindow window, InputState input, int steps, bool isShown) {
  private const float LOGO_SECONDS = 0.15f; // To hide it.
  private const float COVER_SECONDS = 0.3f;
  private const float LONGEST_SECONDS = 0.05f; // A frame that takes longer does not make the blocks jump.

  private readonly static TimeSpan _slice = TimeSpan.FromMilliseconds(12); // Less than a frame at 60 Hz.
  private readonly static Vector4 _background = new(0x2C / 255f, 0x31 / 255f, 0x45 / 255f, 1); // As in the brand.

  /// <summary>
  ///   The first corner of the image, without an area. It is white here, and in the image of any interface, so a plain
  ///   rectangle uses it with both.
  /// </summary>
  private readonly static RectangleF _white = RectangleF.Empty;

  private readonly static Key[] _keys = Enum.GetValues<Key>();

  private readonly RenderFrame _frame = new();
  private readonly LoadingProgress _progress = new(steps);
  private readonly List<OverlayQuad> _quads = [];
  private float _cover = isShown ? 1 : 0;
  private HeadAssembly? _head;
  private ImageData? _image;
  private bool _isClosed;
  private float _logo = 1;
  private long _previous = Stopwatch.GetTimestamp();
  private SceneRenderer? _renderer;

  /// <summary>Shows the window and creates its device, which the showcase disposes.</summary>
  /// <exception cref="AssetException">The image of the screen is missing or is not valid.</exception>
  /// <exception cref="SdlException">The computer has no suitable graphics card.</exception>
  [SuppressMessage("ReSharper", "UnusedMember.Global",
    Justification = "Each showcase has its own copy, and one of them gives the picture.")]
  public GpuDevice CreateDevice()
    => CreateDevice(() => ImageLoader.Load(Path.Combine(AppContext.BaseDirectory, "Assets", "loading.png")));

  /// <summary>Shows the window with a picture that is not in a file, and creates its device.</summary>
  /// <param name="picture">Content of <c>loading.png</c>.</param>
  /// <exception cref="SdlException">The computer has no suitable graphics card.</exception>
  [SuppressMessage("ReSharper", "UnusedMember.Global",
    Justification = "Each showcase has its own copy, and only one of them gives the picture.")]
  public GpuDevice CreateDevice(ImageData picture)
    => CreateDevice(() => picture);

  private GpuDevice CreateDevice(Func<ImageData> load) {
    if (!isShown) {
      window.Show();
      return new GpuDevice(window);
    }

    using var setup = GpuDevice.Begin(window);
    _image = load();
    _head = new HeadAssembly(_image, LoadingImage.Head);
    var picture = new LoadingPicture(_image);
    DrawPicture(picture);
    window.Show();
    do {
      DrawPicture(picture); // Also right after the window appears, which forgets what was drawn before.
      Thread.Sleep(8); // Nothing else sets the pace without a renderer.
    } while (!setup.IsReady);

    _progress.SetDevice();
    return setup.Complete();
  }

  /// <summary>Creates the renderer, which the showcase disposes.</summary>
  /// <exception cref="AssetException">A shader is missing or is not valid.</exception>
  public SceneRenderer CreateRenderer(GpuDevice device) {
    var shaders = Path.Combine(AppContext.BaseDirectory, "Shaders");
    if (!isShown) { return new SceneRenderer(device, shaders); }

    using var setup = SceneRenderer.Begin(device, shaders);
    setup.SetOverlayImage(_image!);
    bool isLeft;
    do {
      DrawFrame(setup.RenderOverlay);
      isLeft = setup.Advance(_slice);
      _progress.SetRenderer(setup.Progress);
    } while (isLeft);

    return _renderer = setup.Complete();
  }

  /// <summary>
  ///   Starts a step in another thread, which can be before there is a device. It must not use the renderer. Without a
  ///   screen, it ends here.
  /// </summary>
  [SuppressMessage("ReSharper", "UnusedMember.Global",
    Justification = "Each showcase has its own copy, and the scene one has no steps.")]
  public Task<T> Begin<T>(Func<T> work)
    => isShown ? Task.Run(work) : Task.FromResult(work());

  /// <summary>Waits for a step, while the blocks go on falling.</summary>
  [SuppressMessage("ReSharper", "UnusedMember.Global",
    Justification = "Each showcase has its own copy, and the scene one has no steps.")]
  [SuppressMessage("ReSharper", "UnusedMethodReturnValue.Global",
    Justification = "Each showcase has its own copy, and one only waits for what its step changes.")]
  public T Wait<T>(Task<T> work) {
    Wait((Task)work);
    return work.GetAwaiter().GetResult();
  }

  /// <inheritdoc cref="Wait{T}" />
  [SuppressMessage("ReSharper", "MemberCanBePrivate.Global",
    Justification = "Each showcase has its own copy, and not all of them have a step without a result.")]
  public void Wait(Task work) {
    while (isShown &&
           !_isClosed &&
           !work.IsCompleted) DrawFrame(_renderer!.RenderOverlay);

    Step();
    work.GetAwaiter().GetResult(); // Throws what went wrong, if something did.
  }

  /// <summary>Sends something to the GPU in parts, with a frame of the blocks after each one.</summary>
  /// <param name="advance">Sends the next part, and returns true while there is something left to send.</param>
  [SuppressMessage("ReSharper", "UnusedMember.Global",
    Justification = "Each showcase has its own copy, and not all of them send something large.")]
  public void Send(Func<bool> advance) {
    while (advance())
      if (isShown && !_isClosed) { DrawFrame(_renderer!.RenderOverlay); }
  }

  /// <summary>Counts a step that the showcase did by itself, such as one that uses the renderer.</summary>
  [SuppressMessage("ReSharper", "MemberCanBePrivate.Global",
    Justification = "Each showcase has its own copy, and the scene one has no steps.")]
  public void Step() {
    _progress.Step();
    if (isShown && !_isClosed) { DrawFrame(_renderer!.RenderOverlay); }
  }

  /// <summary>
  ///   Waits until the last block is in its place, or until a key is pressed, and hides the logo. Returns false when the
  ///   user closed the window.
  /// </summary>
  public bool Finish() {
    if (!isShown) { return true; }

    _progress.Finish();
    while (!_isClosed &&
           _progress.Shown < 1 &&
           !Array.Exists(_keys, input.WasPressed)) DrawFrame(_renderer!.RenderOverlay);

    while (!_isClosed &&
           _logo > 0) _logo = MathF.Max(_logo - DrawFrame(_renderer!.RenderOverlay) / LOGO_SECONDS, 0);

    return !_isClosed;
  }

  /// <summary>Covers the first frames of the showcase, less in each one. Call it after everything else is in the frame.</summary>
  /// <param name="frame">Frame that will be drawn.</param>
  /// <param name="size">Size of the window, in pixels.</param>
  public void Cover(RenderFrame frame, Vector2 size) {
    if (_cover <= 0) { return; }

    frame.AddOverlay(CreateBackground(size, _cover));
    _cover -= GetSeconds() / COVER_SECONDS;
  }

  private static OverlayQuad CreateBackground(Vector2 size, float opacity) {
    var area = new RectangleF(0, 0, size.X, size.Y);
    return new OverlayQuad(area, _white, _background with { W = opacity }, area);
  }

  /// <summary>Returns a part of the image as the overlay asks for it, from 0 to 1.</summary>
  private static RectangleF GetSource(Rectangle part)
    => new((float)part.X / LoadingImage.Size.Width, (float)part.Y / LoadingImage.Size.Height,
      (float)part.Width / LoadingImage.Size.Width, (float)part.Height / LoadingImage.Size.Height);

  /// <summary>Returns the time since the previous frame.</summary>
  private float GetSeconds() {
    var now = Stopwatch.GetTimestamp();
    var seconds = (float)Stopwatch.GetElapsedTime(_previous, now).TotalSeconds;
    _previous = now;
    return MathF.Min(seconds, LONGEST_SECONDS);
  }

  /// <summary>Draws the screen without a graphics card.</summary>
  private void DrawPicture(LoadingPicture picture) {
    Advance();
    picture.Draw(window.PixelSize, _quads);
    window.ShowPicture(picture.Pixels, picture.Width, picture.Height);
  }

  private float DrawFrame(Func<RenderFrame, bool> render) {
    var seconds = Advance();
    _frame.Clear();
    foreach (var quad in _quads) _frame.AddOverlay(quad);

    if (!render(_frame)) { Thread.Sleep(16); }

    return seconds;
  }

  /// <summary>Reads the events and prepares the next image of the screen. Returns the time since the previous one.</summary>
  private float Advance() {
    var seconds = GetSeconds();
    input.BeginFrame();
    _isClosed |= !window.PumpEvents(input);
    _progress.Update(seconds);
    var size = window.PixelSize;
    var layout = LoadingLayout.Create(size);
    _quads.Clear();
    _quads.Add(CreateBackground(size, 1));
    _head!.Draw(_quads, layout.Head, _progress.Shown, _logo);
    _quads.Add(new OverlayQuad(layout.Name, GetSource(LoadingImage.Name), new Vector4(1, 1, 1, _logo),
      layout.Name));
    return seconds;
  }
}
