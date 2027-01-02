// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Hecate.Assets;
using Hecate.Platform;
using SDL;

namespace Hecate.Graphics;

/// <summary>Sends meshes to the GPU little by little, so that no frame waits for all of them.</summary>
/// <remarks>
///   Call <see cref="Advance" /> while it returns true, and then <see cref="Complete" />. One call per frame keeps the
///   frames short, and more of them end sooner. Disposing before <see cref="Complete" /> releases what was sent.
/// </remarks>
public sealed unsafe class MeshUpload : IUpload<MeshId> {
  /// <summary>Most bytes that a frame sends when nothing else is asked for.</summary>
  public const int DEFAULT_BYTES_PER_FRAME = 4 * 1024 * 1024;

  private readonly GpuMesh[] _buffers;
  private readonly GpuDevice _device;
  private readonly ImageStore _images;
  private readonly MeshData[] _meshes;
  private readonly UploadPlan _plan;
  private readonly MeshStore _store;
  private bool _hasFailed;
  private bool _isClosed;
  private SDL_GPUTransferBuffer* _transfer;

  /// <param name="device">Device that receives the meshes.</param>
  /// <param name="store">Where the meshes go when they are complete.</param>
  /// <param name="images">Where the images of the meshes are, which belong to the game.</param>
  /// <param name="meshes">Meshes, none of them empty.</param>
  /// <param name="surfaces">What each mesh shows.</param>
  /// <param name="bytesPerFrame">Most bytes that each call sends.</param>
  internal MeshUpload(GpuDevice device, MeshStore store, ImageStore images, MeshData[] meshes, MeshSurface[] surfaces,
    int bytesPerFrame) {
    (_device, _store, _images, _meshes) = (device, store, images, meshes);
    _buffers = [.. surfaces.Select(surface => new GpuMesh { Bounds = Bounds.Empty, Surface = surface })];
    _plan = new UploadPlan(meshes.SelectMany(GetSizes), bytesPerFrame);
  }

  /// <summary>Part of the bytes that were sent, from 0 to 1.</summary>
  public float Progress => _plan.Progress;

  /// <summary>Releases everything that was sent, unless <see cref="Complete" /> already returned it.</summary>
  public void Dispose() {
    if (_isClosed) { return; }

    foreach (ref readonly var mesh in _buffers.AsSpan()) _store.Release(mesh);

    Close();
  }

  /// <summary>Sends the next part. Returns true while there is something left to send.</summary>
  /// <exception cref="SdlException">The GPU did not accept it. The upload can only be disposed after that.</exception>
  public bool Advance() {
    Verify();
    if (_plan.IsComplete) { return false; }

    _hasFailed = true; // Until everything below works.
    var parts = _plan.Next();
    CopyToTransfer(parts);
    foreach (var part in parts) CreateBuffer(part.Buffer);

    var command = _device.AcquireCommand();
    var pass = SDL3.SDL_BeginGPUCopyPass(command);
    foreach (var part in parts) {
      var source = new SDL_GPUTransferBufferLocation { transfer_buffer = _transfer, offset = (uint)part.Start };
      var destination = new SDL_GPUBufferRegion {
        buffer = GetBuffer(part.Buffer), offset = (uint)part.Offset, size = (uint)part.Length
      };
      SDL3.SDL_UploadToGPUBuffer(pass, &source, &destination, false);
    }

    SDL3.SDL_EndGPUCopyPass(pass);
    GpuDevice.Submit(command);
    _hasFailed = false;
    return !_plan.IsComplete;
  }

  /// <summary>Gives the meshes to the renderer, and returns them in the order in which they came.</summary>
  /// <exception cref="InvalidOperationException">
  ///   Something is left to send, or this was already called, or an image of the meshes was removed. In the last case the
  ///   renderer gets none of the meshes, and the upload can only be disposed.
  /// </exception>
  public IReadOnlyList<MeshId> Complete() {
    Verify();
    if (!_plan.IsComplete) { throw new InvalidOperationException("The upload is not complete. Call Advance."); }

    foreach (ref readonly var mesh in _buffers.AsSpan())
      if (mesh.Surface.Image is { } image &&
          !_images.Contains(image)) {
        throw new InvalidOperationException($"The image {image.Index} of a mesh was removed during the upload.");
      }

    var result = new MeshId[_buffers.Length];
    for (var index = 0; index < result.Length; index++) {
      result[index] = _store.Add(_buffers[index]);
      _buffers[index] = default;
    }

    Close();
    return result;
  }

