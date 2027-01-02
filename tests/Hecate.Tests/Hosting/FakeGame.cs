// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Graphics;
using Hecate.Hosting;

namespace Hecate.Tests.Hosting;

/// <summary>A game whose parts each test gives.</summary>
internal sealed class FakeGame(FakeBackend backend, GameContext context) : Game {
  public GameContext Context => context;
  public Action? OnLoad { get; set; }
  public Action<GameTime>? OnUpdate { get; set; }
  public Action<float>? OnFixedUpdate { get; set; }
  public Action<FrameView>? OnDraw { get; set; }
  public Action? OnClose { get; set; }

  public override void Load()
    => OnLoad?.Invoke();

  public override void Update(in GameTime time)
    => OnUpdate?.Invoke(time);

  public override void FixedUpdate(float seconds)
    => OnFixedUpdate?.Invoke(seconds);

  public override void Draw(RenderFrame frame, in FrameView view)
    => OnDraw?.Invoke(view);

  public override void Close() {
    backend.Log.Add("-game");
    OnClose?.Invoke();
  }
}
