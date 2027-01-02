// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Runtime.CompilerServices;
using Hecate.Assets;
using Hecate.Core;
using Hecate.Graphics;
using Hecate.Hosting;
using Hecate.Testing;

namespace Hecate.Tests.Testing;

public sealed class TestGraphicsTests {
  private readonly static ImageData _image = new(1, 1, [1, 2, 3, 255]);
  private readonly static MeshData _mesh = new("Mesh", [default], [0]);

  [Fact]
  public void ATestReadsWhatAFrameWouldDraw() {
    MeshId mesh = default;
    using var run = Start(graphics => mesh = graphics.AddMesh(_mesh), frame => Draw(frame, mesh));
    run.Advance();
    Assert.Equal([mesh], run.Frame.Meshes);
    Assert.Equal(1, run.Frame.GetInstances(mesh).Length);
  }

  [Fact]
  public void AMeshThatWasRemovedCannotBeDrawn() {
    MeshId mesh = default;
    using var run = Start(graphics => mesh = graphics.AddMesh(_mesh), frame => Draw(frame, mesh));
    run.Advance();
    run.Game.Context.Graphics.RemoveMesh(mesh);
    var error = Assert.Throws<ArgumentException>(() => run.Advance());
    Assert.Contains("The frame uses mesh 0, which was removed or never existed.", error.Message,
      StringComparison.Ordinal);
    Assert.False(run.IsRunning);
  }

  [Fact]
  public void AnImageThatWasRemovedCannotBeShownByAMesh() {
    var (mesh, image) = (default(MeshId), default(ImageId));
    using var run = Start(graphics =>
    {
      image = graphics.AddImage(_image);
      mesh = graphics.AddMesh(_mesh, image);
    }, frame => Draw(frame, mesh));
    run.Advance();
    run.Game.Context.Graphics.RemoveImage(image);
    var error = Assert.Throws<ArgumentException>(() => run.Advance());
    Assert.Contains("There is no image 0: it was removed or never existed.", error.Message, StringComparison.Ordinal);
  }

  [Fact]
  public void RefusesWhatTheRendererRefuses() {
    using var run = Start();
    var graphics = run.Game.Context.Graphics;
    Assert.Throws<ArgumentException>(() => graphics.AddMesh(new MeshData("Empty", [], [])));
    Assert.Throws<ArgumentException>(() => graphics.AddMesh(_mesh with { Image = 0 }));
    Assert.Throws<ArgumentException>(() => graphics.AddMesh(_mesh, new ImageId(7)));
    Assert.Throws<ArgumentOutOfRangeException>(() => graphics.AddImage(new ImageData(2, 2, [1])));
    Assert.Throws<ArgumentException>(() => graphics.RemoveMesh(new MeshId(0)));
    Assert.Throws<ArgumentOutOfRangeException>(() => graphics.AddColorTable(new ColorTableData(2, [1])));
    Assert.Throws<ArgumentOutOfRangeException>(() => run.Game.Context.SetOverlayImage(new ImageData(2, 2, [1])));
    Assert.True(graphics.Supports(TextureFormat.Rgba8Srgb));
    Assert.False(graphics.Supports(TextureFormat.Bc7Srgb));
    Assert.Throws<NotSupportedException>(()
      => graphics.AddImage(new TextureData(4, 4, TextureFormat.Bc7Srgb, new byte[16])));
  }

