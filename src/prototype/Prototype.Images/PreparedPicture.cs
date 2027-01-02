// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Prototype.Images;

/// <summary>An image that <c>prepare_textures.py</c> also writes as the GPU reads it, with a file for each format.</summary>
public enum PreparedPicture {
  /// <summary>A leaf with smooth borders.</summary>
  Fern,

  /// <summary>A tree, a bush, and flowers.</summary>
  Plants,

  /// <summary>Posts with holes around them, which repeat on a mesh.</summary>
  Fence
}
