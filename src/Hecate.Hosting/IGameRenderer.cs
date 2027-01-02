// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Assets;
using Hecate.Graphics;

namespace Hecate.Hosting;

/// <summary>The members are the ones of <see cref="SceneRenderer" /> that do not belong to the game.</summary>
internal interface IGameRenderer : IDisposable {
  IGraphicsResources Resources { get; }
  RenderStatistics Statistics { get; }

  void SetOverlayImage(ImageData image);

  bool Render(RenderFrame frame);

  bool RenderOverlay(RenderFrame frame);

  void Capture(RenderFrame frame, int width, int height, string path);
}
