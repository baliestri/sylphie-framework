// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using Hecate.Assets;
using Hecate.Platform;
using SDL;

namespace Hecate.Graphics;

/// <summary>Draws a <see cref="RenderFrame" /> to the window of a device.</summary>
public sealed unsafe partial class SceneRenderer : IDisposable {
  private const uint SHADOW_SIZE = 4096;
  private readonly static Vector3 _background = new(0.035f, 0.04f, 0.06f);
  private readonly AirVolume _air;
  private readonly BillboardBuffer _billboards;
  private readonly CardBuffer _cards;
  private readonly GpuDevice _device;
  private readonly FocusTargets _focus;
  private readonly InstanceBuffer _instances;
  private readonly LayerTargets _layer;
  private readonly LightBuffer _lights;
  private readonly LiquidBuffer _liquids;
  private readonly MeshStore _meshes;
  private readonly OverlayPass _overlay;
  private readonly ShapePoints _shapePoints = new();
  private readonly RenderTargets _targets;
  private AirShape _airShape;
  private ColorTableStore? _colorTables;
  private ImageStore? _images;
  private bool _isDisposed;
  private SDL_GPUSampler* _linear;
  private SDL_GPUSampler* _linearRepeated;
  private SDL_GPUSampler* _nearest;
  private SDL_GPUSampler* _nearestRepeated;
  private SDL_GPUTexture* _noBloom;
  private SDL_GPUTexture* _noOcclusion;
  private GpuPipelines? _pipelines;
  private OptionalTextures _prepared;
  private SDL_GPUTexture* _shadow;
  private SDL_GPUSampler* _shadowSampler;
  private OptionalTextures _used;

  /// <summary>Prepares the renderer of a device.</summary>
  /// <param name="device">Device to draw with, which accepts one renderer.</param>
  /// <param name="shaderDirectory">Directory of the compiled shaders.</param>
  /// <exception cref="AssetException">A shader is missing or is not valid.</exception>
  [SuppressMessage("ReSharper", "UnusedMember.Global",
    Justification = "For a program without Hecate.Hosting, which creates it in parts.")]
  public SceneRenderer(GpuDevice device, string shaderDirectory) : this(device, shaderDirectory, TimeSpan.MaxValue) { }

  /// <summary>Creates what does not take long, and then the rest until the time passes.</summary>
  private SceneRenderer(GpuDevice device, string shaderDirectory, TimeSpan time) {
    ArgumentNullException.ThrowIfNull(device);
    ArgumentException.ThrowIfNullOrWhiteSpace(shaderDirectory);
    _device = device;
    _air = new AirVolume(device);
    _billboards = new BillboardBuffer(device);
    _cards = new CardBuffer(device);
    _lights = new LightBuffer(device);
    _meshes = new MeshStore(device);
    _instances = new InstanceBuffer(device, mesh => _meshes[mesh].Bounds);
    _liquids = new LiquidBuffer(device, mesh => _meshes[mesh].Bounds);
    _overlay = new OverlayPass(device);
    _focus = new FocusTargets(device);
    _layer = new LayerTargets(device);
    _targets = new RenderTargets(device);
    _device.AttachRenderer();
    try {
      _pipelines = new GpuPipelines(device, shaderDirectory);
      _colorTables = new ColorTableStore(device);
      _images = new ImageStore(device);
      _linear = device.CreateSampler(SDL_GPUFilter.SDL_GPU_FILTER_LINEAR);
      _nearest = device.CreateSampler(SDL_GPUFilter.SDL_GPU_FILTER_NEAREST);
      _linearRepeated = device.CreateSampler(SDL_GPUFilter.SDL_GPU_FILTER_LINEAR, isRepeated: true);
      _nearestRepeated = device.CreateSampler(SDL_GPUFilter.SDL_GPU_FILTER_NEAREST, isRepeated: true);
      _shadowSampler = device.CreateSampler(SDL_GPUFilter.SDL_GPU_FILTER_LINEAR, true);
      _noBloom = device.CreateImage(1, 1, [0, 0, 0, 255], SDL_GPUTextureFormat.SDL_GPU_TEXTUREFORMAT_R8G8B8A8_UNORM);
      _noOcclusion = device.CreateImage(1, 1, [255], GpuPipelines.OCCLUSION_FORMAT);
      _shadow = device.CreateTexture(SHADOW_SIZE, SHADOW_SIZE, GpuPipelines.DEPTH_FORMAT,
        SDL_GPUTextureUsageFlags.SDL_GPU_TEXTUREUSAGE_DEPTH_STENCIL_TARGET |
        SDL_GPUTextureUsageFlags.SDL_GPU_TEXTUREUSAGE_SAMPLER);
      if (time > TimeSpan.Zero) { Plan.Advance(time); }
    }
    catch {
      Dispose();
      throw;
    }
  }

