// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Diagnostics;
using Hecate.Assets;
using Hecate.Engine;
using Hecate.Graphics;
using Hecate.Hosting;
using Hecate.Input;

namespace Prototype.Images;

/// <summary>Shows images that stand in a scene, with each preset.</summary>
internal sealed class ImagesGame : Game {
  private const float STEP_SECONDS = 1 / 60f; // Of a capture.
  private const double WARMUP_SECONDS = 2;
  private const float SUN_SPEED = 45; // Degrees for each second.
  private const float FADE_SPEED = 0.6f;

  private readonly static ImagePreset[] _presets = Enum.GetValues<ImagePreset>();

  private readonly GameContext _context;
  private readonly Measurements _measurements = new();
  private readonly ImageOptions _options;
  private readonly Task<ModelData> _readModel;
  private readonly Task<(ImageFilter Filter, ImageData Data)[]> _readPictures;
  private readonly Task<TextureData[]> _readPlain;
  private ICamera[] _cameras = [];
  private ImageId[] _images = [];
  private bool _isStopped;
  private FrameSample? _last;
  private long _memory;
  private MeshId[] _meshes = [];
  private PreparedImages[] _prepared = [];
  private int _shown;
  private ImageStage? _stage;
  private Sunlight _sun;
  private TimeSpan _updating;

  /// <summary>Starts to read the files that do not depend on the graphics card.</summary>
  /// <param name="context">What the host gives.</param>
  /// <param name="options">What was asked for on the command line.</param>
  public ImagesGame(GameContext context, ImageOptions options) {
    (_context, _options, _sun) = (context, options, options.Sun);
    _shown = options.HasPerspective ? 1 : 0;
    _context.Loading.Steps = 6;
    _readPictures = _context.Loading.Begin(() => Pictures.Files.Select(picture => (picture.Filter,
      Data: ImageLoader.Load(Path.Combine(AppContext.BaseDirectory, "Assets", picture.File)))).ToArray());
    _readModel = _context.Loading.Begin(()
      => ModelLoader.Load(Path.Combine(AppContext.BaseDirectory, "Assets", "Models", Models.FILE)));
    _readPlain = _context.Loading.Begin(() => ReadTextures(TextureFormat.Rgba8Srgb));
  }

  /// <inheritdoc />
  public override void Load() {
    // A game chooses before it reads, so it never loads what the graphics card does not read.
    var format = _context.Graphics.Supports(_options.Texture) ? _options.Texture : TextureFormat.Rgba8Srgb;
    var readCompressed = _context.Loading.Begin(() => ReadTextures(format));
    var pictures = _context.Loading.Wait(_readPictures);
    _images = [.. pictures.Select(picture => _context.Graphics.AddImage(picture.Data, picture.Filter))];
    _context.Loading.Step();
    SendMeshes(readCompressed);
    _context.Loading.Step();
    Start(_options.Preset, _options.Opacity);
    foreach (var camera in _cameras) {
      camera.Turn(_options.Turns);
      camera.Zoom(_options.Zoom);
    }

    if (_options.Capture is { } path) {
      Capture(path);
      return;
    }

    Console.WriteLine($"1 to 9, 0, and T: {string.Join(", ", _presets).ToLowerInvariant()}. L: day or night. " +
                      "Left, right, up, down: move the sun. O, P: opacity. Q, E: turn. Wheel: zoom. " +
                      "K: change the camera. Space: stop the time. Escape: close.");
    if (_options.BenchmarkSeconds is not null) { _context.SetVerticalSync(false); }
  }

  /// <inheritdoc />
  public override void Update(in GameTime time) {
    var input = _context.Input;
    if (HasMeasured(time) ||
        input.WasPressed(Key.Escape)) {
      _context.Exit();
      return;
    }

    for (var index = 0; index < _presets.Length; index++)
      // The key after the one of the 9 is the 0, and there are no more numbers after it.
      if (input.WasPressed(index < 10 ? Key.Digit0 + (index + 1) % 10 : Key.T)) {
        Start(_presets[index], _stage!.Opacity);
      }

    if (input.WasPressed(Key.L)) { _sun = _sun with { IsNight = !_sun.IsNight }; }

    if (input.WasPressed(Key.Space)) { _isStopped = !_isStopped; }

    if (input.WasPressed(Key.K)) { _shown = (_shown + 1) % _cameras.Length; }

    var move = SUN_SPEED * time.Seconds;
    _sun = _sun.Move(GetAxis(Key.Left, Key.Right) * move, GetAxis(Key.Down, Key.Up) * move);
    _stage!.Opacity = Math.Clamp(_stage.Opacity + GetAxis(Key.O, Key.P) * FADE_SPEED * time.Seconds, 0, 1);
    var turn = (input.WasPressed(Key.E) ? 1 : 0) - (input.WasPressed(Key.Q) ? 1 : 0);
    foreach (var camera in _cameras) {
      camera.Turn(turn);
      camera.Zoom(input.Wheel);
      camera.Update(time.Seconds);
    }

    _memory = GC.GetAllocatedBytesForCurrentThread();
    var before = Stopwatch.GetTimestamp();
    if (!_isStopped) { _stage.Update(time.Seconds); }

    _updating = Stopwatch.GetElapsedTime(before);
  }

