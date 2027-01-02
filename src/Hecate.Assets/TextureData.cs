// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Hecate.Assets;

/// <summary>Texture that a tool of the game prepared before, and that goes to the GPU as it is.</summary>
/// <remarks>
///   Unlike in an <see cref="ImageData" />, it is the linear colors that are multiplied by the alpha, and then encoded in
///   sRGB. Nothing checks them: the ones of an <see cref="ImageData" /> would only give darker borders.
/// </remarks>
/// <param name="Width">Width in pixels.</param>
/// <param name="Height">Height in pixels.</param>
/// <param name="Format">How the pixels are in <paramref name="Content" />.</param>
/// <param name="Content">The pixels or the blocks, row by row from the top left, with nothing between the rows.</param>
public sealed record TextureData(int Width, int Height, TextureFormat Format, byte[] Content);
