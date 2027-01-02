// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Diagnostics;
using Hecate.Assets;
using Hecate.Graphics;

namespace Prototype.Assets.Scenes;

/// <summary>
///   Loads one scene: another thread reads it, and the thread of the window sends it to the GPU in parts, one in each
///   frame. Disposing it at any moment leaves nothing behind.
/// </summary>
internal sealed class SceneLoader : IDisposable {
  private const float READ_PART = 0.5f; // Of the progress. The textures and the meshes share the rest.

  private readonly CancellationTokenSource _cancellation = new();
  private readonly ISceneGpu _gpu;
  private readonly Task<(SceneContent Content, TimeSpan Time)> _reading;
  private readonly AssetSet _set = new();
  private readonly long _start = Stopwatch.GetTimestamp();
  private readonly Queue<int[]> _waiting = new(); // Places of the textures of each upload that did not start.
  private ImageId?[] _images = []; // Null for the ones that are not complete.
  private bool _isClosed;
  private IUpload<MeshId>? _meshes;
  private int[] _places = []; // Of the textures of the upload in progress.
  private TimeSpan _sending;
  private IUpload<ImageId>? _textures;

  /// <summary>Starts to read a scene.</summary>
  /// <param name="source">Where the scene is.</param>
  /// <param name="scene">Name of the scene.</param>
  /// <param name="choose">Chooses the format of each texture.</param>
  /// <param name="gpu">What receives the scene.</param>
  public SceneLoader(IAssetSource source, string scene, Func<IReadOnlyList<TextureFormat>, TextureFormat> choose,
    ISceneGpu gpu) {
    _gpu = gpu;
    _reading = ReadAsync(source.AddScene(_set, scene, choose), _cancellation.Token);
  }

  /// <summary>How much is done, from 0 to 1.</summary>
  public float Progress {
    get
    {
      if (!_reading.IsCompletedSuccessfully) { return _set.Progress * READ_PART; }

      var sent = _images.Count(image => image is not null) + (_textures?.Progress ?? 0) * _places.Length;
      var textures = _images.Length == 0 ? 0 : sent / _images.Length;
      return READ_PART + (1 - READ_PART) / 2 * (textures + (_meshes?.Progress ?? 0));
    }
  }

  /// <summary>
  ///   Stops what is being read, and releases what is in the GPU. What another thread still reads is not waited for, and
  ///   nobody uses it.
  /// </summary>
  public void Dispose() {
    if (_isClosed) { return; }

    _isClosed = true;
    _cancellation.Cancel();
    _ = _reading.ContinueWith(task =>
    {
      _ = task.Exception; // Nobody else looks at it.
      _cancellation.Dispose();
    }, CancellationToken.None, TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
    _meshes?.Dispose();
    _textures?.Dispose();
    foreach (var image in _images)
      if (image is { } complete) { _gpu.Remove(complete); }
  }

  /// <summary>
  ///   Does a small part of the work, once in each frame. Returns the scene when it is ready, which then belongs to who
  ///   called, and null before that.
  /// </summary>
  /// <exception cref="AssetException">Something of the scene is missing or damaged.</exception>
  public LoadedScene? Advance() {
    ObjectDisposedException.ThrowIf(_isClosed, this);
    if (!_reading.IsCompleted) { return null; }

    var (content, reading) = _reading.GetAwaiter().GetResult(); // It is complete, so this only throws what went wrong.
    var start = Stopwatch.GetTimestamp();
    var meshes = Send(content);
    _sending += Stopwatch.GetElapsedTime(start);
    if (meshes is null) { return null; }

    var scene = new LoadedScene(_gpu, content, [.. _images.Select(image => image.GetValueOrDefault())], meshes,
      new LoadTimes(reading, _sending, Stopwatch.GetElapsedTime(_start)));
    _images = []; // They belong to the scene now.
    Dispose();
    return scene;
  }

  /// <summary>Sends the next part: all the textures, and then the meshes, which need to know them.</summary>
  private IReadOnlyList<MeshId>? Send(SceneContent content) {
    if (_images.Length == 0 &&
        _meshes is null) { Prepare(content.Textures); }

    if (_textures is null &&
        _waiting.TryDequeue(out var places)) {
      _places = places;
      _textures = _gpu.BeginTextures([.. places.Select(place => content.Textures[place])]);
    }

    if (_textures is not null) {
      if (_textures.Advance()) { return null; }

      var complete = _textures.Complete();
      for (var index = 0; index < _places.Length; index++) _images[_places[index]] = complete[index];

      (_textures, _places) = (null, []);
      return null;
    }

    _meshes ??= _gpu.BeginMeshes(content.Meshes, [.. _images.Select(image => image.GetValueOrDefault())]);
    return _meshes.Advance() ? null : _meshes.Complete();
  }

  /// <summary>An upload has one filter for all of its textures.</summary>
  private void Prepare(IReadOnlyList<SceneTexture> textures) {
    _images = new ImageId?[textures.Count];
    foreach (var group in Enumerable.Range(0, textures.Count).GroupBy(place => textures[place].Filter))
      _waiting.Enqueue([.. group]);
  }

  private async Task<(SceneContent, TimeSpan)> ReadAsync(Func<SceneContent> get, CancellationToken cancellation) {
    await _set.LoadAsync(cancellation).ConfigureAwait(false);
    return (get(), Stopwatch.GetElapsedTime(_start));
  }
}
