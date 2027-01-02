// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Runtime.CompilerServices;
using Hecate.Assets;
using Hecate.Graphics;

namespace Hecate.Testing;

/// <summary>
///   Knows what a game sent, and refuses what the renderer refuses, with the same code. It keeps no vertices or pixels.
/// </summary>
internal sealed class TestGraphics(TestBackend backend) : IGraphicsResources {
  private readonly ImageRegistry<ImageSource> _images = new();
  private readonly MeshRegistry<MeshSurface> _meshes = new();
  private readonly ColorTableRegistry<int> _tables = new();

  public bool Supports(TextureFormat format) {
    _ = TextureLayout.Get(format, nameof(format));
    return format is TextureFormat.Rgba8Srgb;
  }

  public MeshId AddMesh(MeshData mesh)
    => Send(Begin([mesh], MeshSurface.Create, MeshUpload.DEFAULT_BYTES_PER_FRAME));

  public MeshId AddMesh(MeshData mesh, ImageId image)
    => Send(Begin([mesh], data => MeshSurface.Create(data, image), MeshUpload.DEFAULT_BYTES_PER_FRAME));

  public IUpload<MeshId> BeginUpload(IEnumerable<MeshData> meshes,
    int bytesPerFrame = MeshUpload.DEFAULT_BYTES_PER_FRAME)
    => Begin(meshes, MeshSurface.Create, bytesPerFrame);

  public IUpload<MeshId> BeginUpload(IEnumerable<MeshData> meshes, IReadOnlyList<ImageId> images,
    int bytesPerFrame = MeshUpload.DEFAULT_BYTES_PER_FRAME) {
    ArgumentNullException.ThrowIfNull(images);
    return Begin(meshes, mesh => MeshSurface.Create(mesh, images), bytesPerFrame);
  }

  public void RemoveMesh(MeshId mesh) {
    backend.VerifyThread();
    _meshes.Remove(mesh);
  }

  public ImageId AddImage(ImageData image, ImageFilter filter = ImageFilter.Linear)
    => Add(ImageSource.Create(image, filter, nameof(image)));

  public ImageId AddImage(ModelImage image)
    => Add(ImageSource.Create(image, nameof(image)));

  public ImageId AddImage(TextureData texture, ImageFilter filter = ImageFilter.Linear)
    => Add(ImageSource.Create(texture, filter, Supports, nameof(texture)));

  public IUpload<ImageId> BeginImageUpload(IEnumerable<ModelImage> images,
    int bytesPerFrame = ImageUpload.DEFAULT_BYTES_PER_FRAME) {
    ArgumentNullException.ThrowIfNull(images);
    return Begin([.. images.Select(image => ImageSource.Create(image, nameof(images)))], bytesPerFrame);
  }

  public IUpload<ImageId> BeginImageUpload(IEnumerable<ImageData> images, ImageFilter filter = ImageFilter.Linear,
    int bytesPerFrame = ImageUpload.DEFAULT_BYTES_PER_FRAME) {
    ArgumentNullException.ThrowIfNull(images);
    return Begin([.. images.Select(image => ImageSource.Create(image, filter, nameof(images)))], bytesPerFrame);
  }

  public IUpload<ImageId> BeginImageUpload(IEnumerable<TextureData> textures, ImageFilter filter = ImageFilter.Linear,
    int bytesPerFrame = ImageUpload.DEFAULT_BYTES_PER_FRAME) {
    ArgumentNullException.ThrowIfNull(textures);
    return Begin([.. textures.Select(texture => ImageSource.Create(texture, filter, Supports, nameof(textures)))],
      bytesPerFrame);
  }

  public void RemoveImage(ImageId image) {
    backend.VerifyThread();
    _images.Remove(image);
  }

  public ColorTableId AddColorTable(ColorTableData table) {
    ArgumentNullException.ThrowIfNull(table);
    backend.VerifyThread();
    return _tables.Add(ColorTableTexels.Create(table).Size);
  }

  public void RemoveColorTable(ColorTableId table) {
    backend.VerifyThread();
    _tables.Remove(table);
  }

  public void Prepare(RenderFrame frame, bool hasTransparent = true, bool hasLiquids = false) {
    ArgumentNullException.ThrowIfNull(frame);
    backend.VerifyThread();
  }

  public void ReleaseUnusedTextures()
    => backend.VerifyThread();

  /// <summary>Checks the image of the overlay, which has no number.</summary>
  internal static void Verify(ImageData image)
    => ImageSource.Create(image, ImageFilter.Linear, nameof(image));

  /// <summary>Checks that everything that a frame uses can be drawn.</summary>
  /// <exception cref="ArgumentException">A mesh, an image, or a color table was removed, or never existed.</exception>
  internal void Verify(RenderFrame frame) {
    _meshes.Verify(frame);
    foreach (var mesh in frame.MeshSpan) Verify(_meshes[mesh], nameof(frame));

    foreach (var mesh in frame.Casters.MeshSpan) Verify(_meshes[mesh], nameof(frame));

    foreach (ref readonly var liquid in frame.Liquids) Verify(_meshes[liquid.Mesh], nameof(frame));

    _images.Verify(frame);
    _tables.Verify(frame);
  }

  private static IEnumerable<int> GetSizes(MeshData mesh)
    => [checked(mesh.Vertices.Length * Unsafe.SizeOf<MeshVertex>()), checked(mesh.Indices.Length * sizeof(uint))];

  private static T Send<T>(IUpload<T> upload) {
    using (upload) {
      while (upload.Advance()) { }

      return upload.Complete()[0];
    }
  }

  private void Verify(MeshSurface surface, string parameter) {
    if (surface.Image is { } image) { _images.Verify(image, parameter); }
  }

  private ImageId Add(ImageSource image)
    => Send(Begin([image], ImageUpload.DEFAULT_BYTES_PER_FRAME));

  private TestUpload<ImageId> Begin(ImageSource[] images, int bytesPerFrame) {
    backend.VerifyThread();
    var plan = new ImageUploadPlan(images.Select(image => image.Rows), bytesPerFrame);
    return new TestUpload<ImageId>(backend, () => plan.Next(), () => plan.IsComplete, () => plan.Progress,
      () => _images.Add(images));
  }

  private TestUpload<MeshId> Begin(IEnumerable<MeshData> meshes, Func<MeshData, MeshSurface> getSurface,
    int bytesPerFrame) {
    ArgumentNullException.ThrowIfNull(meshes);
    backend.VerifyThread();
    MeshData[] items = [.. meshes];
    foreach (var mesh in items) {
      ArgumentNullException.ThrowIfNull(mesh, nameof(meshes));
      if (mesh.Vertices.Length == 0 ||
          mesh.Indices.Length == 0) { throw new ArgumentException($"Mesh '{mesh.Name}' is empty.", nameof(meshes)); }
    }

    MeshSurface[] surfaces = [.. items.Select(getSurface)];
    foreach (var surface in surfaces) Verify(surface, nameof(meshes));

    var plan = new UploadPlan(items.SelectMany(GetSizes), bytesPerFrame);
    return new TestUpload<MeshId>(backend, () => plan.Next(), () => plan.IsComplete, () => plan.Progress, () =>
    {
      foreach (var surface in surfaces)
        if (surface.Image is { } image &&
            !_images.Contains(image)) {
          throw new InvalidOperationException($"The image {image.Index} of a mesh was removed during the upload.");
        }

      return [.. surfaces.Select(_meshes.Add)];
    });
  }
}
