// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Hosting;
using Hecate.Testing;
using Hecate.UI;
using Prototype.Loading;

namespace Prototype.Interface.Tests;

/// <summary>Runs the whole program without a window.</summary>
internal static class Showcase {
  private readonly static GameOptions _options = new("Interface") { Width = 1920, Height = 1080 };
  private readonly static TestOptions _settings = new() { FrameTime = TimeSpan.FromMilliseconds(50) };

  /// <summary>Drawn once, because it takes longer than the rest of a test. No game changes it.</summary>
  private readonly static Atlas _atlas = CreateAtlas();

  /// <summary>Starts a game whose interface does not move by itself, and runs its first frame.</summary>
  public static TestRun<InterfaceGame> Start(Page page) {
    var run = TestHost.Start(_options,
      context => new InterfaceGame(context, InterfaceOptions.Parse([]) with { Page = page }, _atlas)
        { IsAnimated = false },
      _settings);
    run.Advance();
    return run;
  }

  /// <summary>Starts the program as the player does, behind its loading screen, and with everything from its files.</summary>
  public static TestRun<InterfaceGame> Open(Page page)
    => TestHost.Start(_options with { LoadingScreen = new LogoScreen() },
      context => new InterfaceGame(context, InterfaceOptions.Parse([]) with { Page = page }));

  /// <summary>Returns a copy of the rectangles of the last frame.</summary>
  public static UiQuad[] GetQuads(this TestRun<InterfaceGame> run)
    => [.. run.Game.Quads];

  private static Atlas CreateAtlas() {
    var files = new InterfaceFiles();
    files.LoadAsync().GetAwaiter().GetResult();
    var atlas = files.CreateAtlas();
    atlas.Update(_options.Height, 0);
    return atlas;
  }
}
