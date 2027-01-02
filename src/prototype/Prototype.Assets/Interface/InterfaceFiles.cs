// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Assets;

namespace Prototype.Assets.Interface;

/// <summary>What the interface needs, already in memory.</summary>
/// <param name="Font">Content of the TTF file, which the atlas draws again when the height of the window changes.</param>
/// <param name="Pictures">Each image, by the path that the interface asks for.</param>
internal sealed record InterfaceFiles(byte[] Font, IReadOnlyDictionary<string, ImageData> Pictures);
