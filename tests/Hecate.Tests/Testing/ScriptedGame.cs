// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Graphics;
using Hecate.Hosting;

namespace Hecate.Tests.Testing;

/// <summary>A game whose parts each test gives.</summary>
internal sealed class ScriptedGame(GameContext context) : Game {
  public GameContext Context => context;
  public Action? OnLoad { get; init; }
  public Action<GameTime>? OnUpdate { get; init; }
  public Action<RenderFrame>? OnDraw { get; init; }
  public Action? OnClose { get; init; }

  public int Updates { get; private set; }
  public int Draws { get; private set; }
  public int Closes { get; private set; }
  public GameTime Time { get; private set; }

  public override void Load()
    => OnLoad?.Invoke();

  public override void Update(in GameTime time) {
    (Updates, Time) = (Updates + 1, time);
    OnUpdate?.Invoke(time);
  }

  public override void Draw(RenderFrame frame, in FrameView view) {
    Draws++;
    OnDraw?.Invoke(frame);
  }

  public override void Close() {
    Closes++;
    OnClose?.Invoke();
  }
}
