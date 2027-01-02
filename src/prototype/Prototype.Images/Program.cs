// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Diagnostics;
using Hecate.Assets;
using Hecate.Engine;
using Hecate.Graphics;
using Hecate.Input;
using Hecate.Platform;
using Prototype.Images;
using Prototype.Loading;

const float STEP_SECONDS = 1 / 60f; // Of a capture.
const double WARMUP_SECONDS = 2;
const float SUN_SPEED = 45; // Degrees for each second.
const float FADE_SPEED = 0.6f;

try {
  var options = ImageOptions.Parse(args);
  using var window = new SdlWindow(options.Width, options.Height, "Hecate - Images", true);
  var input = new InputState();
  var loading = new LoadingScreen(window, input, 6, options.Capture is null && options.BenchmarkSeconds is null);
  var readPictures = loading.Begin(() => Pictures.Files.Select(picture => (picture.Filter,
    Data: ImageLoader.Load(Path.Combine(AppContext.BaseDirectory, "Assets", picture.File)))).ToArray());
  var readModel = loading.Begin(() => ModelLoader.Load(Path.Combine(AppContext.BaseDirectory, "Assets", "Models",
    Models.FILE)));
  using var device = loading.CreateDevice();
  // A game chooses before it reads, so it never loads what the graphics card does not read.
  var format = device.Supports(options.Texture) ? options.Texture : TextureFormat.Rgba8Srgb;
  var readPlain = loading.Begin(() => ReadTextures(TextureFormat.Rgba8Srgb));
  var readCompressed = loading.Begin(() => ReadTextures(format));
  using var renderer = loading.CreateRenderer(device);
  var pictures = loading.Wait(readPictures);
  var images = pictures.Select(picture => renderer.AddImage(picture.Data, picture.Filter)).ToArray();
  loading.Step();
  var (meshes, prepared) = SendMeshes();
  loading.Step();
  var frame = new RenderFrame();
  var sun = options.Sun;
  var (stage, cameras) = Start(options.Preset, options.Opacity);
  var shown = options.HasPerspective ? 1 : 0;
  foreach (var camera in cameras) {
    camera.Turn(options.Turns);
    camera.Zoom(options.Zoom);
  }

  if (options.Capture is { } path) {
    foreach (var camera in cameras) camera.Update(60);

    for (var step = 1; step <= options.CaptureMilliseconds * 60L / 1000; step++) stage.Update(STEP_SECONDS);

    PrepareFrame((float)options.Width / options.Height);
    renderer.Capture(frame, options.Width, options.Height, path);
    return 0;
  }

  if (!loading.Finish()) { return 0; }

  var presets = Enum.GetValues<ImagePreset>();
  Console.WriteLine($"1 to 9, 0, and T: {string.Join(", ", presets).ToLowerInvariant()}. L: day or night. " +
                    "Left, right, up, down: move the sun. O, P: opacity. Q, E: turn. Wheel: zoom. " +
                    "K: change the camera. Space: stop the time. Escape: close.");
  var measurements = new Measurements();
  var isStopped = false;
  if (options.BenchmarkSeconds is not null) { device.SetVerticalSync(false); }

  var start = Stopwatch.GetTimestamp();
  var previous = start;
  FrameSample? last = null;
  while (true) {
    var now = Stopwatch.GetTimestamp();
    var elapsed = Stopwatch.GetElapsedTime(previous, now);
    previous = now;
    if (last is { } sample &&
        options.BenchmarkSeconds is { } duration) {
      var measured = Stopwatch.GetElapsedTime(start, now).TotalSeconds - WARMUP_SECONDS;
      if (measured > 0) { measurements.Add(sample with { Frame = elapsed }); }

      if (measured >= duration) {
        Console.WriteLine(measurements);
        return 0;
      }
    }

    input.BeginFrame();
    if (!window.PumpEvents(input) ||
        input.WasPressed(Key.Escape)) { return 0; }

    var seconds = MathF.Min((float)elapsed.TotalSeconds, 0.1f);
    for (var index = 0; index < presets.Length; index++)
      // The key after the one of the 9 is the 0, and there are no more numbers after it.
      if (input.WasPressed(index < 10 ? Key.Digit0 + (index + 1) % 10 : Key.T)) {
        (stage, cameras) = Start(presets[index], stage.Opacity);
      }

    if (input.WasPressed(Key.L)) { sun = sun with { IsNight = !sun.IsNight }; }

    if (input.WasPressed(Key.Space)) { isStopped = !isStopped; }

    if (input.WasPressed(Key.K)) { shown = (shown + 1) % cameras.Length; }

    var move = SUN_SPEED * seconds;
    sun = sun.Move(GetAxis(Key.Left, Key.Right) * move, GetAxis(Key.Down, Key.Up) * move);
    stage.Opacity = Math.Clamp(stage.Opacity + GetAxis(Key.O, Key.P) * FADE_SPEED * seconds, 0, 1);
    var turn = (input.WasPressed(Key.E) ? 1 : 0) - (input.WasPressed(Key.Q) ? 1 : 0);
    foreach (var camera in cameras) {
      camera.Turn(turn);
      camera.Zoom(input.Wheel);
      camera.Update(seconds);
    }

    var size = window.PixelSize;
    var memory = GC.GetAllocatedBytesForCurrentThread();
    var before = Stopwatch.GetTimestamp();
    if (!isStopped) { stage.Update(seconds); }

    PrepareFrame(size.X / size.Y);
    var preparation = Stopwatch.GetElapsedTime(before);
    loading.Cover(frame, size);
    if (!renderer.Render(frame)) { Thread.Sleep(16); }

    last = new FrameSample {
      Preparation = preparation, Allocated = GC.GetAllocatedBytesForCurrentThread() - memory,
      Images = frame.Billboards.Length, Statistics = renderer.Statistics
    };
  }

  // Only the format that will be used is read.
  TextureData[] ReadTextures(TextureFormat read) {
    return [
      .. Enum.GetValues<PreparedPicture>().Select(picture =>
      {
        var name = TextureFile.GetName(picture, read);
        return TextureFile.Read(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Assets", "Prepared", name)),
          name);
      })
    ];
  }

  // Images of all the kinds are the same for the renderer from here on.
  PreparedImages SendTextures(TextureData[] textures, MeshData fence) {
    var fern = renderer.AddImage(textures[(int)PreparedPicture.Fern]);
    using var sharp = renderer.BeginImageUpload([
      textures[(int)PreparedPicture.Plants], textures[(int)PreparedPicture.Fence]
    ], ImageFilter.Nearest);
    loading.Send(sharp.Advance);
    var others = sharp.Complete();
    return new PreparedImages(fern, others[0], renderer.AddMesh(fence, others[1]));
  }

  (IReadOnlyList<MeshId> Meshes, PreparedImages[] Prepared) SendMeshes() {
    var model = loading.Wait(readModel);
    var models = Models.Sort(model);
    using var upload = renderer.BeginUpload(models, [.. model.Images.Select(renderer.AddImage)]);
    while (upload.Advance()) {
      // They are small enough for the window to wait.
    }

    MeshId[] sent = [
      .. Shapes.CreateAll().Select(renderer.AddMesh),
      renderer.AddMesh(Shapes.CreateFloor(), images[(int)Picture.Tiles]), .. upload.Complete()
    ];
    var fence = models[(int)Model.Fence];
    return (sent, [
      new PreparedImages(images[(int)Picture.Fern], images[(int)Picture.Plants], sent[3 + (int)Model.Fence]),
      SendTextures(loading.Wait(readPlain), fence), SendTextures(loading.Wait(readCompressed), fence)
    ]);
  }

  // Both cameras receive the same commands, so going from one to the other keeps the turn and the zoom.
  (ImageStage Stage, ICamera[] Cameras) Start(ImagePreset preset, float opacity) {
    var target = ImageStage.GetTarget(preset);
    ICamera[] views = [new OrbitCamera { Target = target }, new PerspectiveCamera { Target = target }];
    foreach (var view in views) view.Zoom(ImageStage.GetDefaultZoom(preset));

    return (new ImageStage(meshes, images, prepared, preset, options.Cost) { Opacity = opacity }, views);
  }

  void PrepareFrame(float aspect) {
    var camera = cameras[shown];
    frame.Clear();
    frame.View = camera.View;
    frame.Projection = camera.GetProjection(aspect);
    stage.Fill(frame, camera, sun);
  }

  float GetAxis(Key negative, Key positive) {
    return (input.IsDown(positive) ? 1 : 0) - (input.IsDown(negative) ? 1 : 0);
  }
}
catch (Exception error) when (error is FormatException or AssetException or SdlException) {
  Console.Error.WriteLine(error.Message);
  return 1;
}
