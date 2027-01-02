// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Assets;
using Hecate.Graphics;
using Hecate.Platform;
using Prototype.Assets.Scenes;

namespace Prototype.Assets.Tests;

/// <summary>Counts what is in a GPU that does not exist, and fails when it is used in a way that the renderer refuses.</summary>
internal sealed class FakeGpu : ISceneGpu {
  private const int PARTS = 3; // Of each upload.
  private readonly Dictionary<MeshId, IReadOnlyList<ImageId>> _meshes = [];
  private int _last;

  public HashSet<ImageId> Images { get; } = [];
  public IReadOnlyCollection<MeshId> Meshes => _meshes.Keys;

  /// <summary>Uploads that are neither complete nor disposed.</summary>
  public int OpenUploads { get; private set; }

  /// <summary>Parts that were sent since the start.</summary>
  public int Sent { get; private set; }

  /// <summary>Number of the part that fails, or null.</summary>
  public int? Failing { get; set; }

  /// <summary>Textures of each upload.</summary>
  public List<IReadOnlyList<SceneTexture>> Uploads { get; } = [];

  public bool IsEmpty => Images.Count == 0 && _meshes.Count == 0 && OpenUploads == 0;

  public IUpload<ImageId> BeginTextures(IReadOnlyList<SceneTexture> textures) {
    Uploads.Add(textures);
    return new FakeUpload<ImageId>(this, () =>
    {
      ImageId[] added = [.. textures.Select(_ => new ImageId(++_last))];
      Images.UnionWith(added);
      return added;
    });
  }

  public IUpload<MeshId> BeginMeshes(IReadOnlyList<MeshData> meshes, IReadOnlyList<ImageId> images) {
    foreach (var image in images) Assert.Contains(image, Images);

    return new FakeUpload<MeshId>(this, () =>
    {
      MeshId[] added = [.. meshes.Select(_ => new MeshId(++_last))];
      foreach (var mesh in added) _meshes.Add(mesh, images);

      return added;
    });
  }

  public void Remove(ImageId image) {
    Assert.DoesNotContain(image, _meshes.Values.SelectMany(images => images)); // A mesh still uses it.
    Assert.True(Images.Remove(image));
  }

  public void Remove(MeshId mesh)
    => Assert.True(_meshes.Remove(mesh));

  private sealed class FakeUpload<T> : IUpload<T> {
    private readonly Func<IReadOnlyList<T>> _add;
    private readonly FakeGpu _gpu;
    private bool _isClosed;
    private int _sent;

    public FakeUpload(FakeGpu gpu, Func<IReadOnlyList<T>> add) {
      (_gpu, _add) = (gpu, add);
      gpu.OpenUploads++;
    }

    public float Progress => (float)_sent / PARTS;

    public bool Advance() {
      Assert.False(_isClosed);
      if (++_gpu.Sent == _gpu.Failing) { throw new SdlException("the GPU said no"); }

      return ++_sent < PARTS;
    }

    public IReadOnlyList<T> Complete() {
      Assert.Equal(PARTS, _sent);
      Dispose();
      return _add();
    }

    public void Dispose() {
      if (_isClosed) { return; }

      _isClosed = true;
      _gpu.OpenUploads--;
    }
  }
}