  /// <summary>What it took to draw the last frame. It does not have the time of the GPU, which SDL does not measure.</summary>
  public RenderStatistics Statistics { get; private set; }

  /// <summary>Creates the rest of the renderer.</summary>
  internal SetupPlan Plan => _pipelines!.Plan;

  /// <inheritdoc />
  public void Dispose() {
    _device.Verify();
    if (_isDisposed) { return; }

    _ = SDL3.SDL_WaitForGPUIdle(_device.Handle);
    _air.Dispose();
    _billboards.Dispose();
    _cards.Dispose();
    _colorTables?.Dispose();
    _colorTables = null;
    _images?.Dispose();
    _images = null;
    _instances.Dispose();
    _lights.Dispose();
    _liquids.Dispose();
    _meshes.Dispose();
    _overlay.Dispose();
    _focus.Dispose();
    _layer.Dispose();
    _targets.Dispose();
    _pipelines?.Dispose();
    _pipelines = null;
    ReleaseTexture(ref _noBloom);
    ReleaseTexture(ref _noOcclusion);
    ReleaseTexture(ref _shadow);
    ReleaseSampler(ref _linear);
    ReleaseSampler(ref _nearest);
    ReleaseSampler(ref _linearRepeated);
    ReleaseSampler(ref _nearestRepeated);
    ReleaseSampler(ref _shadowSampler);
    _device.DetachRenderer();
    _isDisposed = true;
  }

  /// <summary>
  ///   Starts to create a renderer in parts, for a game that shows something while it loads. Nothing else changes, and the
  ///   device accepts no other renderer in the meantime.
  /// </summary>
  /// <param name="device">Device to draw with, which accepts one renderer.</param>
  /// <param name="shaderDirectory">Directory of the compiled shaders.</param>
  /// <exception cref="AssetException">A shader is missing or is not valid.</exception>
  public static RendererSetup Begin(GpuDevice device, string shaderDirectory)
    => new(new SceneRenderer(device, shaderDirectory, TimeSpan.Zero));

  /// <summary>
  ///   Sends a whole mesh to the GPU at once, where it stays until it is removed or the renderer is disposed.
  /// </summary>
  /// <exception cref="ArgumentException">The mesh is empty, or has an image, which was not given with it.</exception>
  public MeshId AddMesh(MeshData mesh)
    => AddMesh(mesh, MeshSurface.Create);

  /// <summary>
  ///   Sends a whole mesh to the GPU at once, as <see cref="AddMesh(MeshData)" /> does, and shows an image on it.
  /// </summary>
  /// <param name="mesh">
  ///   Mesh to send. The <see cref="MeshVertex.TextureCoordinate" /> of its vertices say where the image is, and its
  ///   <see cref="MeshData.Image" /> does not matter.
  /// </param>
  /// <param name="image">Image of <see cref="AddImage(ModelImage)" />, which has to exist while the mesh is drawn.</param>
  /// <exception cref="ArgumentException">
  ///   The mesh is empty, or its mask is not valid, or the image was removed, or is not of this renderer.
  /// </exception>
  public MeshId AddMesh(MeshData mesh, ImageId image)
    => AddMesh(mesh, data => MeshSurface.Create(data, image));

  /// <summary>Starts to send meshes to the GPU in parts, while the game goes on.</summary>
  /// <param name="meshes">Meshes to send. They must not change until the end.</param>
  /// <param name="bytesPerFrame">Most bytes that each call to <see cref="MeshUpload.Advance" /> sends.</param>
  /// <exception cref="ArgumentException">A mesh is empty, or has an image, which was not given with it.</exception>
  public MeshUpload BeginUpload(IEnumerable<MeshData> meshes, int bytesPerFrame = MeshUpload.DEFAULT_BYTES_PER_FRAME)
    => BeginUpload(meshes, MeshSurface.Create, bytesPerFrame);