  private static IEnumerable<int> GetSizes(MeshData mesh)
    => [checked(mesh.Vertices.Length * Unsafe.SizeOf<MeshVertex>()), checked(mesh.Indices.Length * sizeof(uint))];

  private void Verify() {
    _device.Verify();
    if (_isClosed) { throw new InvalidOperationException("The upload was already completed or disposed."); }

    if (_hasFailed) { throw new InvalidOperationException("The upload failed. Dispose it."); }
  }

  private void Close() {
    if (_transfer is not null) { SDL3.SDL_ReleaseGPUTransferBuffer(_device.Handle, _transfer); }

    _transfer = null;
    Array.Clear(_meshes);
    _store.Close(this);
    _isClosed = true;
  }

  private void CopyToTransfer(IReadOnlyList<UploadPart> parts) {
    // Cycling hands out unused memory when the GPU still reads the previous part.
    var mapped = SDL3.SDL_MapGPUTransferBuffer(_device.Handle, GetTransfer(), true);
    if (mapped == 0) { throw SdlException.FromLastError("SDL_MapGPUTransferBuffer"); }

    var target = new Span<byte>((void*)mapped, _plan.StepSize);
    foreach (var part in parts) GetBytes(part.Buffer).Slice(part.Offset, part.Length).CopyTo(target[part.Start..]);

    SDL3.SDL_UnmapGPUTransferBuffer(_device.Handle, _transfer);
    foreach (var part in parts) Measure(part);
  }

  private SDL_GPUTransferBuffer* GetTransfer() {
    if (_transfer is not null) { return _transfer; }

    return _transfer = _device.CreateTransferBuffer((uint)_plan.StepSize,
      SDL_GPUTransferBufferUsage.SDL_GPU_TRANSFERBUFFERUSAGE_UPLOAD);
  }

  /// <summary>Each mesh has two buffers in the plan: its vertices and then its indices.</summary>
  private ReadOnlySpan<byte> GetBytes(int buffer) {
    var (mesh, part) = Math.DivRem(buffer, 2);
    return part == 0 ? MemoryMarshal.AsBytes(_meshes[mesh].Vertices) : MemoryMarshal.AsBytes(_meshes[mesh].Indices);
  }

  private SDL_GPUBuffer* GetBuffer(int buffer) {
    var (mesh, part) = Math.DivRem(buffer, 2);
    return part == 0 ? _buffers[mesh].Vertices : _buffers[mesh].Indices;
  }

  private void CreateBuffer(int buffer) {
    if (GetBuffer(buffer) is not null) { return; }

    var size = (uint)GetBytes(buffer).Length;
    var (mesh, part) = Math.DivRem(buffer, 2);
    ref var target = ref _buffers[mesh];
    target = part == 0
      ? target with { Vertices = _device.CreateBuffer(size, SDL_GPUBufferUsageFlags.SDL_GPU_BUFFERUSAGE_VERTEX) }
      : target with {
        Indices = _device.CreateBuffer(size, SDL_GPUBufferUsageFlags.SDL_GPU_BUFFERUSAGE_INDEX),
        IndexCount = (uint)_meshes[mesh].Indices.Length
      };
  }

  /// <summary>Grows the box around a mesh with the vertices that start in a part, so that none is missed.</summary>
  private void Measure(UploadPart part) {
    var (mesh, kind) = Math.DivRem(part.Buffer, 2);
    if (kind != 0) { return; }

    var size = Unsafe.SizeOf<MeshVertex>();
    var first = (part.Offset + size - 1) / size;
    var end = (part.Offset + part.Length + size - 1) / size;
    ref var target = ref _buffers[mesh];
    var bounds = target.Bounds.Union(Bounds.Of(_meshes[mesh].Vertices.AsSpan(first..end)));
    target = target with { Bounds = bounds };
  }
}
