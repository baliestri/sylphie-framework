// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Hosting;
using Hecate.Testing;
using Hecate.UI;
using Prototype.Loading;

namespace Prototype.Hd2d.Tests;

/// <summary>Runs the whole program without a window.</summary>
internal static class Showcase {
  private readonly static GameOptions _options = new("Hd2d") { Width = 1920, Height = 1080 };
  private readonly static TestOptions _settings = new() { FrameTime = TimeSpan.FromMilliseconds(50) };

  /// <summary>Drawn once, because it takes longer than the rest of a test. No game changes it.</summary>
  private readonly static Atlas _atlas = CreateAtlas();

  /// <summary>Starts a game whose interface does not move by itself, and runs its first frame.</summary>
  public static TestRun<VillageGame> Start(params string[] arguments) {
    var run = TestHost.Start(_options,
      context => new VillageGame(context, VillageOptions.Parse(arguments), _atlas)
        { IsAnimated = false, ShowsReadings = false },
      _settings);
    run.Advance();
    return run;
  }

  /// <summary>Starts the program as the player does, behind its loading screen, and with everything from its files.</summary>
  public static TestRun<VillageGame> Open(params string[] arguments)
    => TestHost.Start(_options with { LoadingScreen = new LogoScreen() },
      context => new VillageGame(context, VillageOptions.Parse(arguments)));

  private static Atlas CreateAtlas() {
    var atlas = ShowcaseTheme.CreateAtlas();
    atlas.Update(_options.Height, 0);
    return atlas;
  }
}
