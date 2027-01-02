// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Assets;
using Hecate.Platform;

namespace Prototype.Assets.Scenes;

/// <summary>
///   Keeps one scene at a time. Asking for another one removes the one that is there, even when it is not complete, so the
///   memory never has both.
/// </summary>
/// <param name="source">Where the scenes are.</param>
/// <param name="choose">Chooses the format of each texture.</param>
/// <param name="gpu">What receives the scenes.</param>
internal sealed class SceneSwitcher(
  IAssetSource source,
  Func<IReadOnlyList<TextureFormat>, TextureFormat> choose,
  ISceneGpu gpu
) : IDisposable {
  private SceneLoader? _loader;

  /// <summary>The scene to draw, or null while there is none.</summary>
  public LoadedScene? Current { get; private set; }

  /// <summary>Name of the last scene that was asked for, or null before any.</summary>
  public string? Requested { get; private set; }

  /// <summary>What went wrong with the last one, or null. Asking again tries again.</summary>
  public string? Error { get; private set; }

  /// <summary>How much of the last one is done, from 0 to 1.</summary>
  public float Progress => Current is not null ? 1 : _loader?.Progress ?? 0;

  public void Dispose()
    => Clear();

  /// <summary>Starts to load a scene, unless it is the one that is there or on its way.</summary>
  public void Request(string scene) {
    if (Error is null &&
        string.Equals(Requested, scene, StringComparison.Ordinal)) { return; }

    Clear();
    (Requested, Error) = (scene, null);
    _loader = new SceneLoader(source, scene, choose, gpu);
  }

  /// <summary>Does a small part of the work. Call it once in each frame.</summary>
  public void Advance() {
    if (_loader is null) { return; }

    try { Current = _loader.Advance(); }
    catch (Exception error) when (error is AssetException or SdlException) { Error = error.Message; }

    if (Current is null &&
        Error is null) { return; }

    _loader.Dispose();
    _loader = null;
  }

  private void Clear() {
    _loader?.Dispose();
    Current?.Dispose();
    (_loader, Current) = (null, null);
  }
}
