// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Assets;
using Hecate.Graphics;

namespace Prototype.Assets.Scenes;

/// <summary>Gives a scene to the renderer.</summary>
internal sealed class RendererGpu(SceneRenderer renderer) : ISceneGpu {
  public IUpload<ImageId> BeginTextures(IReadOnlyList<SceneTexture> textures) {
    var upload = textures[0].Original is null
      ? renderer.BeginImageUpload(textures.Select(texture => texture.Prepared!), textures[0].Filter)
      : renderer.BeginImageUpload(textures.Select(texture => texture.Original!));
    return new Upload<ImageId>(upload, () => upload.Progress, upload.Advance, upload.Complete);
  }

  public IUpload<MeshId> BeginMeshes(IReadOnlyList<MeshData> meshes, IReadOnlyList<ImageId> images) {
    var upload = renderer.BeginUpload(meshes, images);
    return new Upload<MeshId>(upload, () => upload.Progress, upload.Advance, upload.Complete);
  }

  public void Remove(ImageId image)
    => renderer.RemoveImage(image);

  public void Remove(MeshId mesh)
    => renderer.RemoveMesh(mesh);

  private sealed class Upload<T>(
    IDisposable upload,
    Func<float> getProgress,
    Func<bool> advance,
    Func<IReadOnlyList<T>> complete
  ) : IUpload<T> {
    public float Progress => getProgress();

    public bool Advance()
      => advance();

    public IReadOnlyList<T> Complete()
      => complete();

    public void Dispose()
      => upload.Dispose();
  }
}