  /// <summary>Starts to send meshes to the GPU in parts, while the game goes on, and shows images on them.</summary>
  /// <param name="meshes">Meshes to send. They must not change until the end.</param>
  /// <param name="images">
  ///   The images of <see cref="ModelData.Images" />, in the same order. They belong to the game, and have to exist while
  ///   the meshes are drawn.
  /// </param>
  /// <param name="bytesPerFrame">Most bytes that each call to <see cref="MeshUpload.Advance" /> sends.</param>
  /// <exception cref="ArgumentException">
  ///   A mesh is empty, or its mask is not valid, or its image is not in the list, was removed, or is not of this renderer.
  /// </exception>
  public MeshUpload BeginUpload(IEnumerable<MeshData> meshes, IReadOnlyList<ImageId> images,
    int bytesPerFrame = MeshUpload.DEFAULT_BYTES_PER_FRAME) {
    ArgumentNullException.ThrowIfNull(images);
    return BeginUpload(meshes, mesh => MeshSurface.Create(mesh, images), bytesPerFrame);
  }

  /// <summary>Releases a mesh. What was already drawn is not affected, and the next frames cannot use it.</summary>
  /// <exception cref="ArgumentException">The mesh was already removed, or is not of this renderer.</exception>
  public void RemoveMesh(MeshId mesh) {
    _device.Verify();
    ObjectDisposedException.ThrowIf(_isDisposed, this);
    _meshes.Remove(mesh);
  }

  /// <summary>
  ///   Sends an image to the GPU at once, for billboards and meshes to show, where it stays until it is removed or the
  ///   renderer is disposed.
  /// </summary>
  /// <param name="image">Image to send, with at most 16384 pixels on each side.</param>
  /// <param name="filter">How it is stretched, whatever shows it.</param>
  /// <exception cref="ArgumentOutOfRangeException">
  ///   The size is not valid, or the number of pixels is not the one of the size, or the filter does not exist.
  /// </exception>
  public ImageId AddImage(ImageData image, ImageFilter filter = ImageFilter.Linear)
    => AddImage(ImageSource.Create(image, filter, nameof(image)));

  /// <summary>Sends an image of a model to the GPU at once, as the other one, with the filter that it has.</summary>
  /// <exception cref="ArgumentOutOfRangeException">
  ///   The size is not valid, or the number of pixels is not the one of the size, or the filter does not exist.
  /// </exception>
  public ImageId AddImage(ModelImage image)
    => AddImage(ImageSource.Create(image, nameof(image)));

  /// <summary>Sends a texture that is ready to the GPU at once. Nothing in it is converted or expanded.</summary>
  /// <param name="texture">
  ///   Texture to send, with at most 16384 pixels on each side. Its colors have to follow what <see cref="TextureData" />
  ///   says, for billboards and for meshes.
  /// </param>
  /// <param name="filter">How it is stretched, whatever shows it.</param>
  /// <exception cref="ArgumentOutOfRangeException">
  ///   The size is not valid for the format, or the number of bytes is not the one of the size, or the format or the
  ///   filter does not exist.
  /// </exception>
  /// <exception cref="NotSupportedException">
  ///   The graphics card does not read the format. <see cref="GpuDevice.Supports" /> says it before.
  /// </exception>
  public ImageId AddImage(TextureData texture, ImageFilter filter = ImageFilter.Linear)
    => AddImage(ImageSource.Create(texture, filter, _device.Supports, nameof(texture)));

  /// <summary>Starts to send images of models to the GPU in parts, while the game goes on.</summary>
  /// <param name="images">Images to send, each one with its filter. Their pixels must not change until the end.</param>
  /// <param name="bytesPerFrame">
  ///   Most bytes that each call to <see cref="ImageUpload.Advance" /> sends, with what completes the rows, and at least
  ///   <see cref="ImageUpload.LEAST_BYTES_PER_FRAME" />.
  /// </param>
  /// <exception cref="ArgumentOutOfRangeException">
  ///   The size of an image is not valid, or its number of pixels is not the one of the size, or its filter does not
  ///   exist, or the limit is too small.
  /// </exception>
  public ImageUpload BeginImageUpload(IEnumerable<ModelImage> images,
    int bytesPerFrame = ImageUpload.DEFAULT_BYTES_PER_FRAME) {
    ArgumentNullException.ThrowIfNull(images);
    return BeginImageUpload([.. images.Select(image => ImageSource.Create(image, nameof(images)))], bytesPerFrame);
  }

