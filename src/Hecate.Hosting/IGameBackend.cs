// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Hecate.Hosting;

/// <summary>What the loop needs from the computer. A test has one without a window, a graphics card, or real time.</summary>
internal interface IGameBackend {
  /// <summary>Time since any moment, which never goes back.</summary>
  TimeSpan Now { get; }

  void Wait(TimeSpan time);

  /// <summary>Creates the window, which is not seen yet.</summary>
  IGameWindow OpenWindow(GameOptions options);
}
