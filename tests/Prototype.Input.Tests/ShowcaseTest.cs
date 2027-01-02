// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Hosting;
using Hecate.Testing;
using Hecate.UI;
using Prototype.Loading;

namespace Prototype.Input.Tests;

/// <summary>A test that runs the whole program, whose bindings are in a directory of its own.</summary>
public abstract class ShowcaseTest : IDisposable {
  private readonly static GameOptions _options = new("Input") { Width = 1920, Height = 1080 };
  private readonly static TestOptions _settings = new() { FrameTime = TimeSpan.FromMilliseconds(50) };

  /// <summary>Drawn once, because it takes longer than the rest of a test. No game changes it.</summary>
  private readonly static Atlas _atlas = CreateAtlas();

  private readonly string _directory = Directory.CreateTempSubdirectory("hecate-input-").FullName;
  private readonly List<TestRun<InputGame>> _runs = [];

  /// <summary>Closes the games, and removes what they wrote.</summary>
  public void Dispose() {
    try {
      foreach (var run in _runs) run.Dispose();
    }
    finally { Directory.Delete(_directory, true); }

    GC.SuppressFinalize(this);
  }

  private protected BindingsFile GetFile(string name = "input.json")
    => new(Path.Combine(_directory, name));

  /// <summary>Starts a game whose interface does not move by itself, and runs its first frame.</summary>
  private protected TestRun<InputGame> Start(BindingsFile? file = null) {
    var run = TestHost.Start(_options,
      context => new InputGame(context, InputOptions.Parse([]), file ?? GetFile(), _atlas) { IsAnimated = false },
      _settings);
    _runs.Add(run);
    run.Advance();
    return run;
  }

  /// <summary>Starts the program as the player does, behind its loading screen, and with everything from its files.</summary>
  private protected static TestRun<InputGame> Open(BindingsFile file)
    => TestHost.Start(_options with { LoadingScreen = new LogoScreen() },
      context => new InputGame(context, InputOptions.Parse([]), file));

  private static Atlas CreateAtlas() {
    var atlas = ShowcaseTheme.CreateAtlas();
    atlas.Update(_options.Height, 0);
    return atlas;
  }
}
