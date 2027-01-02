// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Hecate.Assets;
using Hecate.Engine;
using Hecate.Graphics;
using Hecate.Hosting;
using Hecate.Input;

namespace Prototype.Animation;

/// <summary>Shows the two puppets, one with an animator and one without.</summary>
internal sealed class AnimationGame : Game {
  private readonly OrbitCamera _camera = new() { Target = new Vector3(0, 1.6f, 0) };
  private readonly GameContext _context;
  private readonly AnimationOptions _options;
  private readonly Task<ModelData> _readModel;
  private PuppetStage? _stage;

  /// <summary>Starts to read the model.</summary>
  /// <param name="context">What the host gives.</param>
  /// <param name="options">What was asked for on the command line.</param>
  public AnimationGame(GameContext context, AnimationOptions options) {
    (_context, _options) = (context, options);
    _context.Loading.Steps = 2;
    _readModel = _context.Loading.Begin(()
      => ModelLoader.Load(Path.Combine(AppContext.BaseDirectory, "Assets", "puppet.glb")));
    _camera.Turn(options.Turns);
    _camera.Zoom(OrbitCamera.MAXIMUM_HEIGHT);
    _camera.Update(options.Turns * OrbitCamera.TURN_SECONDS + 2); // Enough to finish the turns and the zoom.
  }

  /// <inheritdoc />
  public override void Load() {
    var data = _context.Loading.Wait(_readModel);
    var model = new PuppetModel(data, [.. data.Meshes.Select(_context.Graphics.AddMesh)]);
    _context.Loading.Step();
    _stage = new PuppetStage(model, _options.From ?? _options.Clip);
    if (_options.Capture is { } path) {
      Capture(model, _stage, path);
      return;
    }

    Console.WriteLine("Blue: with an animator. Red: sampled.");
    Console.WriteLine("1, 2, 3, 4: idle, walk, jump, wave. Space: pause. Period: step. Minus, Equals: speed.");
    Console.WriteLine("Q, E: turn. Wheel: zoom. Escape: close.");
  }

  /// <inheritdoc />
  public override void Update(in GameTime time) {
    var input = _context.Input;
    if (input.WasPressed(Key.Escape)) {
      _context.Exit();
      return;
    }

    foreach (var choice in Enum.GetValues<PuppetClip>())
      if (input.WasPressed(Key.Digit1 + (int)choice)) { _stage!.Play(choice); }

    if (input.WasPressed(Key.Space)) { _stage!.TogglePause(); }

    if (input.WasPressed(Key.Period)) { _stage!.Step(); }

    if (input.WasPressed(Key.Minus)) { _stage!.ChangeSpeed(-1); }

    if (input.WasPressed(Key.Equals)) { _stage!.ChangeSpeed(1); }

    _stage!.Advance(time.Seconds);

    if (input.WasPressed(Key.Q)) { _camera.Turn(-1); }

    if (input.WasPressed(Key.E)) { _camera.Turn(1); }

    _camera.Zoom(input.Wheel);
    _camera.Update(time.Seconds);
  }

  /// <inheritdoc />
  public override void Draw(RenderFrame frame, in FrameView view)
    => Fill(frame, view.Aspect);

  private void Capture(PuppetModel model, PuppetStage stage, string path) {
    if (_options.From is { } from) {
      // A quarter of the way, because every clip begins almost at rest and there would be little to see.
      stage.Advance(model.GetClip(from).Seconds / 4);
      stage.Play(_options.Clip);
    }

    stage.Advance(_options.CaptureMilliseconds / 1000f);
    var frame = new RenderFrame();
    Fill(frame, _options.Width / (float)_options.Height);
    _context.Capture(frame, _options.Width, _options.Height, path);
    _context.Exit();
  }

  private void Fill(RenderFrame frame, float aspect) {
    frame.View = _camera.View;
    frame.Projection = _camera.GetProjection(aspect);
    _stage!.Draw(frame);
  }
}
