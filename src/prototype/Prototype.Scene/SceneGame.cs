// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Hecate.Assets;
using Hecate.Engine;
using Hecate.Graphics;
using Hecate.Hosting;
using Hecate.Input;

namespace Prototype.Scene;

/// <summary>Goes from one scene to the other, with a board of blocks to paint.</summary>
/// <param name="context">What the host gives.</param>
/// <param name="options">What was asked for on the command line.</param>
internal sealed class SceneGame(GameContext context, SceneOptions options) : Game {
  private const double WARMUP_SECONDS = 2;

  // Both receive the same commands, so going from one to the other keeps the turn and the zoom.
  private readonly ICamera[] _cameras = [new OrbitCamera(), new PerspectiveCamera()];
  private readonly ReloadStatistics? _reloads = options.Reloads is { } count ? new ReloadStatistics(count) : null;
  private readonly FrameStatistics _statistics = new();
  private SceneLoader? _scene;
  private int _shown = options.HasPerspective ? 1 : 0;

  private SceneLoader Scene => _scene!;

  /// <inheritdoc />
  public override void Load() {
    _scene = new SceneLoader(context.Graphics, TimeSpan.FromMilliseconds(options.DelayMilliseconds));
    // From here on, the scene shows how much of it is loaded by itself.
    context.SetOverlayImage(LoadingBar.Image);
    foreach (var camera in _cameras) {
      camera.Turn(options.Turns);
      camera.Update(options.Turns * OrbitCamera.TURN_SECONDS);
    }

    if (options.Capture is { } path) {
      Capture(path);
      return;
    }

    Console.WriteLine("Click: paint a block. R: go to the other scene. Q, E: turn. Wheel: zoom. " +
                      "K: change the camera. Escape: close.");
    if (options.BenchmarkSeconds is not null ||
        _reloads is not null) { context.SetVerticalSync(false); }

    if (options.BenchmarkSeconds is null) { return; }

    Scene.Load(options.Landmark);
    Scene.Finish();
  }

  /// <inheritdoc />
  public override void Update(in GameTime time) {
    var input = context.Input;
    if (input.WasPressed(Key.Escape) ||
        HasMeasured(time)) {
      context.Exit();
      return;
    }

    if (input.WasPressed(Key.K)) { _shown = (_shown + 1) % _cameras.Length; }

    if (Scene is { Stage: null, Progress: null }) { Scene.Load(options.Landmark); }
    else if (input.WasPressed(Key.R)) { Scene.Load(Other(Scene.Landmark)); }

    // Nobody would read the message and choose another scene while measuring.
    try { Scene.Update(); }
    catch (AssetException error) when (_reloads is null) { Console.Error.WriteLine(error.Message); }

    var turn = (input.WasPressed(Key.E) ? 1 : 0) - (input.WasPressed(Key.Q) ? 1 : 0);
    foreach (var camera in _cameras) {
      camera.Turn(turn);
      camera.Zoom(input.Wheel);
      camera.Update(time.Seconds);
    }

    var size = context.Size;
    Scene.Stage?.Update(_cameras[_shown],
      options.BenchmarkSeconds is null ? input.Pointer : Circle(time.Total.TotalSeconds), size.X / size.Y,
      time.Seconds);
    if (input.WasPressed(PointerButton.Left)) { Scene.Stage?.Click(); }
  }

  /// <inheritdoc />
  public override void Draw(RenderFrame frame, in FrameView view) {
    Fill(frame, view.Aspect);
    if (Scene.Progress is { } progress) { LoadingBar.Draw(frame, view.Size, progress); }
  }

  /// <inheritdoc />
  public override void Close()
    => _scene?.Dispose();

  private static Landmark Other(Landmark landmark)
    => landmark == Landmark.Tower ? Landmark.Arch : Landmark.Tower;

  /// <summary>The same path in every measurement, whatever the real pointer does.</summary>
  private static Vector2 Circle(double time) {
    var (sine, cosine) = MathF.SinCos((float)time);
    return new Vector2(0.5f + 0.15f * cosine, 0.5f + 0.15f * sine);
  }

  private void Capture(string path) {
    const float STEP = 1f / 60;
    Scene.Load(options.Landmark);
    Scene.Finish();
    var aspect = options.Width / (float)options.Height;
    for (var step = 0; step <= options.CaptureMilliseconds * 60 / 1000; step++)
      Scene.Stage!.Update(_cameras[_shown], options.Pointer, aspect, STEP);

    var frame = new RenderFrame();
    Fill(frame, aspect);
    context.Capture(frame, options.Width, options.Height, path);
    context.Exit();
  }

  /// <summary>Counts the previous frame. Returns whether there is nothing else to measure.</summary>
  private bool HasMeasured(in GameTime time) {
    if (options.BenchmarkSeconds is { } duration) {
      var measured = time.Total.TotalSeconds - WARMUP_SECONDS;
      if (measured > 0) { _statistics.Add(time.Elapsed); }

      if (measured < duration) { return false; }

      Console.WriteLine(_statistics);
      return true;
    }

    if (_reloads is null ||
        Scene.Stage is null) { return false; }

    if (!_reloads.Count(Console.Out)) { return true; }

    Scene.Load(Other(Scene.Landmark));
    return false;
  }

  private void Fill(RenderFrame frame, float aspect) {
    var camera = _cameras[_shown];
    frame.View = camera.View;
    frame.Projection = camera.GetProjection(aspect);
    Scene.Extractor?.Extract(frame);
  }
}
