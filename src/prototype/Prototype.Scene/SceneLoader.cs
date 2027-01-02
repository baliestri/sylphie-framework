// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Assets;
using Hecate.Engine;
using Hecate.Graphics;
using Roxy.Entities;

namespace Prototype.Scene;

/// <summary>Goes from one scene to the other: releases the first, reads the files, and sends the meshes.</summary>
/// <remarks>
///   The board and the blocks are in both scenes and are loaded again each time, to show that nothing is left behind. A
///   game would keep them in a set of their own, which lives longer than a scene.
/// </remarks>
/// <param name="graphics">What receives the meshes. Dispose this before it.</param>
/// <param name="delay">Time to wait before each file.</param>
public sealed class SceneLoader(IGraphicsResources graphics, TimeSpan delay) : IDisposable {
  private const float READING = 0.9f; // Part of the progress that belongs to the files.

  private readonly static string _directory = Path.Combine(AppContext.BaseDirectory, "Assets");

  private readonly Runtime _runtime = new RuntimeBuilder().AddModule<EngineModule>().AddModule<SceneModule>().Build();
  private CancellationTokenSource? _cancellation;
  private SceneFiles? _files;
  private IReadOnlyList<MeshId> _meshes = [];
  private Task? _reading;
  private IUpload<MeshId>? _upload;
  private World? _world;

  /// <summary>The scene that was asked for last.</summary>
  public Landmark Landmark { get; private set; }

  /// <summary>What moves in the scene, or null while there is none.</summary>
  public SceneStage? Stage { get; private set; }

  /// <summary>Copies the scene to a frame, or null while there is none.</summary>
  public RenderExtractor? Extractor { get; private set; }

  /// <summary>How much of the scene is loaded, from 0 to 1, or null when nothing is being loaded.</summary>
  public float? Progress
    => _upload is not null ? READING + (1 - READING) * _upload.Progress : _files?.Progress * READING;

  /// <inheritdoc />
  public void Dispose() {
    StopLoading();
    (Stage, Extractor) = (null, null);
    _world?.Dispose();
    _world = null;
    foreach (var mesh in _meshes) graphics.RemoveMesh(mesh);

    _meshes = [];
  }

  /// <summary>Releases what there is, loaded or not, and starts to load a scene.</summary>
  public void Load(Landmark landmark) {
    Dispose();
    Landmark = landmark;
    _cancellation = new CancellationTokenSource();
    _files = new SceneFiles(_directory, landmark, delay);
    _reading = _files.LoadAsync(_cancellation.Token);
  }

  /// <summary>Does the part of the work that belongs to a frame. Returns true when the scene becomes ready.</summary>
  /// <exception cref="AssetException">A file is missing or damaged. Another scene can be loaded.</exception>
  public bool Update() {
    if (_files is null ||
        _reading is not { IsCompleted: true }) { return false; }

    try {
      if (_upload is null) {
        _reading.GetAwaiter().GetResult(); // It already ended, so this only throws what went wrong.
        _upload = graphics.BeginUpload(_files.Models.SelectMany(model => model.Meshes));
      }

      if (_upload.Advance()) { return false; }

      _meshes = _upload.Complete();
      _world = _runtime.CreateWorld();
      Stage = new SceneStage(_world, new ShapeModel(_files.Models, _meshes));
      Extractor = new RenderExtractor(_world);
    }
    catch {
      Dispose();
      throw;
    }

    StopLoading();
    return true;
  }

  /// <summary>Waits until the scene is ready, for what has no window to keep alive.</summary>
  /// <exception cref="AssetException">A file is missing or damaged.</exception>
  public void Finish() {
    while (!Update()) Thread.Sleep(1);
  }

  private void StopLoading() {
    _cancellation?.Cancel();
    _cancellation?.Dispose();
    _upload?.Dispose();
    (_cancellation, _files, _reading, _upload) = (null, null, null, null);
  }
}
