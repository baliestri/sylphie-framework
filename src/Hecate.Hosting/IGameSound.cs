// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Hecate.Hosting;

/// <summary>The members are the ones of <see cref="Platform.AudioOutput" />.</summary>
internal interface IGameSound : IDisposable {
  Exception? Failure { get; }
}
