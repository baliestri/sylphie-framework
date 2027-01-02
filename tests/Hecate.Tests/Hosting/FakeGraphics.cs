// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Assets;
using Hecate.Graphics;

namespace Hecate.Tests.Hosting;

/// <summary>Counts what a game sends to a graphics card that does not exist.</summary>
internal sealed class FakeGraphics : IGraphicsResources {
  private readonly HashSet<int> _items = [];
  private int _last;

  public int Count => _items.Count;

  public bool Supports(TextureFormat format)
    => format is TextureFormat.Rgba8Srgb;

  public MeshId AddMesh(MeshData mesh)
    => new(Add());

  public MeshId AddMesh(MeshData mesh, ImageId image)
    => new(Add());

  public IUpload<MeshId> BeginUpload(IEnumerable<MeshData> meshes,
    int bytesPerFrame = MeshUpload.DEFAULT_BYTES_PER_FRAME)
    => Begin(meshes, number => new MeshId(number));

  public IUpload<MeshId> BeginUpload(IEnumerable<MeshData> meshes, IReadOnlyList<ImageId> images,
    int bytesPerFrame = MeshUpload.DEFAULT_BYTES_PER_FRAME)
    => Begin(meshes, number => new MeshId(number));

  public void RemoveMesh(MeshId mesh)
    => Remove(mesh.Index);

  public ImageId AddImage(ImageData image, ImageFilter filter = ImageFilter.Linear)
    => new(Add());

  public ImageId AddImage(ModelImage image)
    => new(Add());

  public ImageId AddImage(TextureData texture, ImageFilter filter = ImageFilter.Linear)
    => new(Add());

  public IUpload<ImageId> BeginImageUpload(IEnumerable<ModelImage> images,
    int bytesPerFrame = ImageUpload.DEFAULT_BYTES_PER_FRAME)
    => Begin(images, number => new ImageId(number));

  public IUpload<ImageId> BeginImageUpload(IEnumerable<ImageData> images, ImageFilter filter = ImageFilter.Linear,
    int bytesPerFrame = ImageUpload.DEFAULT_BYTES_PER_FRAME)
    => Begin(images, number => new ImageId(number));

  public IUpload<ImageId> BeginImageUpload(IEnumerable<TextureData> textures, ImageFilter filter = ImageFilter.Linear,
    int bytesPerFrame = ImageUpload.DEFAULT_BYTES_PER_FRAME)
    => Begin(textures, number => new ImageId(number));

  public void RemoveImage(ImageId image)
    => Remove(image.Index);

  public ColorTableId AddColorTable(ColorTableData table)
    => new(Add());

  public void RemoveColorTable(ColorTableId table)
    => Remove(table.Index);

  public void Prepare(RenderFrame frame, bool hasTransparent = true, bool hasLiquids = false) { }

  public void ReleaseUnusedTextures() { }

  private int Add() {
    _items.Add(++_last);
    return _last;
  }

  private void Remove(int item)
    => Assert.True(_items.Remove(item));

  private Upload<T> Begin<T>(IEnumerable<object> items, Func<int, T> create)
    => new(items.Count(), () => create(Add()));

  /// <summary>Sends one item in each part.</summary>
  private sealed class Upload<T>(int count, Func<T> add) : IUpload<T> {
    private int _sent;

    public float Progress => (float)_sent / count;

    public bool Advance()
      => ++_sent < count;

    public IReadOnlyList<T> Complete()
      => [.. Enumerable.Range(0, count).Select(_ => add())];

    public void Dispose() { }
  }
}