  /// <inheritdoc />
  public override void Draw(RenderFrame frame, in FrameView view) {
    var before = Stopwatch.GetTimestamp();
    Fill(frame, view.Aspect);
    _last = new FrameSample {
      Preparation = _updating + Stopwatch.GetElapsedTime(before), Images = frame.Billboards.Length
    };
  }

  /// <summary>Only the format that will be used is read.</summary>
  private static TextureData[] ReadTextures(TextureFormat read)
    => [
      .. Enum.GetValues<PreparedPicture>().Select(picture =>
      {
        var name = TextureFile.GetName(picture, read);
        return TextureFile.Read(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Assets", "Prepared", name)),
          name);
      })
    ];

  /// <summary>Counts the previous frame, which ends here. Returns whether there is nothing else to measure.</summary>
  private bool HasMeasured(in GameTime time) {
    if (_last is not { } sample ||
        _options.BenchmarkSeconds is not { } duration) { return false; }

    _last = null;
    var measured = time.Total.TotalSeconds - WARMUP_SECONDS;
    if (measured > 0) {
      _measurements.Add(sample with {
        Frame = time.Elapsed, Allocated = GC.GetAllocatedBytesForCurrentThread() - _memory,
        Statistics = _context.Statistics
      });
    }

    if (measured < duration) { return false; }

    Console.WriteLine(_measurements);
    return true;
  }

  private void Capture(string path) {
    foreach (var camera in _cameras) camera.Update(60);

    for (var step = 1; step <= _options.CaptureMilliseconds * 60L / 1000; step++) _stage!.Update(STEP_SECONDS);

    var frame = new RenderFrame();
    Fill(frame, (float)_options.Width / _options.Height);
    _context.Capture(frame, _options.Width, _options.Height, path);
    _context.Exit();
  }

  private void SendMeshes(Task<TextureData[]> readCompressed) {
    var graphics = _context.Graphics;
    var model = _context.Loading.Wait(_readModel);
    var models = Models.Sort(model);
    using var upload = graphics.BeginUpload(models, [.. model.Images.Select(graphics.AddImage)]);
    _meshes = [
      .. Shapes.CreateAll().Select(graphics.AddMesh),
      graphics.AddMesh(Shapes.CreateFloor(), _images[(int)Picture.Tiles]), .. _context.Loading.Send(upload)
    ];
    var fence = models[(int)Model.Fence];
    _prepared = [
      new PreparedImages(_images[(int)Picture.Fern], _images[(int)Picture.Plants], _meshes[3 + (int)Model.Fence]),
      SendTextures(_context.Loading.Wait(_readPlain), fence),
      SendTextures(_context.Loading.Wait(readCompressed), fence)
    ];
  }

  /// <summary>Images of all the kinds are the same for the renderer from here on.</summary>
  private PreparedImages SendTextures(TextureData[] textures, MeshData fence) {
    var graphics = _context.Graphics;
    var fern = graphics.AddImage(textures[(int)PreparedPicture.Fern]);
    using var sharp = graphics.BeginImageUpload([
      textures[(int)PreparedPicture.Plants], textures[(int)PreparedPicture.Fence]
    ], ImageFilter.Nearest);
    var others = _context.Loading.Send(sharp);
    return new PreparedImages(fern, others[0], graphics.AddMesh(fence, others[1]));
  }

  /// <summary>Goes to a preset, with new cameras that receive the same commands.</summary>
  private void Start(ImagePreset preset, float opacity) {
    var target = ImageStage.GetTarget(preset);
    _cameras = [new OrbitCamera { Target = target }, new PerspectiveCamera { Target = target }];
    foreach (var camera in _cameras) camera.Zoom(ImageStage.GetDefaultZoom(preset));

    _stage = new ImageStage(_meshes, _images, _prepared, preset, _options.Cost) { Opacity = opacity };
  }

  private void Fill(RenderFrame frame, float aspect) {
    var camera = _cameras[_shown];
    frame.View = camera.View;
    frame.Projection = camera.GetProjection(aspect);
    _stage!.Fill(frame, camera, _sun);
  }

  private float GetAxis(Key negative, Key positive)
    => (_context.Input.IsDown(positive) ? 1 : 0) - (_context.Input.IsDown(negative) ? 1 : 0);
}
