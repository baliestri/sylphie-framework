// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Diagnostics;
using System.Numerics;
using Hecate.Assets;
using Hecate.Engine;
using Hecate.Graphics;
using Hecate.Input;
using Hecate.Platform;
using Hecate.UI;
using Prototype.Assets;
using Prototype.Assets.Interface;
using Prototype.Assets.Originals;
using Prototype.Assets.Packs;
using Prototype.Assets.Scenes;
using Prototype.Loading;

const string PACK = "assets.hpak";
const float LONGEST_SECONDS = 0.1f;

try {
  var options = Options.Parse(args);
  var isPlayed = options.Capture is null && options.Measure is null;
  using var file = options.Originals is null ? OpenPack() : null;
  // The thread of the window waits here and below, because what follows an await could run in another one.
  var source = file is null
    ? CreateOriginals(options.Originals!)
    : new PackSource(PackReader.OpenAsync(file).GetAwaiter().GetResult());

  using var window = new SdlWindow(options.Width, options.Height, "Hecate - Scenes from a pack", true);
  var input = new InputState();
  var loading = new LoadingScreen(window, input, 1, isPlayed);
  var set = new AssetSet();
  var getInterface = source.AddInterface(set, ShowcaseTheme.Pictures);
  var readInterface = set.LoadAsync();
  using var device = loading.CreateDevice(source.LoadPictureAsync(CancellationToken.None).AsTask().GetAwaiter()
    .GetResult());
  using var renderer = loading.CreateRenderer(device);
  loading.Wait(readInterface);

  using var switcher = new SceneSwitcher(source, TextureChoice.Create(options.Texture, device.Supports),
    new RendererGpu(renderer));
  var fonts = ShowcaseTheme.CreateAtlas(getInterface());
  var canvas = new Canvas(fonts);
  var player = ShowcaseActions.CreatePlayer(input);
  var state = new PanelState(file is null ? "The original files" : $"{PACK}, {Texts.GetSize(file.Length)}");
  var panel = new PackPanel(fonts, player, state, window.GetLabel, switcher.Request);
  var frame = new RenderFrame();
  var view = new SceneView(switcher);

  if (options.Capture is { } path) {
    switcher.Request(options.Scene);
    while (switcher.Current is null) {
      switcher.Advance();
      if (switcher.Error is { } error) { throw new AssetException(error); }

      Thread.Sleep(1);
    }

    // With the panel, the second frame has what the first one only measured.
    for (var step = 0; step < 2; step++) PrepareFrame(new Vector2(options.Width, options.Height), 1, options.HasPanel);

    renderer.Capture(frame, options.Width, options.Height, path);
    return 0;
  }

  if (!loading.Finish()) { return 0; }

  var measurements = options.Measure is { } count ? new LoadMeasurements(switcher, count) : null;
  if (measurements is null) {
    switcher.Request(options.Scene);
    Console.WriteLine("1, 2: scene. Q, E: turn. Wheel: zoom. Escape: close.");
  }
  else { device.SetVerticalSync(false); }

  var previous = Stopwatch.GetTimestamp();
  while (true) {
    var now = Stopwatch.GetTimestamp();
    var elapsed = Stopwatch.GetElapsedTime(previous, now);
    previous = now;
    player.State.BeginFrame();
    if (!window.PumpEvents(player.State)) { return 0; }

    if (measurements?.Advance(elapsed) == false) {
      Console.WriteLine(measurements);
      return 0;
    }

    switcher.Advance();
    if (measurements is not null &&
        switcher.Error is { } error) { throw new AssetException(error); }

    PrepareFrame(window.PixelSize, MathF.Min((float)elapsed.TotalSeconds, LONGEST_SECONDS), true);
    if (panel.IsQuitting) { return 0; }

    loading.Cover(frame, window.PixelSize);
    if (!renderer.Render(frame)) { Thread.Sleep(16); }
  }

  void PrepareFrame(Vector2 size, float seconds, bool hasPanel) {
    player.Update(seconds);
    if (hasPanel) {
      if (fonts.Update(size.Y, seconds)) { renderer.SetOverlayImage(fonts.Image); }

      state.Update(switcher);
      panel.Update(size, seconds);
    }

    frame.Clear();
    if (view.Stage is { } stage) {
      MoveCamera(stage.Camera, seconds);
      frame.View = stage.Camera.View;
      frame.Projection = stage.Camera.GetProjection(size.X / size.Y);
      stage.Fill(frame);
    }

    if (!hasPanel) { return; }

    canvas.Begin(size);
    panel.Draw(canvas);
    CanvasExtractor.Extract(canvas, frame);
  }

  void MoveCamera(OrbitCamera camera, float seconds) {
    if (player.WasPressed(ShowcaseActions.TurnLeft)) { camera.Turn(-1); }

    if (player.WasPressed(ShowcaseActions.TurnRight)) { camera.Turn(1); }

    if (!panel.IsPointerOver) { camera.Zoom(player.Read(ShowcaseActions.Zoom)); }

    camera.Update(seconds);
  }
}
catch (Exception error) when (error is FormatException or AssetException or SdlException or NotSupportedException) {
  Console.Error.WriteLine(error.Message);
  return 1;
}

static PackFile OpenPack() {
  var path = Path.Combine(AppContext.BaseDirectory, PACK);
  try { return new PackFile(path); }
  catch (Exception error) when (error is IOException or UnauthorizedAccessException) {
    throw new AssetException($"Cannot open the pack: {error.Message}", error);
  }
}

static IAssetSource CreateOriginals(string directory) {
  if (OriginalReaders.AreIncluded) { return new OriginalSource(directory); }

  throw new NotSupportedException(
    "--source files: this program was built without what reads them, so it only has the pack.");
}
