// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Assets;
using Hecate.Graphics;

namespace Hecate.Hosting;

/// <summary>The members are the ones of <see cref="RendererSetup" />.</summary>
internal interface IGameRendererSetup : IDisposable {
  float Progress { get; }

  bool Advance(TimeSpan time);

  void SetOverlayImage(ImageData image);

  bool RenderOverlay(RenderFrame frame);

  IGameRenderer Complete();
}