  [Fact]
  public void AddsAndRemovesEveryKindOfResource() {
    using var run = Start();
    var graphics = run.Game.Context.Graphics;
    var texture = new TextureData(1, 1, TextureFormat.Rgba8Srgb, [1, 2, 3, 255]);
    var model = new ModelImage(1, 1, [1, 2, 3, 255], ImageFilter.Nearest);
    ImageId[] images = [
      graphics.AddImage(_image), graphics.AddImage(texture), graphics.AddImage(model),
      .. Send(graphics.BeginImageUpload([_image])), .. Send(graphics.BeginImageUpload([texture])),
      .. Send(graphics.BeginImageUpload([model]))
    ];
    MeshId[] meshes = [
      graphics.AddMesh(_mesh), .. Send(graphics.BeginUpload([_mesh])),
      .. Send(graphics.BeginUpload([_mesh with { Image = 0 }], images))
    ];
    Assert.Equal([0, 1, 2, 3, 4, 5], images.Select(image => image.Index));
    Assert.Equal([0, 1, 2], meshes.Select(mesh => mesh.Index));
    var table = graphics.AddColorTable(new ColorTableData(2, new float[24]));
    graphics.Prepare(new RenderFrame());
    graphics.ReleaseUnusedTextures();
    graphics.RemoveColorTable(table);
    Assert.Throws<ArgumentException>(() => graphics.RemoveColorTable(table));
    foreach (var mesh in meshes) graphics.RemoveMesh(mesh);

    foreach (var image in images) graphics.RemoveImage(image);

    Assert.Throws<ArgumentException>(() => graphics.RemoveImage(images[0]));
  }

  [Fact]
  public void AnUploadHasTheSamePartsAsTheRealOne() {
    using var run = Start();
    var graphics = run.Game.Context.Graphics;
    using var upload = graphics.BeginUpload([_mesh, _mesh], 32);
    Assert.Throws<InvalidOperationException>(upload.Complete);
    var plan = new UploadPlan(
      Enumerable.Repeat((int[])[Unsafe.SizeOf<MeshVertex>(), sizeof(uint)], 2).SelectMany(sizes => sizes), 32);
    do {
      plan.Next();
      Assert.Equal(!plan.IsComplete, upload.Advance());
      Assert.Equal(plan.Progress, upload.Progress);
    } while (!plan.IsComplete);

    Assert.Equal(2, upload.Complete().Count);
    Assert.Throws<InvalidOperationException>(() => upload.Advance());
  }

  [Fact]
  public void AnImageCannotLeaveDuringTheUploadOfItsMesh() {
    using var run = Start();
    var graphics = run.Game.Context.Graphics;
    var image = graphics.AddImage(_image);
    using var upload = graphics.BeginUpload([_mesh with { Image = 0 }], [image]);
    while (upload.Advance()) { }

    graphics.RemoveImage(image);
    Assert.Throws<InvalidOperationException>(upload.Complete);
  }

  [Fact]
  public void AWorkInAnotherThreadCannotUseTheGraphicsCard() {
    var error = Assert.Throws<InvalidOperationException>(() => TestHost.Start(new GameOptions("Test"),
      context => new ScriptedGame(context) {
        OnLoad = () => context.Loading.Wait(context.Loading.Begin(() => context.Graphics.AddMesh(_mesh)))
      }));
    Assert.Equal("Only the thread of the window can use the graphics card.", error.Message);
  }

  [Fact]
  public void TwoGamesHaveTheSameNumbersAndNotTheSameResources() {
    MeshId mesh = default;
    using var first = Start(graphics => mesh = graphics.AddMesh(_mesh), frame => Draw(frame, mesh));
    using var second = Start(graphics => Assert.Equal(mesh, graphics.AddMesh(_mesh)), frame => Draw(frame, mesh));
    first.Game.Context.Graphics.RemoveMesh(mesh);
    second.Advance();
    Assert.Throws<ArgumentException>(() => first.Advance());
  }

  private static void Draw(RenderFrame frame, MeshId mesh)
    => frame.AddInstance(mesh, new MeshInstance(Matrix4x4.Identity, LinearColor.FromRgb(0xFFFFFF)));

  private static IReadOnlyList<T> Send<T>(IUpload<T> upload) {
    using (upload) {
      while (upload.Advance()) { }

      return upload.Complete();
    }
  }

  private static TestRun<ScriptedGame> Start(Action<IGraphicsResources>? load = null, Action<RenderFrame>? draw = null)
    => TestHost.Start(new GameOptions("Test"),
      context => new ScriptedGame(context) { OnLoad = () => load?.Invoke(context.Graphics), OnDraw = draw });
}
