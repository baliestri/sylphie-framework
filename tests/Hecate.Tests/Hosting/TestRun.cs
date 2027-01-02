// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Hosting;

namespace Hecate.Tests.Hosting;

/// <summary>A game that started, one frame at a time.</summary>
internal sealed class TestRun : IDisposable {
  private FakeGame? _game;

  public TestRun(FakeBackend backend, Action<FakeGame> prepare, GameOptions options) {
    Loop = new GameLoop(backend, options, context =>
    {
      _game = new FakeGame(backend, context);
      prepare(_game);
      return _game;
    });
    IsRunning = Loop.Start();
  }

  public GameLoop Loop { get; }
  public FakeGame Game => _game!;

  /// <summary>Whether the loading reached its end.</summary>
  public bool IsRunning { get; }

  public void Dispose()
    => Loop.Close(false);

  public void Advance(int frames = 1) {
    for (var frame = 0; frame < frames; frame++) Assert.True(Loop.Advance());
  }
}