  /// <summary>Starts to send images to the GPU in parts, while the game goes on.</summary>
  /// <param name="images">Images to send. Their pixels must not change until the end.</param>
  /// <param name="filter">How all of them are stretched, whatever shows them.</param>
  /// <param name="bytesPerFrame">
  ///   Most bytes that each call to <see cref="ImageUpload.Advance" /> sends, with what completes the rows, and at least
  ///   <see cref="ImageUpload.LEAST_BYTES_PER_FRAME" />.
  /// </param>
  /// <exception cref="ArgumentOutOfRangeException">
  ///   The size of an image is not valid, or its number of pixels is not the one of the size, or the filter does not
  ///   exist, or the limit is too small.
  /// </exception>
  public ImageUpload BeginImageUpload(IEnumerable<ImageData> images, ImageFilter filter = ImageFilter.Linear,
    int bytesPerFrame = ImageUpload.DEFAULT_BYTES_PER_FRAME) {
    ArgumentNullException.ThrowIfNull(images);
    return BeginImageUpload([.. images.Select(image => ImageSource.Create(image, filter, nameof(images)))],
      bytesPerFrame);
  }

  /// <summary>Starts to send textures that are ready to the GPU in parts, while the game goes on.</summary>
  /// <param name="textures">Textures to send. Their content must not change until the end.</param>
  /// <param name="filter">How all of them are stretched, whatever shows them.</param>
  /// <param name="bytesPerFrame">
  ///   Most bytes that each call to <see cref="ImageUpload.Advance" /> sends, with what completes the rows, and at least
  ///   <see cref="ImageUpload.LEAST_BYTES_PER_FRAME" />. Blocks are never divided.
  /// </param>
  /// <exception cref="ArgumentOutOfRangeException">
  ///   The size of a texture is not valid for its format, or its number of bytes is not the one of the size, or its format
  ///   or the filter does not exist, or the limit is too small.
  /// </exception>
  /// <exception cref="NotSupportedException">The graphics card does not read the format of a texture.</exception>
  public ImageUpload BeginImageUpload(IEnumerable<TextureData> textures, ImageFilter filter = ImageFilter.Linear,
    int bytesPerFrame = ImageUpload.DEFAULT_BYTES_PER_FRAME) {
    ArgumentNullException.ThrowIfNull(textures);
    return BeginImageUpload([
      .. textures.Select(texture => ImageSource.Create(texture, filter, _device.Supports, nameof(textures)))
    ], bytesPerFrame);
  }

  /// <summary>Releases an image. What was already drawn is not affected, and the next frames cannot use it.</summary>
  /// <exception cref="ArgumentException">The image was already removed, or is not of this renderer.</exception>
  public void RemoveImage(ImageId image) {
    _device.Verify();
    ObjectDisposedException.ThrowIf(_isDisposed, this);
    _images!.Remove(image);
  }

  /// <summary>
  ///   Sends a color table to the GPU at once, for <see cref="RenderFrame.ColorLookup" />, where it stays until it is
  ///   removed or the renderer is disposed.
  /// </summary>
  /// <param name="table">Table for colors in sRGB. What it has below 0 or above 1 is cut.</param>
  /// <exception cref="ArgumentOutOfRangeException">
  ///   The size is not from <see cref="ColorTableData.LEAST_SIZE" /> to <see cref="ColorTableData.GREATEST_SIZE" />, or
  ///   the number of values is not the one of the size.
  /// </exception>
  /// <exception cref="ArgumentException">A value is not finite.</exception>
  public ColorTableId AddColorTable(ColorTableData table) {
    ArgumentNullException.ThrowIfNull(table);
    _device.Verify();
    ObjectDisposedException.ThrowIf(_isDisposed, this);
    return _colorTables!.Add(table);
  }

  /// <summary>Releases a color table. What was already drawn is not affected, and the next frames cannot use it.</summary>
  /// <exception cref="ArgumentException">The table was already removed, or is not of this renderer.</exception>
  [SuppressMessage("ReSharper", "UnusedMember.Global",
    Justification = "For a game that loads the looks of each place. The showcase keeps all of its own.")]
  public void RemoveColorTable(ColorTableId table) {
    _device.Verify();
    ObjectDisposedException.ThrowIf(_isDisposed, this);
    _colorTables!.Remove(table);
  }

  /// <summary>Sets the image used by the overlay of every frame, in place of the previous one.</summary>
  public void SetOverlayImage(ImageData image) {
    ArgumentNullException.ThrowIfNull(image);
    VerifySize(image.Width, image.Height, image.Pixels, nameof(image));
    ObjectDisposedException.ThrowIf(_isDisposed, this);
    _overlay.SetImage(image);
  }

