// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Graphics;

namespace Hecate.Hosting;

/// <summary>The members are the ones of <see cref="GpuDevice" />.</summary>
internal interface IGameDevice : IDisposable {
  void SetVerticalSync(bool isEnabled);

  IGameRendererSetup BeginRenderer();
}
