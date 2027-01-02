// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Assets;
using Hecate.Platform;

namespace Hecate.Hosting;

/// <summary>Runs a game in a window, from its start to its end.</summary>
public static class GameHost {
  /// <summary>
  ///   Opens the window, loads the game, and calls it in each frame until it or the player ends it. Everything is released
  ///   before this returns or throws.
  /// </summary>
  /// <param name="options">What the host needs to know about the game.</param>
  /// <param name="create">Creates the game, when there is a window but still no graphics card.</param>
  /// <returns>
  ///   The exit code of the program: 0, or 1 when a file or the computer does not let the game run, after writing why.
  /// </returns>
  /// <exception cref="PlatformNotSupportedException">The system is not Windows x64.</exception>
  public static int Run(GameOptions options, Func<GameContext, Game> create) {
    ArgumentNullException.ThrowIfNull(options);
    ArgumentNullException.ThrowIfNull(create);
    try {
      new GameLoop(new SdlBackend(), options, create).Run();
      return 0;
    }
    catch (Exception error) when (error is AssetException or SdlException) {
      Console.Error.WriteLine(error.Message);
      return 1;
    }
  }
}