  /// <summary>Draws and presents a frame. Returns false when the window has nothing to show, such as when minimized.</summary>
  /// <exception cref="ArgumentException">The frame uses a mesh, an image, or a color table that was removed.</exception>
  public bool Render(RenderFrame frame) {
    ArgumentNullException.ThrowIfNull(frame);
    ObjectDisposedException.ThrowIf(_isDisposed, this);
    _meshes.Verify(frame, _images!);
    _images!.Verify(frame);
    _colorTables!.Verify(frame);
    return Present(frame, false);
  }

  /// <summary>
  ///   Draws and presents only the overlay of a frame, over black, for a screen without a scene, such as the one of a game
  ///   that loads. Returns false when the window has nothing to show, such as when minimized.
  /// </summary>
  public bool RenderOverlay(RenderFrame frame) {
    ArgumentNullException.ThrowIfNull(frame);
    _device.Verify();
    ObjectDisposedException.ThrowIf(_isDisposed, this);
    return Present(frame, true);
  }

  /// <summary>Draws and presents a whole frame, or only its overlay, which needs nothing of the <see cref="Plan" />.</summary>
  private bool Present(RenderFrame frame, bool isOverlay) {
    if (_device.IsMinimized) { return false; }

    var command = _device.AcquireCommand();
    SDL_GPUTexture* texture = null;
    try {
      uint width, height;
      if (!SDL3.SDL_WaitAndAcquireGPUSwapchainTexture(command, _device.Window, &texture, &width, &height)) {
        throw SdlException.FromLastError("SDL_WaitAndAcquireGPUSwapchainTexture");
      }

      if (texture is not null) {
        if (isOverlay) { RecordOverlay(command, frame, texture, width, height); }
        else { Record(command, frame, texture, width, height, false); }
      }
    }
    catch {
      // SDL forbids cancelling a command that already owns a swapchain texture. The original error matters more.
      _ = texture is not null ? SDL3.SDL_SubmitGPUCommandBuffer(command) : SDL3.SDL_CancelGPUCommandBuffer(command);
      throw;
    }

    GpuDevice.Submit(command);
    return texture is not null;
  }

  /// <summary>Draws a frame outside the window and saves it as a PNG file.</summary>
  /// <exception cref="ArgumentException">The frame uses a mesh, an image, or a color table that was removed.</exception>
  public void Capture(RenderFrame frame, int width, int height, string path) {
    ArgumentNullException.ThrowIfNull(frame);
    ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
    ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
    ArgumentException.ThrowIfNullOrWhiteSpace(path);
    ObjectDisposedException.ThrowIf(_isDisposed, this);
    _meshes.Verify(frame, _images!);
    _images!.Verify(frame);
    _colorTables!.Verify(frame);
    using var capture = new FrameCapture(_device, (uint)width, (uint)height);
    var command = _device.AcquireCommand();
    try {
      Record(command, frame, capture.Texture, (uint)width, (uint)height, true);
      capture.Download(command);
    }
    catch {
      _ = SDL3.SDL_CancelGPUCommandBuffer(command);
      throw;
    }

    capture.SubmitAndSave(command, path);
  }

  /// <summary>
  ///   Creates the textures that the effects of a frame need, and what draws its liquids, so that the first one that has
  ///   them does not take the time to do it, such as while the game loads. Nothing of it is seen, and it is never required.
  ///   The textures stay until <see cref="ReleaseUnusedTextures" /> finds them unused, and are created again when the window
  ///   changes its size, even while the effects are off. Preparing other effects adds to them, and preparing the same ones
  ///   does nothing. With the window minimized, the next frame creates them.
  /// </summary>
  /// <param name="frame">
  ///   Frame with the <see cref="RenderFrame.DepthOfField" />, the <see cref="RenderFrame.Air" />, the
  ///   <see cref="RenderFrame.AmbientOcclusion" />, the <see cref="RenderFrame.Projection" />, and the
  ///   <see cref="RenderFrame.Resolution" /> that the game will use. The rest of it does not matter, so it can be empty.
  /// </param>
  /// <param name="hasTransparent">
  ///   Whether something transparent will be seen with depth of field, or with a liquid and the
  ///   <see cref="RenderFrame.AmbientOcclusion" />, which need more textures.
  /// </param>
  /// <param name="hasLiquids">
  ///   Whether there will be liquids. What draws them is not the same with depth of field, or with the air, so a game
  ///   that turns these on and off prepares each way that it uses.
  /// </param>
  public void Prepare(RenderFrame frame, bool hasTransparent = true, bool hasLiquids = false) {
    ArgumentNullException.ThrowIfNull(frame);
    _device.Verify();
    ObjectDisposedException.ThrowIf(_isDisposed, this);
    var size = _device.WindowSize;
    var (width, height) = ((uint)size.X, (uint)size.Y);
    var area = SceneArea.Create(frame.Resolution, width, height);
    var asked = OptionalTextures.Create(frame, area, hasTransparent, hasTransparent && hasLiquids);
    var shape = asked.Air ? AirShape.Create(frame.Projection, width, height) : _airShape;
    if (!_device.IsMinimized) { CreateTextures(area, asked | _prepared, shape.GetSize(width, height)); }

    // Only now, so that the next frames do not try again what failed here. A frame that is stretched uses the texture for
    // it in any case, and the others do not need one.
    _airShape = shape;
    _prepared |= asked with { Finished = false };
    if (hasLiquids && !_device.IsMinimized) { PrepareLiquids(frame); }
  }

