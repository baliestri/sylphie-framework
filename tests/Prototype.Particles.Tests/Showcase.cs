// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Assets;
using Hecate.Hosting;
using Hecate.Testing;
using Prototype.Loading;
using FontAtlas = Hecate.UI.Atlas;

namespace Prototype.Particles.Tests;

/// <summary>Runs the whole program without a window.</summary>
internal static class Showcase {
  private readonly static GameOptions _options = new("Particles") { Width = 1920, Height = 1080 };
  private readonly static TestOptions _settings = new() { FrameTime = TimeSpan.FromMilliseconds(50) };

  /// <summary>Drawn once, because it takes longer than the rest of a test. No game changes it.</summary>
  private readonly static FontAtlas _atlas = CreateAtlas();

  private readonly static ImageData _picture = Atlas.Create();

  /// <summary>Starts a game whose interface does not move by itself, and runs its first frame.</summary>
  public static TestRun<ParticlesGame> Start(params string[] arguments) {
    var run = TestHost.Start(_options,
      context => new ParticlesGame(context, ParticleOptions.Parse(arguments), _atlas, _picture)
        { IsAnimated = false, ShowsReadings = false },
      _settings);
    run.Advance();
    return run;
  }

  /// <summary>Starts the program as the player does, behind its loading screen, and with everything from its files.</summary>
  public static TestRun<ParticlesGame> Open(params string[] arguments)
    => TestHost.Start(_options with { LoadingScreen = new LogoScreen() },
      context => new ParticlesGame(context, ParticleOptions.Parse(arguments)));

  private static FontAtlas CreateAtlas() {
    var atlas = ShowcaseTheme.CreateAtlas();
    atlas.Update(_options.Height, 0);
    return atlas;
  }
}
