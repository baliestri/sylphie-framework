// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Diagnostics.CodeAnalysis;
using Hecate.Platform;
using SDL;

namespace Hecate.Graphics;

/// <summary>Sends images to the GPU little by little, so that no frame waits for all of them.</summary>
/// <remarks>
///   Call <see cref="Advance" /> while it returns true, and then <see cref="Complete" />. One call per frame keeps the
///   frames short, and more of them end sooner. Each call has the whole limit, also when there are other uploads.
///   Disposing before <see cref="Complete" /> releases what was sent.
/// </remarks>
public sealed unsafe class ImageUpload : IUpload<ImageId> {
  /// <summary>Most bytes that a call sends when nothing else is asked for.</summary>
  public const int DEFAULT_BYTES_PER_FRAME = 4 * 1024 * 1024;

  /// <summary>Least limit of bytes, which has a row of the widest image.</summary>
  public const int LEAST_BYTES_PER_FRAME = ImageUploadPlan.LEAST_LIMIT;

  private readonly GpuDevice _device;
  private readonly GpuImage[] _images;
  private readonly ImageUploadPlan _plan;
  private readonly ImageSource[] _sources;
  private readonly ImageStore _store;
  private bool _hasFailed;
  private bool _isClosed;
  private SDL_GPUTransferBuffer* _transfer;

  /// <param name="device">Device that receives the images.</param>
  /// <param name="store">Where the images go when they are complete.</param>
  /// <param name="sources">Images, in the order of the result.</param>
  /// <param name="bytesPerFrame">Most bytes that each call sends.</param>
  internal ImageUpload(GpuDevice device, ImageStore store, ImageSource[] sources, int bytesPerFrame) {
    (_device, _store, _sources) = (device, store, sources);
    _images = new GpuImage[sources.Length];
    _plan = new ImageUploadPlan(sources.Select(source => source.Rows), bytesPerFrame);
  }

  /// <summary>Part of the bytes of the images that were sent, from 0 to 1.</summary>
  [SuppressMessage("ReSharper", "UnusedMember.Global",
    Justification = "For a game that shows how much is left. The showcase only counts whole steps.")]
  public float Progress => _plan.Progress;

  /// <summary>Releases everything that was sent, unless <see cref="Complete" /> already returned it.</summary>
  public void Dispose() {
    if (_isClosed) { return; }

    foreach (ref readonly var image in _images.AsSpan())
      if (image.Texture is not null) { _store.Release(image); }

    Close();
  }

  /// <summary>Sends the next part. Returns true while there is something left to send.</summary>
  /// <exception cref="SdlException">The GPU did not accept it. The upload can only be disposed after that.</exception>
  public bool Advance() {
    Verify();
    if (_plan.IsComplete) { return false; }

    _hasFailed = true; // Until everything below works.
    var parts = _plan.Next();
    foreach (var part in parts)
      if (part.Row == 0) { CreateTexture(part.Image); }

    if (parts[0].Rows > 0) { Send(parts); } // Otherwise, the step is only the creation of a large texture.

    _hasFailed = false;
    return !_plan.IsComplete;
  }

  /// <summary>Gives the images to the renderer, and returns them in the order in which they came.</summary>
  /// <remarks>
  ///   It does not wait for the GPU, which receives the images before the frames that show them.
  /// </remarks>
  /// <exception cref="InvalidOperationException">Something is left to send, or this was already called.</exception>
  public IReadOnlyList<ImageId> Complete() {
    Verify();
    if (!_plan.IsComplete) { throw new InvalidOperationException("The upload is not complete. Call Advance."); }

    var result = _store.Add(_images);
    Close();
    return result;
  }

  private void Verify() {
    _device.Verify();
    if (_isClosed) { throw new InvalidOperationException("The upload was already completed or disposed."); }

    if (_hasFailed) { throw new InvalidOperationException("The upload failed. Dispose it."); }
  }

  private void Close() {
    if (_transfer is not null) { SDL3.SDL_ReleaseGPUTransferBuffer(_device.Handle, _transfer); }

    _transfer = null;
    Array.Clear(_images);
    Array.Clear(_sources);
    _store.Close(this);
    _isClosed = true;
  }

  private void CreateTexture(int index) {
    if (_images[index].Texture is not null) { return; }

    var source = _sources[index];
    _images[index] = new GpuImage(_device.CreateTexture((uint)source.Width, (uint)source.Height, source.Layout.Format,
      SDL_GPUTextureUsageFlags.SDL_GPU_TEXTUREUSAGE_SAMPLER), source.Filter);
  }

  private void Send(IReadOnlyList<ImagePart> parts) {
    CopyToTransfer(parts);
    var command = _device.AcquireCommand();
    var pass = SDL3.SDL_BeginGPUCopyPass(command);
    foreach (var part in parts) {
      var (image, layout) = (_sources[part.Image], _sources[part.Image].Layout);
      var rows = (uint)(part.Rows * layout.BlockSide);
      var source = new SDL_GPUTextureTransferInfo {
        transfer_buffer = _transfer, offset = (uint)part.Start,
        pixels_per_row = (uint)layout.GetPixels(GetPitch(part)), rows_per_layer = rows
      };
      var destination = new SDL_GPUTextureRegion {
        texture = _images[part.Image].Texture, y = (uint)(part.Row * layout.BlockSide), w = (uint)image.Width, h = rows,
        d = 1
      };
      // Without cycling, which would hand out another texture, without the rows that were already sent.
      SDL3.SDL_UploadToGPUTexture(pass, &source, &destination, false);
    }

    SDL3.SDL_EndGPUCopyPass(pass);
    GpuDevice.Submit(command);
  }

  private void CopyToTransfer(IReadOnlyList<ImagePart> parts) {
    // Cycling hands out unused memory when the GPU still reads the previous part.
    var mapped = SDL3.SDL_MapGPUTransferBuffer(_device.Handle, GetTransfer(), true);
    if (mapped == 0) { throw SdlException.FromLastError("SDL_MapGPUTransferBuffer"); }

    var target = new Span<byte>((void*)mapped, _plan.StepSize);
    foreach (var part in parts) _sources[part.Image].Write(part.Row, part.Rows, target[part.Start..], GetPitch(part));

    SDL3.SDL_UnmapGPUTransferBuffer(_device.Handle, _transfer);
  }

  private SDL_GPUTransferBuffer* GetTransfer() {
    if (_transfer is not null) { return _transfer; }

    return _transfer = _device.CreateTransferBuffer((uint)_plan.StepSize,
      SDL_GPUTransferBufferUsage.SDL_GPU_TRANSFERBUFFERUSAGE_UPLOAD);
  }

  private int GetPitch(ImagePart part)
    => ImageUploadPlan.GetPitch(_sources[part.Image].Rows.RowSize);
}
