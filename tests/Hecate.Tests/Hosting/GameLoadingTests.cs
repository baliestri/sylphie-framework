// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using Hecate.Assets;
using Hecate.Graphics;
using Hecate.Hosting;
using Hecate.Input;

namespace Hecate.Tests.Hosting;

public sealed class GameLoadingTests {
  private readonly static ImageData _image = new(1, 1, [1, 2, 3, 255]);
  private readonly FakeBackend _backend = new();
  private readonly FakeScreen _screen = new();

  [Fact]
  public void ShowsAScreenThatOnlyGoesForward() {
    using var run = Start(game =>
    {
      Assert.Equal(0, game.Context.Loading.Steps);
      game.Context.Loading.Steps = 2;
      var work = game.Context.Loading.Begin(() => 7);
      game.OnLoad = () =>
      {
        Assert.Equal(7, game.Context.Loading.Wait(work));
        game.Context.Loading.Step();
      };
    });
    Assert.True(run.IsRunning);
    Assert.Equal(_screen.Shown.Order(), _screen.Shown);
    Assert.Equal((1, 0), (_screen.Shown[^1], _screen.Opacities[^1]), EqualityComparer<(float, float)>.Create(AreClose));
    Assert.True(_backend.Frames > 10);

    static bool AreClose((float, float) first, (float, float) second) {
      return MathF.Abs(first.Item1 - second.Item1) < 0.01f && MathF.Abs(first.Item2 - second.Item2) < 0.1f;
    }
  }

  [Fact]
  public void CoversTheFirstFramesOnly() {
    using var run = Start(_ => { });
    run.Advance();
    Assert.Equal(1, _backend.OverlayCount);
    run.Advance(100);
    Assert.Equal(0, _backend.OverlayCount);
  }

  [Fact]
  public void AKeyEndsTheScreenAndDoesNotReachTheGame() {
    var wasPressed = false;
    _backend.OnPump = input =>
    {
      input.SetKey(Key.Escape, false);
      input.SetKey(Key.Escape, true);
    };
    using var run = Start(game => game.OnUpdate = _ => wasPressed |= game.Context.Input.WasPressed(Key.Escape));
    Assert.True(_screen.Shown[^1] < 1);
    _backend.OnPump = null;
    run.Advance();
    Assert.False(wasPressed);
  }

  [Fact]
  public void TheImageOfTheGameWaitsForTheEndOfTheScreen() {
    using var run = Start(game => game.OnLoad = () =>
    {
      game.Context.SetOverlayImage(_image);
      Assert.Same(FakeScreen.Image, _backend.Overlay);
    });
    Assert.Same(_image, _backend.Overlay);
  }

  [Fact]
  public void ACaptureUsesTheImageOfTheGameAndGivesTheOtherOneBack() {
    using var run = Start(game => game.OnLoad = () =>
    {
      game.Context.SetOverlayImage(_image);
      game.Context.Capture(new RenderFrame(), 1, 1, "file");
      Assert.Same(FakeScreen.Image, _backend.Overlay);
      game.Context.Exit();
    });
    Assert.False(run.IsRunning);
    Assert.Contains("capture file", _backend.Log, StringComparer.Ordinal);
  }

  [Fact]
  public void SendsAnUploadInPartsWithoutAGraphicsCard() {
    IReadOnlyList<ImageId> images = [];
    using var run = Start(game => game.OnLoad = () =>
    {
      var before = _backend.Frames;
      using var upload = game.Context.Graphics.BeginImageUpload([_image, _image, _image]);
      images = game.Context.Loading.Send(upload);
      Assert.Equal(2, _backend.Frames - before);
    });
    Assert.Equal((3, 3), (images.Count, _backend.Graphics.Count));
  }

  [Fact]
  public void AGameUsesEveryKindOfResourceWithoutAGraphicsCard() {
    using var run = Start(game => game.OnLoad = () =>
    {
      var graphics = game.Context.Graphics;
      var texture = new TextureData(1, 1, TextureFormat.Rgba8Srgb, [1, 2, 3, 255]);
      var mesh = new MeshData("Mesh", [default], [0]);
      ImageId[] images = [
        graphics.AddImage(_image), graphics.AddImage(texture),
        graphics.AddImage(new ModelImage(1, 1, [1, 2, 3, 255], ImageFilter.Nearest))
      ];
      MeshId[] meshes = [graphics.AddMesh(mesh), graphics.AddMesh(mesh, images[0])];
      var table = graphics.AddColorTable(new ColorTableData(2, new float[24]));
      graphics.Prepare(new RenderFrame());
      graphics.ReleaseUnusedTextures();
      Assert.Equal(6, _backend.Graphics.Count);
      graphics.RemoveColorTable(table);
      foreach (var item in meshes) graphics.RemoveMesh(item);

      foreach (var item in images) graphics.RemoveImage(item);
    });
    Assert.Equal(0, _backend.Graphics.Count);
  }

