// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Hosting;

namespace Hecate.Testing;

/// <summary>Runs a game as <see cref="GameHost" /> does, without a window, a graphics card, or a sound card.</summary>
public static class TestHost {
  /// <summary>Creates and loads a game. What follows is up to the test, one frame at a time.</summary>
  /// <param name="options">What the program gives to <see cref="GameHost.Run" />.</param>
  /// <param name="create">Creates the game.</param>
  /// <param name="settings">How the test runs it, or null for the defaults.</param>
  /// <returns>The game, before its first frame. Dispose it to close the game.</returns>
  /// <exception cref="TimeoutException">A work of the loading took more than the limit.</exception>
  public static TestRun<T> Start<T>(GameOptions options, Func<GameContext, T> create, TestOptions? settings = null)
    where T : Game {
    ArgumentNullException.ThrowIfNull(options);
    ArgumentNullException.ThrowIfNull(create);
    return new TestRun<T>(options, create, settings ?? new TestOptions());
  }
}
