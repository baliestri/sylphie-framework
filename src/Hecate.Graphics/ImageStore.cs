// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Assets;
using SDL;

namespace Hecate.Graphics;

/// <summary>Keeps every image sent to the GPU for the scene.</summary>
internal sealed unsafe class ImageStore : IDisposable {
  private readonly GpuDevice _device;
  private readonly ImageRegistry<GpuImage> _images = new();
  private readonly HashSet<ImageUpload> _uploads = [];
  private SDL_GPUTexture* _white;

  internal ImageStore(GpuDevice device) {
    _device = device;
    SceneImage.Prepare();
    _white = device.CreateImage(1, 1, [255, 255, 255, 255], TextureLayout.Rgba8.Format);
  }

  public void Dispose() {
    foreach (var upload in _uploads.ToArray()) upload.Dispose();

    foreach (var image in _images.Values) Release(image);

    _images.Clear();
    if (_white is not null) { SDL3.SDL_ReleaseGPUTexture(_device.Handle, _white); }

    _white = null;
  }

  /// <summary>Starts to send images. The upload belongs to this store until it is closed.</summary>
  internal ImageUpload Begin(ImageSource[] images, int bytesPerFrame) {
    var upload = new ImageUpload(_device, this, images, bytesPerFrame);
    _uploads.Add(upload);
    return upload;
  }

  internal void Close(ImageUpload upload)
    => _uploads.Remove(upload);

  /// <summary>Keeps images that are complete, all of them or none.</summary>
  internal ImageId[] Add(ReadOnlySpan<GpuImage> images)
    => _images.Add(images);

  internal bool Contains(ImageId image)
    => _images.Contains(image);

  /// <summary>Checks that the images of meshes can be used.</summary>
  /// <exception cref="ArgumentException">One of them was removed, or never existed.</exception>
  internal void Verify(ReadOnlySpan<MeshSurface> surfaces, string parameter) {
    foreach (ref readonly var surface in surfaces)
      if (surface.Image is { } image) { _images.Verify(image, parameter); }
  }

  /// <summary>Releases an image. SDL waits for the frames that still use it.</summary>
  internal void Remove(ImageId image)
    => Release(_images.Remove(image));

  internal void Verify(RenderFrame frame)
    => _images.Verify(frame);

  /// <summary>Returns an image, or a white one for a color alone.</summary>
  internal GpuImage Get(ImageId? image)
    => image is { } id ? _images[id] : new GpuImage(_white, ImageFilter.Linear);

  /// <summary>Releases the texture of an image, which may have never been complete.</summary>
  internal void Release(in GpuImage image)
    => SDL3.SDL_ReleaseGPUTexture(_device.Handle, image.Texture);
}