  /// <summary>
  ///   Releases the textures that the last frame did not use, even if they were prepared: the ones of the depth of field,
  ///   the ones that it only needs for what is transparent, also behind a liquid, the ones of the light in the air, and of
  ///   a scene with another size than the window. The next frame that needs them creates them again, which takes time,
  ///   unless
  ///   <see cref="Prepare" /> does it before.
  ///   The last frame is the one that <see cref="Render" /> or <see cref="Capture" /> drew. Nothing waits for the GPU, so
  ///   the memory is only free after it finishes the frames that use them.
  /// </summary>
  public void ReleaseUnusedTextures() {
    _device.Verify();
    ObjectDisposedException.ThrowIf(_isDisposed, this);
    _prepared &= _used;
    if (!_used.Focus) { _focus.Dispose(); }

    if (!_used.Layer) { _layer.Dispose(); }

    if (!_used.Air) { _air.Dispose(); }

    if (!_used.Finished) { _targets.ReleaseFinished(); }

    if (!_used.Solid) { _targets.ReleaseSolidDepth(); }
  }

  private static void VerifySize(int width, int height, byte[] pixels, string parameter)
    => ArgumentOutOfRangeException.ThrowIfNotEqual(pixels.Length, width * height * 4, parameter);

  private ImageId AddImage(ImageSource image) {
    using var upload = BeginImageUpload([image], int.MaxValue);
    while (upload.Advance()) {
      // All of it goes now.
    }

    return upload.Complete()[0];
  }

  private ImageUpload BeginImageUpload(ImageSource[] images, int bytesPerFrame) {
    ArgumentOutOfRangeException.ThrowIfLessThan(bytesPerFrame, ImageUpload.LEAST_BYTES_PER_FRAME);
    _device.Verify();
    ObjectDisposedException.ThrowIf(_isDisposed, this);
    return _images!.Begin(images, bytesPerFrame);
  }

  private MeshId AddMesh(MeshData mesh, Func<MeshData, MeshSurface> getSurface) {
    ArgumentNullException.ThrowIfNull(mesh);
    using var upload = BeginUpload([mesh], getSurface, int.MaxValue);
    upload.Advance();
    return upload.Complete()[0];
  }

  private MeshUpload BeginUpload(IEnumerable<MeshData> meshes, Func<MeshData, MeshSurface> getSurface,
    int bytesPerFrame) {
    ArgumentNullException.ThrowIfNull(meshes);
    ArgumentOutOfRangeException.ThrowIfLessThan(bytesPerFrame, UploadPlan.ALIGNMENT);
    _device.Verify();
    ObjectDisposedException.ThrowIf(_isDisposed, this);
    return _meshes.Begin(meshes, getSurface, _images!, bytesPerFrame);
  }

  /// <summary>Creates the textures that do not exist yet, or that have another size.</summary>
  private void CreateTextures(in SceneArea area, in OptionalTextures needed, (uint Columns, uint Rows) air) {
    _targets.Resize(area.Width, area.Height, needed.Finished, needed.Solid);
    _focus.Resize(area.Width, area.Height, needed.Focus);
    _layer.Resize(area.Width, area.Height, needed.Layer);
    if (needed.Air) { _air.Resize(air.Columns, air.Rows); }
  }

  private void ReleaseTexture(ref SDL_GPUTexture* texture) {
    if (texture is not null) { SDL3.SDL_ReleaseGPUTexture(_device.Handle, texture); }

    texture = null;
  }

  private void ReleaseSampler(ref SDL_GPUSampler* sampler) {
    if (sampler is not null) { SDL3.SDL_ReleaseGPUSampler(_device.Handle, sampler); }

    sampler = null;
  }
}
