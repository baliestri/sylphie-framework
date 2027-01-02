// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Core;
using Prototype.Assets.Scenes;

namespace Prototype.Assets.Interface;

/// <summary>What the panel shows, and what the player chose on it.</summary>
/// <param name="source">What the scenes come from, such as the name of the pack and its size.</param>
internal sealed class PanelState(string source) {
  public string Source { get; } = source;

  /// <summary>The scene that is on the screen, or null while one loads.</summary>
  public Signal<LoadedScene?> Scene { get; } = new(null);

  /// <summary>Name of the scene that the player wants.</summary>
  public Signal<string> Wanted { get; } = new("");

  public Signal<float> Progress { get; } = new(0);

  /// <summary>What went wrong, or nothing.</summary>
  public Signal<string> Error { get; } = new("");

  /// <summary>Copies what the switcher has now.</summary>
  public void Update(SceneSwitcher switcher) {
    Scene.Value = switcher.Current;
    Wanted.Value = switcher.Requested ?? "";
    Progress.Value = switcher.Progress;
    Error.Value = switcher.Error ?? "";
  }
}