  [Theory]
  [InlineData(true)]
  [InlineData(false)]
  public void ClosingTheWindowCancelsTheWorkAndWaitsForIt(bool hasScreen) {
    var (hasEnded, isAfter, hasGoneOn) = (false, false, false);
    var hasStarted = new TaskCompletionSource();
    using (var run = Start(game =>
           {
             var loading = game.Context.Loading;
             var work = loading.Begin(async cancellation =>
             {
               hasStarted.SetResult();
               await Task.Delay(Timeout.Infinite, cancellation).ContinueWith(_ => Thread.Sleep(50),
                 CancellationToken.None, TaskContinuationOptions.None, TaskScheduler.Default).ConfigureAwait(false);
               hasEnded = true;
             });
             game.OnLoad = () =>
             {
               _backend.OnPump = _ => _backend.IsClosing = hasStarted.Task.IsCompleted;
               loading.Wait(work);
               hasGoneOn = true;
             };
             game.OnClose = () => isAfter = hasEnded && loading.Cancellation.IsCancellationRequested;
           }, hasScreen)) { Assert.False(run.IsRunning); }

    Assert.Equal((true, false), (isAfter, hasGoneOn));
    Assert.Equal(["-game", "-renderer", "-device", "-window"], _backend.Log[^4..]);
  }

  [Theory]
  [InlineData(true)]
  [InlineData(false)]
  public void ClosingTheWindowBeforeTheDeviceNeverLoadsTheGame(bool hasScreen) {
    var isLoaded = false;
    _backend.IsClosing = true;
    using (var run = Start(game => game.OnLoad = () => isLoaded = true, hasScreen)) { Assert.False(run.IsRunning); }

    Assert.False(isLoaded);
    Assert.DoesNotContain("device", _backend.Log, StringComparer.Ordinal);
    Assert.Equal(["-setup", "-game", "-window"], _backend.Log[^3..]);
  }

  [Fact]
  public void AFailureOfTheWorkIsTheOneThatIsSeen() {
    var error = Assert.Throws<AssetException>(() => Start(game =>
    {
      var work = game.Context.Loading.Begin(int () => throw new AssetException("damaged"));
      game.OnLoad = () => game.Context.Loading.Wait(work);
    }));
    Assert.Equal("damaged", error.Message);
  }

  [Fact]
  public void ACancellationThatNobodyAskedForIsAnError()
    => Assert.Throws<OperationCanceledException>(() => Start(game
      => game.OnLoad = () => throw new OperationCanceledException()));

  [Fact]
  public void OnlyTheLoadingCanUseIt() {
    using var run = Start(game =>
    {
      Assert.Throws<InvalidOperationException>(game.Context.Loading.Step);
      Assert.Throws<InvalidOperationException>(() => game.Context.Graphics);
      Assert.Throws<InvalidOperationException>(() => game.Context.SetVerticalSync(false));
    });
    Assert.Throws<InvalidOperationException>(run.Game.Context.Loading.Step);
    Assert.Throws<InvalidOperationException>(() => { _ = run.Game.Context.Loading.Begin(() => 1); });
  }

  private TestRun Start(Action<FakeGame> prepare, bool hasScreen = true)
    => new(_backend, prepare, new GameOptions("Test") { LoadingScreen = hasScreen ? _screen : null });

  private sealed class FakeScreen : ILoadingScreen {
    public static ImageData Image { get; } = new(1, 1, [255, 255, 255, 255]);
    public List<float> Shown { get; } = [];
    public List<float> Opacities { get; } = [];
    public Vector4 Background => Vector4.One;

    public ImageData LoadImage()
      => Image;

    public void Draw(ICollection<OverlayQuad> quads, Vector2 size, float progress, float opacity) {
      Shown.Add(progress);
      Opacities.Add(opacity);
      var area = new RectangleF(0, 0, 10, 10);
      quads.Add(new OverlayQuad(area, RectangleF.Empty, new Vector4(1, 1, 1, opacity), area));
    }
  }
}
